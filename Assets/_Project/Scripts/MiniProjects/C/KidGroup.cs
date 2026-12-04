using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.MiniProjects.C
{
    // 群體目前的行為 (按 1–4 切換)
    public enum SteeringMode
    {
        Wander,   // 1：到處亂晃
        Pursuit,  // 2：追玩家
        Evasion,  // 3：躲玩家
        Arrival   // 4：跑去玩具旁邊停下
    }

    // Mini project 4.C.2：群體管理者
    // 用迴圈生出小孩，每幀幫每個小孩算轉向力，按鍵切換群體行為
    public class KidGroup : MonoBehaviour
    {
        [Header("Spawn")]
        [SerializeField] private SteeringAgent _kidPrefab;   // 小孩 prefab (膠囊 + SteeringAgent)
        [SerializeField] private int _rows = 6;
        [SerializeField] private int _columns = 6;           // 6 × 6 = 36 個 (要求 ≥ 30)
        [SerializeField] private float _spacing = 1.5f;      // 方陣中相鄰小孩的間距 (m)

        [Header("Targets")]
        [SerializeField] private Transform _player;          // Pursuit / Evasion 的對象
        [SerializeField] private Transform _toy;             // Arrival 的目的地

        [Header("Mode")]
        [SerializeField] private SteeringMode _mode = SteeringMode.Arrival;

        private readonly List<SteeringAgent> _kids = new();
        private Vector3 _lastPlayerPos;    // 上一幀玩家的位置
        private Vector3 _playerVelocity;   // 用位置差算出來的玩家速度

        private void Start()
        {
            _lastPlayerPos = _player.position;
            SpawnKids();
            ApplyColor();
            Debug.Log($"[KidGroup] 生出 {_kids.Count} 個小孩，模式 = {_mode}");
        }

        // 兩層迴圈排出 rows × columns 的方陣，以 KidGroup 自己的位置為中心
        private void SpawnKids()
        {
            Vector3 origin = transform.position - new Vector3((_columns - 1) * _spacing, 0f, (_rows - 1) * _spacing) * 0.5f;

            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _columns; c++)
                {
                    Vector3 pos = origin + new Vector3(c * _spacing, 0f, r * _spacing);
                    pos.y = 0.55f;

                    SteeringAgent kid = Instantiate(_kidPrefab, pos, Quaternion.identity, transform);
                    kid.name = $"Kid_{r}_{c}";
                    _kids.Add(kid);
                }
            }
        }

        private void Update()
        {
            HandleKeys();

            float dt = Time.deltaTime;
            UpdatePlayerVelocity(dt);
            foreach (SteeringAgent kid in _kids)
            {
                Vector3 force = ComputeForce(kid);
                kid.Step(force, dt);
            }
        }

        // 速度 = 位移 / 時間：比較這一幀和上一幀玩家的位置
        private void UpdatePlayerVelocity(float dt)
        {
            if (dt <= 0f) return;                         // 暫停時 dt = 0，避免除以 0

            Vector3 current = _player.position;
            _playerVelocity = (current - _lastPlayerPos) / dt;
            _playerVelocity.y = 0f;                       // 跳躍的上下速度不算
            _lastPlayerPos = current;
        }

        private void HandleKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) SetMode(SteeringMode.Wander);
            if (kb.digit2Key.wasPressedThisFrame) SetMode(SteeringMode.Pursuit);
            if (kb.digit3Key.wasPressedThisFrame) SetMode(SteeringMode.Evasion);
            if (kb.digit4Key.wasPressedThisFrame) SetMode(SteeringMode.Arrival);
        }

        private void SetMode(SteeringMode mode)
        {
            if (mode == _mode) return;
            _mode = mode;
            ApplyColor();
            Debug.Log($"[KidGroup] 模式 = {_mode}");
        }

        // 依照目前模式，算出一個小孩這一幀的轉向力
        private Vector3 ComputeForce(SteeringAgent kid)
        {
            return _mode switch
            {
                SteeringMode.Arrival => kid.Arrival(_toy.position),
                SteeringMode.Pursuit => kid.Pursuit(_player.position, _playerVelocity),   // (9)
                SteeringMode.Evasion => kid.Evasion(_player.position, _playerVelocity),   // (10)
                _ => Vector3.zero,                                             // Wander：Part 5 再做
            };
        }

        // 所有小孩換成目前模式的顏色
        private void ApplyColor()
        {
            Color color = ModeColor(_mode);
            foreach (SteeringAgent kid in _kids)
                kid.GetComponent<Renderer>().material.color = color;
        }

        private static Color ModeColor(SteeringMode mode)
        {
            return mode switch
            {
                SteeringMode.Wander => new Color(0.35f, 0.8f, 0.35f),  // 綠
                SteeringMode.Pursuit => new Color(0.9f, 0.3f, 0.3f),    // 紅
                SteeringMode.Evasion => new Color(0.3f, 0.5f, 0.95f),   // 藍
                _ => new Color(0.95f, 0.8f, 0.2f)   // 黃 (Arrival)
            };
        }
    }
}