using Game.Characters.Pathfinding;
using TMPro;
using UnityEngine;

namespace Game.MiniProjects.B
{
    // AI 角色的四個狀態
    public enum ChaserState
    {
        Idle,       // 站著等，玩家進入偵測範圍就開始追
        Chase,      // 用 A* 找路追玩家，每隔一段時間重新找路
        Attack,     // 停下、面向玩家、出拳，出拳到一半判定有沒有打中
        Cooldown    // 打完喘一下，再決定要繼續打還是繼續追
    }

    // Mini project 4.B.2：追玩家、靠近就攻擊的 AI (有限狀態機 FSM)
    // 移動交給 4.B.1 的 PathFollower，這支腳本只負責「決定現在要做什麼」
    [RequireComponent(typeof(PathFollower))]
    public class ChaserAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private AStarGrid _grid;            // 空白時自動找場景裡的 AStarGrid
        [SerializeField] private Transform _target;          // 空白時找 Tag = Player
        [SerializeField] private Animator _animator;         // 空白時自動找子物件
        [SerializeField] private TMP_Text _stateLabel;       // 可以不拖；拖了會在頭上顯示目前狀態 (TextMeshPro 3D 文字)

        [Header("Senses")]
        [SerializeField] private float _detectRange = 15f;   // 玩家多近開始追
        [SerializeField] private float _loseRange = 22f;     // 玩家多遠就放棄 (要比 detect 大，才不會一直切換)
        [SerializeField] private float _attackRange = 1.3f;  // 多近開始出拳

        [Header("Chase")]
        [SerializeField] private float _repathInterval = 0.5f;    // 每隔幾秒重新找路
        [SerializeField] private float _repathMoveDistance = 1f;  // 玩家移動超過幾公尺也立刻重新找路

        [Header("Attack")]
        [SerializeField] private int _damage = 10;
        [SerializeField] private float _hitDelay = 0.35f;         // 出拳後幾秒判定打中 (拳頭伸出去的那一刻)
        [SerializeField] private float _hitRange = 1.7f;          // 判定時玩家在這距離內才算打中 (比 attackRange 寬一點)
        [SerializeField] private float _attackDuration = 0.9f;    // 出拳動畫多長
        [SerializeField] private float _cooldownDuration = 0.8f;
        [SerializeField] private float _turnSpeed = 540f;         // 停下來時面向玩家的轉速 (度/秒)

        private static readonly int AttackParam = Animator.StringToHash("Attack");

        private PathFollower _follower;
        private PlayerHealth _targetHealth;
        private ChaserState _state = ChaserState.Idle;
        private float _stateTimer;          // 進入目前狀態幾秒了
        private float _repathTimer;
        private Vector3 _lastTargetPosition;
        private bool _hitDone;              // 這一拳判定過了沒 (一拳只打一次)
        private bool _hasAttackParam;       // Animator 有沒有 Attack 參數，沒有就不呼叫，避免警告

        public ChaserState State => _state;

        private void Awake()
        {
            _follower = GetComponent<PathFollower>();
            if (_animator == null)
                _animator = GetComponentInChildren<Animator>();
            if (_stateLabel == null)
                _stateLabel = GetComponentInChildren<TMP_Text>();   // 沒拖也會自動找子物件裡的文字
            if (_grid == null)
                _grid = FindFirstObjectByType<AStarGrid>();
            _follower.Grid = _grid;   // prefab 不能直接拖場景裡的網格，所以用程式指定

            if (_animator != null)
            {
                foreach (AnimatorControllerParameter p in _animator.parameters)
                {
                    if (p.nameHash == AttackParam && p.type == AnimatorControllerParameterType.Trigger)
                        _hasAttackParam = true;
                }
                if (!_hasAttackParam)
                    Debug.LogWarning($"[ChaserAI] {name} 的 Animator 沒有 Attack (Trigger) 參數，不會播出拳動畫");
            }
        }

        private void Start()
        {
            if (_target == null)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found != null)
                    _target = found.transform;
            }
            if (_target != null)
                _targetHealth = _target.GetComponent<PlayerHealth>();

            ChangeState(ChaserState.Idle);
        }

        private void Update()
        {
            if (_target == null)
                return;

            _stateTimer += Time.deltaTime;
            float distance = FlatDistance(transform.position, _target.position);

            // 每個狀態：先做這個狀態該做的事，再檢查要不要換狀態
            switch (_state)
            {
                case ChaserState.Idle:
                    if (distance <= _detectRange)
                        ChangeState(ChaserState.Chase);
                    break;

                case ChaserState.Chase:
                    UpdateChase();
                    if (distance <= _attackRange)
                        ChangeState(ChaserState.Attack);
                    else if (distance > _loseRange)
                        ChangeState(ChaserState.Idle);
                    break;

                case ChaserState.Attack:
                    FaceTarget();
                    UpdateAttack(distance);
                    if (_stateTimer >= _attackDuration)
                        ChangeState(ChaserState.Cooldown);
                    break;

                case ChaserState.Cooldown:
                    FaceTarget();
                    if (_stateTimer >= _cooldownDuration)
                        ChangeState(distance <= _attackRange ? ChaserState.Attack : ChaserState.Chase);
                    break;
            }

            UpdateLabel();
        }

        // 換狀態：先做「進入這個狀態」要做的事 (只做一次)
        private void ChangeState(ChaserState next)
        {
            _state = next;
            _stateTimer = 0f;

            switch (next)
            {
                case ChaserState.Idle:
                    _follower.Stop();
                    break;

                case ChaserState.Chase:
                    Repath();   // 一進入就馬上找路，不要等第一個 interval
                    break;

                case ChaserState.Attack:
                    _follower.Stop();
                    _hitDone = false;
                    if (_hasAttackParam)
                        _animator.SetTrigger(AttackParam);
                    break;

                case ChaserState.Cooldown:
                    _follower.Stop();
                    break;
            }
        }

        // 追：時間到了、或玩家走遠了，就用玩家的新位置重新找路
        private void UpdateChase()
        {
            _repathTimer += Time.deltaTime;
            bool timeUp = _repathTimer >= _repathInterval;
            bool targetMoved = FlatDistance(_target.position, _lastTargetPosition) > _repathMoveDistance;

            // 路走完了也要找新路，但至少隔 0.15 秒，找不到路時才不會每幀都跑 A*
            bool pathDone = !_follower.HasPath && _repathTimer >= 0.15f;

            if (timeUp || targetMoved || pathDone)
                Repath();
        }

        private void Repath()
        {
            _repathTimer = 0f;
            _lastTargetPosition = _target.position;

            // 玩家貼牆站時，所在格子會被膨脹成不能走 → 改追旁邊最近的可走格子
            Vector3 destination = _target.position;
            GridNode node = _grid.NearestWalkable(destination);
            if (node == null)
                return;
            if (node != _grid.NodeFromWorld(destination))
                destination = node.WorldPosition;

            _follower.SetDestination(destination);
        }

        // 出拳到 _hitDelay 那一刻判定一次：玩家還在範圍內就扣血
        private void UpdateAttack(float distance)
        {
            if (_hitDone || _stateTimer < _hitDelay)
                return;

            _hitDone = true;
            if (distance <= _hitRange && _targetHealth != null)
                _targetHealth.TakeHit(_damage, transform.position);
        }

        // 停下來時慢慢轉向玩家
        private void FaceTarget()
        {
            Vector3 toTarget = _target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f)
                return;

            Quaternion look = Quaternion.LookRotation(toTarget);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _turnSpeed * Time.deltaTime);
        }

        private void UpdateLabel()
        {
            if (_stateLabel == null)
                return;

            _stateLabel.text = _state.ToString();
            _stateLabel.color = StateColor(_state);

            // 字永遠面向鏡頭
            Camera cam = Camera.main;
            if (cam != null)
                _stateLabel.transform.rotation = Quaternion.LookRotation(_stateLabel.transform.position - cam.transform.position);
        }

        private static Color StateColor(ChaserState state)
        {
            switch (state)
            {
                case ChaserState.Chase: return Color.yellow;
                case ChaserState.Attack: return Color.red;
                case ChaserState.Cooldown: return new Color(1f, 0.5f, 0f);
                default: return Color.white;
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // 選取 AI 時在 Scene 視窗畫出三個範圍
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position, _detectRange);
            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(transform.position, _loseRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _attackRange);
        }
    }
}
