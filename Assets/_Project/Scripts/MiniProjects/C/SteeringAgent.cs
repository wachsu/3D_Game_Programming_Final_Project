using UnityEngine;

namespace Game.MiniProjects.C
{
    // Mini project 4.C.2：一隻 agent = Simple Vehicle Model
    // 只有位置、速度、質量，每幀算出一個 steering force，再用 Euler integration 更新位置
    public class SteeringAgent : MonoBehaviour
    {
        [Header("Vehicle")]
        [SerializeField] private float _mass = 1f;       // 質量 m
        [SerializeField] private float _maxSpeed = 4f;   // 最高速度 (小孩跑比玩家走路 2 m/s 快)
        [SerializeField] private float _maxForce = 8f;   // 最大轉向力 (越大轉彎越急)

        [Header("Arrival")]
        [SerializeField] private float _slowingDistance = 3f;  // 進入這個距離開始減速
        [SerializeField] private float _arrivalGain = 4f;      // k：越大越快修正速度，越不會衝過頭

        [Header("Pursuit / Evasion")]
        [SerializeField] private float _predictionFactor = 0.25f;  // 投影片 p.24 的 c：T = D × c
        [SerializeField] private float _maxPredictionTime = 2f;    // T 的上限，避免離很遠時預測到誇張的位置
        [SerializeField] private float _panicDistance = 8f;        // Evasion：玩家進到這個距離內才逃

        [Header("Test (Part 1-2)")]
        [SerializeField] private Transform _testTarget;         // 先拖 Player 進來測試
        [SerializeField] private bool _useArrival = true;       // 勾掉 = 用 Seek，demo 時方便對照

        private Vector3 _velocity;                       // 目前速度 v
        public Vector3 Velocity => _velocity;            // 之後 Pursuit/Evasion 要讀別人的速度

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
            if (_velocity.sqrMagnitude > 0.01f)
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
    }
}