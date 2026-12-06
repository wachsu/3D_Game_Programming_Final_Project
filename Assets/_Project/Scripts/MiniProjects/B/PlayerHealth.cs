using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.MiniProjects.B
{
    // Mini project 4.B.2：玩家血量。被 AI 打到會扣血、被擊退、畫面閃紅，
    // 血量歸零就回到起點重新開始
    [RequireComponent(typeof(CharacterController))]
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private int _maxHealth = 100;
        [SerializeField] private float _invincibleTime = 0.8f;   // 被打後幾秒內不會再被打

        [Header("Knockback")]
        [SerializeField] private float _knockbackDistance = 1.2f;
        [SerializeField] private float _knockbackDuration = 0.2f;

        [Header("UI (可以不拖)")]
        [SerializeField] private TMP_Text _healthText;           // 顯示 HP
        [SerializeField] private Image _hitFlash;                // 全螢幕紅色 Image，平常透明
        [SerializeField] private float _flashAlpha = 0.4f;
        [SerializeField] private float _flashFadeSpeed = 2f;     // 每秒淡掉多少 alpha

        private CharacterController _controller;
        private int _health;
        private float _invincibleTimer;
        private Vector3 _knockbackVelocity;
        private float _knockbackTimer;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private bool _spawnSaved;

        public int Health => _health;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _health = _maxHealth;
        }

        private void Start()
        {
            SetFlash(0f);
            UpdateText();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // 起點：MazeBuilder 在 Start 把玩家傳送到 'P'，所以等第一個 Update 再記
            if (!_spawnSaved)
            {
                _spawnPosition = transform.position;
                _spawnRotation = transform.rotation;
                _spawnSaved = true;
            }

            if (_invincibleTimer > 0f)
                _invincibleTimer -= dt;

            // 擊退：在 _knockbackDuration 內用 CharacterController 往後推 (撞牆會停住，不會穿牆)
            if (_knockbackTimer > 0f)
            {
                _knockbackTimer -= dt;
                _controller.Move(_knockbackVelocity * dt);
            }

            // 紅色閃光慢慢淡掉
            if (_hitFlash != null && _hitFlash.color.a > 0f)
                SetFlash(Mathf.MoveTowards(_hitFlash.color.a, 0f, _flashFadeSpeed * dt));
        }

        // AI 打中玩家時呼叫；attackerPosition 用來算擊退方向
        public void TakeHit(int damage, Vector3 attackerPosition)
        {
            if (_invincibleTimer > 0f)
                return;

            _health = Mathf.Max(0, _health - damage);
            _invincibleTimer = _invincibleTime;

            Vector3 away = transform.position - attackerPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f)
                away = -transform.forward;
            _knockbackVelocity = away.normalized * (_knockbackDistance / _knockbackDuration);
            _knockbackTimer = _knockbackDuration;

            SetFlash(_flashAlpha);
            Debug.Log($"[PlayerHealth] 被打中！HP {_health}/{_maxHealth}");

            if (_health == 0)
                Respawn();

            UpdateText();
        }

        // 血量歸零：回到起點、補滿血
        private void Respawn()
        {
            Debug.Log("[PlayerHealth] 被抓到了，回到起點");
            _knockbackTimer = 0f;
            _health = _maxHealth;
            _invincibleTimer = _invincibleTime * 2f;

            if (TryGetComponent(out IPlayerMotor motor))
                motor.Teleport(_spawnPosition, _spawnRotation);
            else
                transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
        }

        private void UpdateText()
        {
            if (_healthText != null)
                _healthText.text = $"HP {_health} / {_maxHealth}";
        }

        private void SetFlash(float alpha)
        {
            if (_hitFlash == null)
                return;
            Color c = _hitFlash.color;
            c.a = alpha;
            _hitFlash.color = c;
        }
    }
}
