using System.Collections.Generic;
using UnityEngine;

namespace Game.MiniProjects.C
{
    // Mini project 4.C.2：一隻 agent = Simple Vehicle Model
    // 只有位置、速度、質量，每幀算出一個 steering force，再用 Euler integration 更新位置
    public class SteeringAgent : MonoBehaviour
    {
        private const float SeparationK = 0.1f;          // k：1/(k + distance)，避免分母為 0

        [Header("Vehicle")]
        [SerializeField] private float _mass = 1f;       // 質量 m
        [SerializeField] private float _maxSpeed = 4f;   // 最高速度 (小孩跑比玩家走路 2 m/s 快)
        [SerializeField] private float _maxForce = 8f;   // 最大轉向力 (越大轉彎越急)

        [Header("Arrival")]
        [SerializeField] private float _slowingDistance = 3f;  // 進入這個距離開始減速
        [SerializeField] private float _arrivalGain = 4f;      // k：越大越快修正速度，越不會衝過頭

        [Header("Pursuit / Evasion")]
        [SerializeField] private float _predictionFactor = 0.25f;  // T = D × c 的 c
        [SerializeField] private float _maxPredictionTime = 2f;    // T 的上限，避免離很遠時預測到誇張的位置
        [SerializeField] private float _panicDistance = 8f;        // Evasion：玩家進到這個距離內才逃

        [Header("Wander")]
        [SerializeField] private float _wanderDistance = 2f;   // 圓心在前方多遠
        [SerializeField] private float _wanderRadius = 1f;     // 圓的半徑 (距離 2、半徑 1 → 最多偏 30°)
        [SerializeField] private float _wanderJitter = 15f;    // 目標點每幀在圓上最多挪幾度

        [Header("Test (Part 1-2)")]
        [SerializeField] private Transform _testTarget;         // 先拖 Player 進來測試
        [SerializeField] private bool _useArrival = true;       // 勾掉 = 用 Seek，demo 時方便對照

        private Vector3 _velocity;                       // 目前速度 v
        private float _wanderAngle;                      // 目標點在圓上的角度 (度)，保留到下一幀
        public Vector3 Velocity => _velocity;            // 之後 Pursuit/Evasion 要讀別人的速度

        private void Awake()
        {
            _wanderAngle = Random.Range(-90f, 90f);      // 每個小孩起始角度不同，才不會全部往同一邊轉
        }

        private void Update()
        {
            if (_testTarget == null) return;     // 群體裡的小孩沒有 test target，交給 KidGroup 推動

            Vector3 force = _useArrival ? Arrival(_testTarget.position) : Seek(_testTarget.position);
            Step(force, Time.deltaTime);
        }

        // Euler integration（KidGroup 每幀呼叫）
        public void Step(Vector3 force, float dt)
        {
            force.y = 0f;                                                   // 只在地面 (XZ 平面) 上動
            force = Vector3.ClampMagnitude(force, _maxForce);
            Vector3 acceleration = force / _mass;
            _velocity = Vector3.ClampMagnitude(_velocity + acceleration * dt, _maxSpeed);
            transform.position += _velocity * dt;

            // 轉向朝向速度方向
            if (_velocity.sqrMagnitude > 0.09f)
                transform.rotation = Quaternion.LookRotation(_velocity);

            // Scene 視窗除錯用：綠 = 速度，紅 = 轉向力
            Debug.DrawRay(transform.position, _velocity, Color.green);
            Debug.DrawRay(transform.position, force, Color.red);
        }

        // steer_force = desired_velocity - velocity
        public Vector3 Seek(Vector3 target)
        {
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            Vector3 desired = toTarget.normalized * _maxSpeed;
            return desired - _velocity;
        }
        
        public Vector3 Arrival(Vector3 target)
        {
            Vector3 offset = target - transform.position;        // target_offset
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance < 0.001f)
                return -_velocity;                               // 已經在目標上：把剩下的速度煞掉

            float rampedSpeed = _maxSpeed * (distance / _slowingDistance);
            float clippedSpeed = Mathf.Min(rampedSpeed, _maxSpeed);
            Vector3 desired = (clippedSpeed / distance) * offset;
            return _arrivalGain * (desired - _velocity);                 // k × (desired − velocity)
        }

        // Flee = Seek 反過來，想要的速度是「背對威脅」全速跑
        public Vector3 Flee(Vector3 threat)
        {
            Vector3 away = transform.position - threat;
            away.y = 0f;
            Vector3 desired = away.normalized * _maxSpeed;
            return desired - _velocity;
        }

        // 預測目標 T 秒後的位置，T = D × c
        private Vector3 PredictPosition(Vector3 quarryPos, Vector3 quarryVel)
        {
            float distance = Vector3.Distance(transform.position, quarryPos);
            float T = Mathf.Min(distance * _predictionFactor, _maxPredictionTime);
            Vector3 predicted = quarryPos + quarryVel * T;

            Debug.DrawLine(transform.position, predicted, Color.yellow);        // Scene 視窗：黃線 = 瞄準的預測點
            return predicted;
        }

        // Pursuit：追預測點 (用 Arrival，追到時會停下而不是繞圈)
        public Vector3 Pursuit(Vector3 quarryPos, Vector3 quarryVel)
        {
            Vector3 predicted = PredictPosition(quarryPos, quarryVel);
            return Arrival(predicted);
        }

        // Evasion：威脅靠近時，逃離它的預測點；夠遠了就停下
        public Vector3 Evasion(Vector3 threatPos, Vector3 threatVel)
        {
            Vector3 offset = transform.position - threatPos;
            offset.y = 0f;
            if (offset.magnitude > _panicDistance)
                return -_velocity;

            Vector3 predicted = PredictPosition(threatPos, threatVel);
            return Flee(predicted);
        }

        public Vector3 Wander()
        {
            // 1. 目標點在圓上隨機挪一點點 (保留上一幀的角度，只加一個小變化)
            _wanderAngle += Random.Range(-_wanderJitter, _wanderJitter);

            // 2. 圓心：前進方向往前 wanderDistance
            Vector3 forward = _velocity.sqrMagnitude > 0.01f ? _velocity.normalized : transform.forward;
            Vector3 circleCenter = transform.position + forward * _wanderDistance;

            // 3. 圓上的目標點：把前進方向轉 _wanderAngle 度，長度設為半徑
            Vector3 offset = Quaternion.Euler(0f, _wanderAngle, 0f) * forward * _wanderRadius;
            Vector3 target = circleCenter + offset;

            Debug.DrawLine(transform.position, circleCenter, Color.cyan);          // 青線：小孩 → 圓心
            Debug.DrawLine(circleCenter, target, Color.magenta);                   // 紫線：圓心 → 目標點

            // 4. 朝目標點 Seek
            return Seek(target);
        }

        // Separation — 對每個鄰居算「離開它」的方向，越近權重越大，全部加總
        public Vector3 Separation(IReadOnlyList<SteeringAgent> group, float radius)
        {
            Vector3 sum = Vector3.zero;
            foreach (SteeringAgent other in group)
            {
                if (other == this) continue;                                  // 跳過自己

                Vector3 away = transform.position - other.transform.position;  // 從鄰居指向自己
                away.y = 0f;
                float d = away.magnitude;
                if (d < 0.0001f || d > radius) continue;

                sum += away.normalized * (1f / (SeparationK + d));
            }
            return sum;
        }

        // Cohesion — 算出附近鄰居的平均位置 (重心)，然後 Seek 過去
        public Vector3 Cohesion(IReadOnlyList<SteeringAgent> group, float radius)
        {
            Vector3 center = Vector3.zero;
            int count = 0;
            foreach (SteeringAgent other in group)
            {
                if (other == this) continue;
                if (Vector3.Distance(transform.position, other.transform.position) > radius) continue;

                center += other.transform.position;
                count++;
            }
            if (count == 0) return Vector3.zero;                               // 附近沒人：不出力

            center /= count;
            return Seek(center);
        }
    }
}