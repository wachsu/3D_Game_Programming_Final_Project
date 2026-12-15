using Game.Characters.Pathfinding;
using Game.Core;
using Game.Level;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Characters
{
    // 老人內部的狀態 (比 RescueState 細)
    public enum EscortState
    {
        Waiting,            // 站著等，玩家靠近按 E 才開始跟
        Following,          // 用 A* 跟在玩家後面，保持一段距離
        PleaseWait,         // 玩家走太遠：停下來喊 "Wait for me!"，等玩家回來
        EnteringRestroom,   // 玩家已到廁所：自己走進廁所觸發區
        Arrived             // 到了，任務完成
    }

    /// <summary>
    /// 遊戲用的護送老人 (Escort Follower)：玩家按 E 開始護送，老人用 A* 慢慢跟在後面；
    /// 玩家走太快會停下來喊等等，走到廁所就完成救援。
    /// 移動交給 PathFollower，這支腳本只負責決定現在要做什麼 (FSM，架構沿用 4.B.2 的 ChaserAI)。
    /// </summary>
    [RequireComponent(typeof(PathFollower))]
    public class EscortFollower : MonoBehaviour, IRescueTarget
    {
        [Header("Rescue Target")]
        [SerializeField, Tooltip("留空則使用 scene 名稱 + 階層路徑，同一關內不可重複")] private string _id;
        [SerializeField] private string _displayName = "Grandma";
        [SerializeField, Tooltip("大人 / 小孩 / 老人，HUD 和救援清單會用到")] private NpcType _type = NpcType.Elderly;

        [Header("References")]
        [SerializeField] private AStarGrid _grid;          // 空白時自動找場景裡的 AStarGrid
        [SerializeField] private Transform _player;        // 空白時找 Tag = Player
        [SerializeField] private TMP_Text _label;          // 頭上的文字 (TextMeshPro 3D)，可以不拖
        [SerializeField, Tooltip("可以不拖；不拖就用鍵盤 E")] private InputActionReference _interactAction;

        [Header("Interact")]
        [SerializeField] private float _interactRange = 2.5f;     // 玩家多近按 E 才有效

        [Header("Follow")]
        [SerializeField] private float _walkSpeed = 1.2f;         // 老人 1.2、大人約 3、小孩約 3.5 (玩家約 4~6 m/s)
        [SerializeField] private float _followDistance = 1.8f;    // 跟玩家保持的距離，不會撞上玩家
        [SerializeField] private float _resumeDistance = 2.6f;    // 停下後玩家超過這距離才再走 (比 follow 大，才不會一直走走停停)
        [SerializeField] private float _repathInterval = 0.5f;    // 每隔幾秒重新找路
        [SerializeField] private float _repathMoveDistance = 1f;  // 玩家移動超過幾公尺也立刻重新找路
        [SerializeField] private bool _logPath = false;           // PathFollower 每次找路要不要印 Console

        [Header("Please Wait")]
        [SerializeField] private float _tooFarDistance = 8f;      // 玩家超過這距離 → 停下喊等等
        [SerializeField] private float _comeBackDistance = 4.5f;  // 玩家回到這距離內 → 繼續跟 (要比 tooFar 小)

        [Header("Restroom")]
        [SerializeField] private float _restroomAcceptRange = 10f; // 玩家到廁所時，老人在這距離內才算一起到
        [SerializeField] private float _arriveRadius = 1.2f;       // 離廁所觸發區中心多近算到了
        [SerializeField] private float _enterTimeout = 6f;         // 走進廁所最多幾秒，卡住也算到了
        [SerializeField] private float _hideDelay = 1.5f;          // 到了之後幾秒隱藏 (走進廁所)，<= 0 不隱藏

        [Header("Look")]
        [SerializeField] private float _turnSpeed = 240f;         // 停下來時面向玩家的轉速 (度/秒)

        private PathFollower _follower;
        private EscortState _state = EscortState.Waiting;
        private float _stateTimer;
        private float _repathTimer;
        private Vector3 _lastPlayerPosition;
        private bool _holding;               // Following 時：已經夠近，暫時停著
        private Transform _restroom;         // 要走進去的廁所觸發區

        // ---- IRescueTarget ----
        public string Id => string.IsNullOrEmpty(_id) ? HierarchyPath(transform) : _id;
        public string DisplayName => _displayName;
        public NpcType Type => _type;
        public Transform Transform => transform;
        public RescueState State
        {
            get
            {
                switch (_state)
                {
                    case EscortState.Waiting: return RescueState.Waiting;
                    case EscortState.Arrived: return RescueState.Arrived;
                    default: return RescueState.Following;   // Following / PleaseWait / EnteringRestroom
                }
            }
        }

        public EscortState EscortPhase => _state;

        // NpcSpawner 用：同一關有好幾個護送 NPC 時，把跟隨距離往後錯開，才不會擠在同一個位置
        public void AddFollowDistance(float extra)
        {
            _followDistance += extra;
            _resumeDistance += extra;
            _comeBackDistance = Mathf.Max(_comeBackDistance, _resumeDistance);
            _tooFarDistance = Mathf.Max(_tooFarDistance, _comeBackDistance + 1f);
        }

        private void Awake()
        {
            _follower = GetComponent<PathFollower>();
            if (_label == null)
                _label = GetComponentInChildren<TMP_Text>();
            if (_grid == null)
                _grid = FindGridInMyScene();
            _follower.Grid = _grid;   // prefab 不能直接拖場景裡的網格，所以用程式指定
            _follower.WalkSpeed = _walkSpeed;
            _follower.LogPath = _logPath;
        }

        private void OnEnable()
        {
            RestroomArrivalTrigger.PlayerArrived += OnPlayerArrivedAtRestroom;
            if (_interactAction != null)
                _interactAction.action.Enable();
        }

        private void OnDisable()
        {
            RestroomArrivalTrigger.PlayerArrived -= OnPlayerArrivedAtRestroom;
        }

        private void Start()
        {
            if (_player == null)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found != null)
                    _player = found.transform;
            }
            if (_grid == null)
                Debug.LogError($"[EscortFollower] {name} 找不到 AStarGrid，無法找路", this);

            ChangeState(EscortState.Waiting);
        }

        // 找同一個 scene 裡的網格。換關時新舊兩關會同時載入一下子，
        // 如果抓到上一關的網格，上一關卸載後網格就不見了，NPC 會完全不動
        private AStarGrid FindGridInMyScene()
        {
            foreach (AStarGrid grid in FindObjectsByType<AStarGrid>(FindObjectsSortMode.None))
                if (grid.gameObject.scene == gameObject.scene)
                    return grid;
            return FindFirstObjectByType<AStarGrid>();
        }

        private void Update()
        {
            if (_grid == null)   // 保險：網格被卸載了就重新找
            {
                _grid = FindGridInMyScene();
                _follower.Grid = _grid;
            }
            if (_player == null || _grid == null)
                return;

            _stateTimer += Time.deltaTime;
            float distance = FlatDistance(transform.position, _player.position);

            switch (_state)
            {
                case EscortState.Waiting:
                    if (distance <= _interactRange)
                    {
                        FacePlayer();
                        if (InteractPressed())
                        {
                            ChangeState(EscortState.Following);
                            GameEvents.RaiseRescueStarted(this);
                        }
                    }
                    break;

                case EscortState.Following:
                    if (distance > _tooFarDistance)
                        ChangeState(EscortState.PleaseWait);
                    else
                        UpdateFollow(distance);
                    break;

                case EscortState.PleaseWait:
                    FacePlayer();
                    if (distance <= _comeBackDistance)
                        ChangeState(EscortState.Following);
                    break;

                case EscortState.EnteringRestroom:
                    if (_restroom == null
                        || FlatDistance(transform.position, _restroom.position) <= _arriveRadius
                        || _stateTimer >= _enterTimeout)
                        Arrive();
                    break;

                case EscortState.Arrived:
                    if (_hideDelay > 0f && _stateTimer >= _hideDelay)
                        gameObject.SetActive(false);
                    break;
            }

            UpdateLabel(distance);
        }

        // 換狀態：進入這個狀態要做的事 (只做一次)
        private void ChangeState(EscortState next)
        {
            _state = next;
            _stateTimer = 0f;

            switch (next)
            {
                case EscortState.Waiting:
                case EscortState.PleaseWait:
                case EscortState.Arrived:
                    _follower.Stop();
                    break;

                case EscortState.Following:
                    _holding = false;
                    Repath();
                    break;

                case EscortState.EnteringRestroom:
                    if (!WalkTo(_restroom.position))
                        Arrive();   // 廁所附近找不到可走的格子：玩家已經到了，直接算完成
                    break;
            }
        }

        // 跟隨：夠近就停 (不撞玩家)，玩家走開再跟；路線定時更新
        private void UpdateFollow(float distance)
        {
            if (_holding)
            {
                FacePlayer();
                if (distance > _resumeDistance)
                {
                    _holding = false;
                    Repath();
                }
                return;
            }

            if (distance <= _followDistance)
            {
                _holding = true;
                _follower.Stop();
                return;
            }

            _repathTimer += Time.deltaTime;
            bool timeUp = _repathTimer >= _repathInterval;
            bool playerMoved = FlatDistance(_player.position, _lastPlayerPosition) > _repathMoveDistance;
            bool pathDone = !_follower.HasPath && _repathTimer >= 0.15f;   // 至少隔 0.15 秒，找不到路時才不會每幀跑 A*

            if (timeUp || playerMoved || pathDone)
                Repath();
        }

        // 目標點 = 玩家往老人方向退 _followDistance 的位置，所以會停在玩家身後，不會走進玩家
        private void Repath()
        {
            _repathTimer = 0f;
            _lastPlayerPosition = _player.position;

            Vector3 fromPlayer = transform.position - _player.position;
            fromPlayer.y = 0f;
            Vector3 destination = _player.position;
            if (fromPlayer.sqrMagnitude > 0.0001f)
                destination += fromPlayer.normalized * _followDistance;

            if (!WalkTo(destination))
                WalkTo(_player.position);   // 身後那點走不到 (例如在牆裡)，改走向玩家本人附近
        }

        // 找路走到 destination；所在格子不能走時改用最近的可走格子 (NearestWalkable)
        private bool WalkTo(Vector3 destination)
        {
            GridNode node = _grid.NearestWalkable(destination);
            if (node == null)
                return false;
            if (node != _grid.NodeFromWorld(destination))
                destination = node.WorldPosition;

            _follower.SetDestination(destination);
            return true;
        }

        // 和 RestroomArrivalTrigger 整合：玩家進入廁所觸發區時，跟在附近的老人一起進去
        private void OnPlayerArrivedAtRestroom(RestroomArrivalTrigger trigger)
        {
            if (_state != EscortState.Following && _state != EscortState.PleaseWait)
                return;
            if (FlatDistance(transform.position, trigger.transform.position) > _restroomAcceptRange)
                return;   // 老人落後太多：玩家要等他跟上，或再進出一次廁所

            _restroom = trigger.transform;
            ChangeState(EscortState.EnteringRestroom);
        }

        // 備用：老人自己走進 Tag = Restroom 的觸發區也算到了 (例如落後時玩家沒有再進出一次)
        private void OnTriggerEnter(Collider other)
        {
            if (_state == EscortState.Waiting || _state == EscortState.Arrived)
                return;
            if (other.CompareTag("Restroom") || (_restroom != null && other.transform == _restroom))
                Arrive();
        }

        private void Arrive()
        {
            if (_state == EscortState.Arrived)
                return;
            ChangeState(EscortState.Arrived);
            GameEvents.RaiseRescueCompleted(this);
        }

        private bool InteractPressed()
        {
            if (_interactAction != null)
                return _interactAction.action.WasPressedThisFrame();
            Keyboard kb = Keyboard.current;
            return kb != null && kb.eKey.wasPressedThisFrame;
        }

        private void FacePlayer()
        {
            Vector3 toPlayer = _player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.0001f)
                return;

            Quaternion look = Quaternion.LookRotation(toPlayer);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _turnSpeed * Time.deltaTime);
        }

        // 頭上文字：Waiting 時玩家靠近顯示提示，PleaseWait 顯示 "Wait for me!"，到了顯示謝謝
        // (TMP 預設字型沒有中文，所以用英文)
        private void UpdateLabel(float distance)
        {
            if (_label == null)
                return;

            string text = "";
            Color color = Color.white;
            switch (_state)
            {
                case EscortState.Waiting:
                    if (distance <= _interactRange)
                        text = "[E] Help me to the restroom!";
                    break;
                case EscortState.PleaseWait:
                    text = "Wait for me!";
                    color = new Color(1f, 0.6f, 0.2f);
                    break;
                case EscortState.Arrived:
                    text = "Thank you!";
                    color = new Color(0.4f, 1f, 0.5f);
                    break;
            }

            _label.text = text;
            _label.color = color;

            // 字永遠面向鏡頭
            Camera cam = Camera.main;
            if (cam != null && text.Length > 0)
                _label.transform.rotation = Quaternion.LookRotation(_label.transform.position - cam.transform.position);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private static string HierarchyPath(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent)
                path = p.name + "/" + path;
            return t.gameObject.scene.name + ":" + path;
        }

        // 選取老人時在 Scene 視窗畫出各個距離
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _interactRange);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, _followDistance);
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, _tooFarDistance);
        }

        private void OnValidate()
        {
            _resumeDistance = Mathf.Max(_resumeDistance, _followDistance + 0.2f);
            _comeBackDistance = Mathf.Clamp(_comeBackDistance, _resumeDistance, _tooFarDistance);
        }
    }
}
