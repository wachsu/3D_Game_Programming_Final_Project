// Written by Claude (AI assistant).
using System;
using System.Collections.Generic;
using Game.Characters.Pathfinding;
using Game.Core;
using Game.Level;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Characters
{
    /// <summary>
    /// 護送 NPC 的「身體」：找路、跟隨、互動、頭上文字、廁所判定這些共用的動作。
    /// 「現在要做什麼」交給依 NPC 類型選的 FSM：
    ///   大人 → AdultFsm、小孩 → ChildFsm、老人 → ElderlyFsm (三個各自獨立的狀態機，放在 Npc/Fsm/)。
    /// 移動交給 PathFollower (A*)。
    /// </summary>
    [RequireComponent(typeof(PathFollower))]
    public class EscortFollower : MonoBehaviour, IRescueTarget
    {
        [Header("Rescue Target")]
        [SerializeField, Tooltip("留空則使用 scene 名稱 + 階層路徑，同一關內不可重複")] private string _id;
        [SerializeField] private string _displayName = "Grandma";
        [SerializeField, Tooltip("大人 / 小孩 / 老人：決定用哪一個 FSM，HUD 和救援清單也會用到")] private NpcType _type = NpcType.Elderly;

        [Header("References")]
        [SerializeField] private AStarGrid _grid;          // 空白時自動找同一個 scene 裡的 AStarGrid
        [SerializeField] private Transform _player;        // 空白時找 Tag = Player
        [SerializeField] private TMP_Text _label;          // 頭上的文字 (TextMeshPro 3D)，可以不拖
        [SerializeField, Tooltip("可以不拖；不拖就用鍵盤 E")] private InputActionReference _interactAction;

        [Header("Interact")]
        [SerializeField] private float _interactRange = 2.5f;     // 玩家多近按 E 才有效

        [Header("Follow")]
        [SerializeField] private float _walkSpeed = 1.2f;         // 老人 1.2、大人約 3、小孩約 3.5 (玩家約 4~6 m/s) 
        [SerializeField] private float _resumeDistance = 2.0f;    // 停下後玩家超過這距離才再走 (比 follow 大，才不會一直走走停停)
        [SerializeField] private float _followStagger = 0.5f;     // 同時帶好幾個人時，第 2 個人再往後錯開幾公尺
        [SerializeField] private float _repathInterval = 0.5f;    // 每隔幾秒重新找路
        [SerializeField] private float _repathMoveDistance = 1f;  // 玩家移動超過幾公尺也立刻重新找路
        [SerializeField] private bool _logPath = false;           // PathFollower 每次找路要不要印 Console

        [Header("Too Far")]
        [SerializeField] private float _tooFarDistance = 8f;      // 玩家超過這距離 → 落後 (老人 LaggingBehind)
        [SerializeField] private float _comeBackDistance = 4.5f;  // 玩家回到這距離內 → 繼續 (要比 tooFar 小)

        [Header("Restroom")]
        [SerializeField] private float _restroomAcceptRange = 10f; // 玩家到廁所時，NPC 在這距離內才算一起到
        [SerializeField] private float _arriveRadius = 1.2f;       // 離廁所觸發區中心多近算到了
        [SerializeField] private float _enterTimeout = 6f;         // 走進廁所最多幾秒，卡住也算到了
        [SerializeField] private float _hideDelay = 1.5f;          // 到了之後幾秒隱藏 (走進廁所)，<= 0 不隱藏

        [Header("Look")]
        [SerializeField] private float _turnSpeed = 240f;         // 停下來時面向玩家的轉速 (度/秒)

        [Header("Per-type FSM settings")]
        [SerializeField] private AdultFsm.Settings _adult = new AdultFsm.Settings();
        [SerializeField] private ChildFsm.Settings _child = new ChildFsm.Settings();
        [SerializeField] private ElderlyFsm.Settings _elderly = new ElderlyFsm.Settings();

        [Header("Debug")]
        [SerializeField, Tooltip("頭上文字多顯示目前的 FSM 狀態 (Demo 展示狀態改變用)")] private bool _showState = false;

        private PathFollower _follower;
        private EscortFsm _fsm;
        private float _repathTimer;
        private Vector3 _lastPlayerPosition;
        private bool _holding;               // 跟隨時：已經夠近，暫時停著
        private Transform _restroom;         // 要走進去的廁所觸發區
        private string _labelText = "";
        private Color _labelColor = Color.white;
        private int _escortingLayer;         // 護送 NPC 時的 layer 編號，-1 = 沒建
        private float _baseFollowDistance;   // 第一個被護送的人的跟隨距離：預設是 1.2，有 NpcSpawner 時用 Spawner 的值
        private float _followDistance = 1.2f;    // 目前的跟隨距離 (執行時用)；基準由 NpcSpawner 設定，沒有 Spawner 時用 1.2

        // ---- 護送名額 (所有 NPC 共用) ----

        /// <summary>同時最多能護送幾個 NPC。第三關開技能後改成 2。</summary>
        public static int MaxEscorts { get; set; } = 1;

        // 目前正在被護送的 NPC
        private static readonly List<EscortFollower> _activeEscorts = new List<EscortFollower>();

        // 場景裡所有啟用中的護送 NPC，用來找出「焦點 NPC」
        private static readonly List<EscortFollower> _allEscortNpcs = new List<EscortFollower>();

        // 上次接受護送是第幾幀，用來讓同一幀只接受一個人
        private static int _lastAcceptFrame = -1;
        
        /// <summary>任何護送 NPC 換狀態時觸發 (NPC, 新狀態名稱)，給 UI (NPC Status) 用。</summary>
        public static event Action<EscortFollower, string> StateChanged;

        // ---- IRescueTarget ----
        public string Id => string.IsNullOrEmpty(_id) ? HierarchyPath(transform) : _id;
        public string DisplayName => _displayName;
        public NpcType Type => _type;
        public Transform Transform => transform;
        public RescueState State => _fsm != null ? _fsm.RescueState : RescueState.Waiting;

        /// <summary>目前 FSM 的狀態名稱，例如 "Following"、"Distracted"、"LaggingBehind"。</summary>
        public string StateName => _fsm != null ? _fsm.StateName : "";

        /// <summary>
        /// NpcSpawner 生成時呼叫：設定「第一個被護送的人」的跟隨距離，
        /// 設定第一個被護送的人的跟隨距離，整關統一在 NpcSpawner 調
        /// </summary>
        public void SetBaseFollowDistance(float distance)
        {
            _baseFollowDistance = distance;     // 開始護送時，會用這個值加上錯開距離
            SetFollowDistance(distance);      // 還沒護送時也先套用，距離相關的數值才會一致
        }

        // EscortFollower 用：統一設定跟隨距離 (多個 NPC 時每個人錯開一點，才不會擠在同一個位置)
        private void SetFollowDistance(float follow)
        {
            _followDistance = Mathf.Max(0f, follow);   // 護送中的 NPC 不會跟玩家碰撞 (EscortingNPC layer)，可以靠很近
            _resumeDistance = _followDistance + 0.7f;
            _comeBackDistance = Mathf.Max(_comeBackDistance, _resumeDistance);
            _tooFarDistance = Mathf.Max(_tooFarDistance, _comeBackDistance + 1f);
        }

        // ================= Unity =================

        private void Awake()
        {
            _follower = GetComponent<PathFollower>();
            _baseFollowDistance = _followDistance;
            _escortingLayer = LayerMask.NameToLayer("EscortingNPC");
            if (_escortingLayer == -1)
                Debug.LogWarning($"[EscortFollower] {name} 找不到 EscortingNPC layer", this);
            if (_label == null)
                _label = GetComponentInChildren<TMP_Text>();
            if (_grid == null)
                _grid = FindGridInMyScene();
            _follower.Grid = _grid;   // prefab 不能直接拖場景裡的網格，所以用程式指定
            _follower.WalkSpeed = _walkSpeed;
            _follower.LogPath = _logPath;

            // 特效和音效 (粒子、聲音)：自動加上，prefab 不用另外設定
            if (!TryGetComponent(out Fx.NpcFx _))
                gameObject.AddComponent<Fx.NpcFx>();

            switch (_type)
            {
                case NpcType.Adult: _fsm = new AdultFsm(this, _adult); break;
                case NpcType.Child: _fsm = new ChildFsm(this, _child); break;
                default: _fsm = new ElderlyFsm(this, _elderly); break;
            }
        }

        private void OnEnable()
        {
            _allEscortNpcs.Add(this);
            RestroomArrivalTrigger.PlayerArrived += OnPlayerArrivedAtRestroom;
            if (_interactAction != null)
                _interactAction.action.Enable();
        }

        private void OnDisable()
        {
            _allEscortNpcs.Remove(this);
            RestroomArrivalTrigger.PlayerArrived -= OnPlayerArrivedAtRestroom;
        }

        // 換關時 NPC 會被刪掉：還在名單裡的話要拿掉，不然下一關名額會被舊 NPC 佔住
        private void OnDestroy()
        {
            _activeEscorts.Remove(this);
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

            _fsm.Begin();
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

            _fsm.Tick(Time.deltaTime);
            ApplyLabel();
        }

        // 和 RestroomArrivalTrigger 整合：玩家進入廁所觸發區時，跟在附近的 NPC 一起進去
        private void OnPlayerArrivedAtRestroom(RestroomArrivalTrigger trigger)
        {
            if (FlatDistance(transform.position, trigger.transform.position) > _restroomAcceptRange)
                return;   // 落後太多：玩家要等他跟上，或再進出一次廁所
            _fsm.OnPlayerArrivedAtRestroom(trigger.transform);
        }

        // 備用：NPC 自己走進 Tag = Restroom 的觸發區也算到了
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Restroom") || (_restroom != null && other.transform == _restroom))
                _fsm.OnReachedRestroom();
        }

        // ================= 給 FSM 用的共用動作 =================

        internal Transform Player => _player;
        internal AStarGrid Grid => _grid;
        internal float DistanceToPlayer => FlatDistance(transform.position, _player.position);
        internal float InteractRange => _interactRange;
        internal float FollowDistance => _followDistance;
        internal float TooFarDistance => _tooFarDistance;
        internal float ComeBackDistance => _comeBackDistance;
        internal float BaseWalkSpeed => _walkSpeed;
        internal bool HasPath => _follower.HasPath;
        internal bool IsHolding => _holding;
        
        /// <summary>名額還有空，而且這一幀還沒有人被接受，才能開始護送。</summary>
        internal bool CanStartEscort =>
            _activeEscorts.Count < MaxEscorts
            && Time.frameCount != _lastAcceptFrame;

        /// <summary>
        /// 焦點 NPC：在互動範圍內、還在等待的 NPC 裡，離玩家最近的那一個。
        /// 只有他會顯示 [E] 提示、也只有他會接受 E，兩個 NPC 靠很近時才不會同時觸發。
        /// </summary>
        internal bool IsFocused
        {
            get
            {
                if (_player == null || DistanceToPlayer > _interactRange)   // 自己都不在範圍內，不可能是焦點，不用比了
                    return false;

                EscortFollower best = null;
                float bestDistance = float.MaxValue;                        // 一開始設成「最大的 float」，第一個比較的 NPC 一定比它近

                foreach (EscortFollower npc in _allEscortNpcs)
                {
                    if (npc._player == null)                                // 還沒跑 Start()、還沒找到玩家，跳過
                        continue;
                    if (npc.State != RescueState.Waiting)                   // 已經在跟隨或已經到了的，不算
                        continue;

                    float distance = npc.DistanceToPlayer;
                    if (distance > npc._interactRange)                      // 不在互動範圍內，不算
                        continue;

                    if (distance < bestDistance)
                    {
                        best = npc;
                        bestDistance = distance;
                    }
                }
                return best == this;
            }
        }

        internal void NotifyStateChanged()
        {
            StateChanged?.Invoke(this, StateName);
        }

        internal bool InteractPressed()
        {
            if (_interactAction != null)
                return _interactAction.action.WasPressedThisFrame();
            Keyboard kb = Keyboard.current;
            return kb != null && kb.eKey.wasPressedThisFrame;
        }

        internal void RaiseRescueStarted()
        {
            if (!_activeEscorts.Contains(this))      // 保險：同一個人不要被加兩次
            {
                int slot = _activeEscorts.Count;   // 加進去之前的人數 = 我是第幾個 (0 開始)
                _activeEscorts.Add(this);
                _lastAcceptFrame = Time.frameCount;
                SetFollowDistance(_baseFollowDistance + slot * _followStagger);
            }

            if (_escortingLayer != -1)
                gameObject.layer = _escortingLayer;
            GameEvents.RaiseRescueStarted(this);
        }

        internal void RaiseRescueCompleted()
        {
            _activeEscorts.Remove(this);           // 到廁所了，把名額讓出來
            GameEvents.RaiseRescueCompleted(this);
        }

        internal void SetSpeed(float speed) => _follower.WalkSpeed = speed;
        internal void ResetSpeed() => _follower.WalkSpeed = _walkSpeed;
        internal void Stop() => _follower.Stop();

        internal void SetLabel(string text, Color color)
        {
            _labelText = text;
            _labelColor = color;
        }

        internal void FacePlayer() => FaceTowards(_player.position);

        internal void FaceTowards(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
                return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), _turnSpeed * Time.deltaTime);
        }

        /// <summary>開始 (或重新開始) 跟隨玩家。</summary>
        internal void StartFollowing()
        {
            _holding = false;
            ResetSpeed();
            Repath();
        }

        /// <summary>跟隨：夠近就停 (不撞玩家)，玩家走開再跟；路線定時更新。</summary>
        internal void FollowTick()
        {
            float distance = DistanceToPlayer;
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

        // 目標點 = 玩家往 NPC 方向退 _followDistance 的位置，所以會停在玩家身後，不會走進玩家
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

        /// <summary>找路走到 destination；所在格子不能走時改用最近的可走格子。</summary>
        internal bool WalkTo(Vector3 destination)
        {
            GridNode node = _grid.NearestWalkable(destination);
            if (node == null)
                return false;
            if (node != _grid.NodeFromWorld(destination))
                destination = node.WorldPosition;
            _follower.SetDestination(destination);
            return true;
        }

        // ---- 廁所 (三個 FSM 的 EnteringRestroom / Arrived 共用) ----

        /// <summary>開始走進廁所；附近沒有可走的格子就回傳 false (直接算到了)。</summary>
        internal bool BeginEnterRestroom(Transform restroom)
        {
            _restroom = restroom;
            ResetSpeed();
            return WalkTo(restroom.position);
        }

        internal bool RestroomReached(float timeInState)
        {
            return _restroom == null
                || FlatDistance(transform.position, _restroom.position) <= _arriveRadius
                || timeInState >= _enterTimeout;
        }

        /// <summary>到了之後過一下子就隱藏 (走進廁所)。</summary>
        internal void TickArrived(float timeInState)
        {
            if (_hideDelay > 0f && timeInState >= _hideDelay)
                gameObject.SetActive(false);
        }

        // ================= 其他 =================

        // 頭上文字永遠面向鏡頭 (TMP 預設字型沒有中文，所以用英文)
        private void ApplyLabel()
        {
            if (_label == null)
                return;
            string text = _labelText;
            if (_showState)
                text = (text.Length > 0 ? text + "\n" : "") + $"<size=60%>[{_type}: {StateName}]</size>";
            _label.text = text;
            _label.color = _labelColor;

            Camera cam = Camera.main;
            if (cam != null && text.Length > 0)
                _label.transform.rotation = Quaternion.LookRotation(_label.transform.position - cam.transform.position);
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

        internal static float FlatDistance(Vector3 a, Vector3 b)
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

        // 選取 NPC 時在 Scene 視窗畫出各個距離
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
