using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 鏡頭避開障礙物。在 CameraFollow 之後執行，把它算好的鏡頭位置修正成「看得到玩家的頭」：
    /// 1. 拉近：從頭往鏡頭的方向掃一顆球，碰到牆就把鏡頭停在牆前面。
    /// 2. 調整角度：拉近後離頭太近 (例如背貼著牆) 時，把鏡頭往上抬，找一個夠遠的角度往下看。
    /// 鏡頭一直在「從頭出發的直線」上，所以頭和鏡頭之間不會有東西擋住。
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class CameraObstacleAvoidance : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CameraFollow follow;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = (1 << 0) | (1 << 8) | (1 << 9);
        [SerializeField, Tooltip("掃描用的球半徑。要比玩家的碰撞半徑 (0.3) 小，玩家貼著牆時球才不會一開始就卡在牆裡")]
        private float probeRadius = 0.2f;
        [SerializeField] private float wallPadding = 0.05f;
        [SerializeField] private float ignoreSmallerThan = 0.4f;
        [SerializeField] private bool ignoreDynamicRigidbodies = true;

        [Header("Angle")]
        [SerializeField, Tooltip("鏡頭離頭至少要這麼遠 (公尺)，不夠遠就把鏡頭往上抬")]
        private float comfortDistance = 0.9f;
        [SerializeField, Tooltip("最多抬到幾度 (90 = 正上方)")]
        private float maxAutoPitch = 80f;
        [SerializeField, Tooltip("找角度時每次多抬幾度")]
        private float pitchStep = 5f;

        [Header("Near Clip")]
        [SerializeField] private float closeDistance = 1.0f;
        [SerializeField] private float closeNearClip = 0.05f;

        [Header("Smoothing")]
        [SerializeField] private float returnSmoothTime = 0.3f;
        [SerializeField] private float angleSmoothTime = 0.2f;

        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private Collider[] _playerColliders = new Collider[0];
        private Transform _cachedPlayer;

        private float _distance = -1f;     // 目前鏡頭離頭多遠；-1 = 還沒開始，直接跳到目標值
        private float _distanceVel;
        private float _extraPitch;         // 目前額外抬了幾度
        private float _extraPitchVel;

        private Camera _camera;
        private float _defaultNearClip = -1f;

        private void Awake()
        {
            if (follow == null)
                follow = GetComponent<CameraFollow>();
            _camera = GetComponent<Camera>();
            if (_camera != null)
                _defaultNearClip = _camera.nearClipPlane;
        }

        private void OnEnable() => ResetState();

        private void OnDisable()
        {
            if (_camera != null && _defaultNearClip > 0f)
                _camera.nearClipPlane = _defaultNearClip;
        }

        private void UpdateNearClip(bool close)
        {
            if (_camera == null || _defaultNearClip <= 0f)
                return;
            float target = close ? Mathf.Min(closeNearClip, _defaultNearClip) : _defaultNearClip;
            if (!Mathf.Approximately(_camera.nearClipPlane, target))
                _camera.nearClipPlane = target;
        }

        public void ResetState()
        {
            _distance = -1f;
            _extraPitch = 0f;
            _distanceVel = _extraPitchVel = 0f;
        }

        private void LateUpdate()
        {
            if (follow == null || follow.player == null || Time.timeScale == 0f)
                return;   // 暫停時 CameraFollow 也不動

            Transform player = follow.player;
            if (player != _cachedPlayer)
            {
                _cachedPlayer = player;
                _playerColliders = player.GetComponentsInChildren<Collider>(true);
                ResetState();
            }

            if (follow.IsFirstPerson)
            {
                ResetState();
                UpdateNearClip(false);
                return;
            }

            Vector3 pivot = follow.Pivot;

            // 1. 先決定要不要抬高角度，慢慢轉過去，畫面才不會跳
            _extraPitch = Mathf.SmoothDamp(_extraPitch, FindExtraPitch(pivot), ref _extraPitchVel, angleSmoothTime);

            // 2. 用「這一幀實際的角度」再掃一次，轉到一半時也不會穿牆
            Quaternion rotation = follow.OrbitRotation(_extraPitch);
            Vector3 toCamera = rotation * follow.CameraOffset;
            Vector3 direction = toCamera.normalized;
            float allowed = AllowedDistance(pivot, direction, toCamera.magnitude);

            // 3. 變近要馬上變 (不然會穿牆)，變遠才慢慢退回去
            _distance = Approach(_distance, allowed, ref _distanceVel);

            transform.SetPositionAndRotation(pivot + direction * _distance, rotation);
            UpdateNearClip(_distance < closeDistance);
        }

        // 要額外往上抬幾度，鏡頭才能離頭夠遠。原本的角度就夠遠時回傳 0
        // 從原本的角度開始一次加 pitchStep 度，用第一個夠遠的；都不夠遠就用最遠的那個
        private float FindExtraPitch(Vector3 pivot)
        {
            Vector3 offset = follow.CameraOffset;
            float full = offset.magnitude;
            float enough = Mathf.Min(comfortDistance, full);
            float maxExtra = Mathf.Max(0f, maxAutoPitch - follow.Pitch);

            float best = 0f;
            float bestDistance = -1f;
            for (float extra = 0f; extra <= maxExtra; extra += pitchStep)
            {
                Vector3 direction = (follow.OrbitRotation(extra) * offset).normalized;
                float distance = AllowedDistance(pivot, direction, full);
                if (distance >= enough)
                    return extra;
                if (distance > bestDistance + 0.1f)   // 差一點點就不換，角度才不會抖
                {
                    bestDistance = distance;
                    best = extra;
                }
            }
            return best;
        }

        // 從頭往 direction 最多能退多遠，不會碰到障礙物
        private float AllowedDistance(Vector3 pivot, Vector3 direction, float maxDistance)
        {
            return Cast(pivot, direction, maxDistance, out float hit)
                ? Mathf.Max(0f, hit - wallPadding)
                : maxDistance;
        }

        private float Approach(float current, float target, ref float velocity)
        {
            if (current < 0f || target <= current)
            {
                velocity = 0f;
                return target;
            }
            return Mathf.SmoothDamp(current, target, ref velocity, returnSmoothTime);
        }

        private bool Cast(Vector3 origin, Vector3 direction, float maxDistance, out float hitDistance)
        {
            hitDistance = maxDistance;
            if (maxDistance <= 1e-4f)
                return false;

            // 有些模型的牆或天花板只有一面 (例如電梯車廂的天花板)，物理掃描預設只碰得到正面，
            // 從裡面往外掃會直接穿過去。掃描時暫時打開「也碰背面」，掃完馬上還原，不影響其他腳本
            bool hitBackfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            int count = Physics.SphereCastNonAlloc(origin, probeRadius, direction, _hits, maxDistance,
                collisionMask, QueryTriggerInteraction.Ignore);
            Physics.queriesHitBackfaces = hitBackfaces;

            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.distance <= 0f && hit.point == Vector3.zero)
                    continue;
                if (ShouldIgnore(hit.collider))
                    continue;
                if (hit.distance < hitDistance)
                {
                    hitDistance = hit.distance;
                    found = true;
                }
            }
            return found;
        }

        private bool ShouldIgnore(Collider col)
        {
            for (int i = 0; i < _playerColliders.Length; i++)
                if (_playerColliders[i] == col)
                    return true;

            if (ignoreDynamicRigidbodies)
            {
                Rigidbody rb = col.attachedRigidbody;
                if (rb != null && !rb.isKinematic)
                    return true;
            }

            Vector3 size = col.bounds.size;
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < ignoreSmallerThan;
        }

        private void OnValidate()
        {
            probeRadius = Mathf.Max(0.05f, probeRadius);
            comfortDistance = Mathf.Max(0f, comfortDistance);
            maxAutoPitch = Mathf.Clamp(maxAutoPitch, 0f, 85f);
            pitchStep = Mathf.Max(1f, pitchStep);
            returnSmoothTime = Mathf.Max(0.01f, returnSmoothTime);
            angleSmoothTime = Mathf.Max(0.01f, angleSmoothTime);
        }
    }
}
