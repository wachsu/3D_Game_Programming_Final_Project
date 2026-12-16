
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    public sealed class LocalizedBallPit : MonoBehaviour
    {
        [Header("Ball")]
        [SerializeField] private GameObject ballPrefab;
        [SerializeField, Min(1)] private int ballCount = 2000;
        [SerializeField, Min(0.01f)] private float ballDiameter = 0.3f;

        [Header("Spawn Area")]
        [SerializeField]
        private Vector3 areaSize = new Vector3(5f, 2f, 4f);

        [SerializeField, Min(0f)] private float spawnHeightOffset;

        [SerializeField, Min(1)] private int maxAttemptsPerBall = 200;

        [Header("Physics")]
        [SerializeField] private LayerMask obstacleLayers = ~0;

        [Header("Colors")]
        [SerializeField]
        private Color[] ballColors =
        {
            Color.red,
            Color.yellow,
            Color.blue,
            Color.green,
            Color.magenta
        };

        [Header("Spawn Timing")]
        [SerializeField] private int ballsPerBatch = 20;
        [SerializeField] private float batchInterval = 0.001f;

        [Header("Localized Physics")]
        [SerializeField, Min(0.1f)] private float _activateRadius = 2.5f;
        [SerializeField, Min(0.1f)] private float _freezeRadius = 3f;
        [SerializeField, Min(0f)] private float _pushSpeed = 2f;
        [SerializeField, Min(0f)] private float _liftSpeed = 2.7f;

        private const float RefreshInterval = 0.1f;
        private const float SettleTime = 0.4f;
        private const float LinearSpeedSquared = 0.0025f;
        private const float AngularSpeedSquared = 0.0625f;

        private readonly Dictionary<Rigidbody, float> _balls = new Dictionary<Rigidbody, float>();
        private readonly List<Rigidbody> _bodies = new List<Rigidbody>();
        private CharacterController _player;
        private BallPitPlayerPush _playerPush;
        private bool _finishedSpawning;
        private float _nextRefresh;

        private IEnumerator Start()
        {
            yield return SpawnBalls();
            _finishedSpawning = true;
        }

        private IEnumerator SpawnBalls()
        {
            if (ballPrefab == null || ballDiameter <= 0f)
                yield break;

            float radius = ballDiameter * 0.5f;
            int spawned = 0;

            while (spawned < ballCount)
            {
                int batchTarget = Mathf.Min(ballsPerBatch, ballCount - spawned);

                for (int i = 0; i < batchTarget; i++)
                {
                    bool found = false;
                    Vector3 spawnPosition = Vector3.zero;

                    for (int attempt = 0; attempt < maxAttemptsPerBall; attempt++)
                    {
                        Vector3 localPosition = new Vector3(
                            Random.Range(-areaSize.x / 2f + radius, areaSize.x / 2f - radius),
                            spawnHeightOffset + Random.Range(radius, areaSize.y - radius),
                            Random.Range(-areaSize.z / 2f + radius, areaSize.z / 2f - radius)
                        );

                        Vector3 candidate = transform.TransformPoint(localPosition);
                        bool blocked = Physics.CheckSphere(
                            candidate,
                            radius * 0.98f,
                            obstacleLayers,
                            QueryTriggerInteraction.Ignore
                        );

                        if (blocked)
                            continue;

                        spawnPosition = candidate;
                        found = true;
                        break;
                    }

                    if (!found)
                    {
                        Debug.LogWarning(
                            $"Cannot find space for ball {spawned + 1}. " +
                            "Increase spawn height or decrease batch size."
                        );
                        yield break;
                    }

                    GameObject ball = Instantiate(ballPrefab, spawnPosition, Quaternion.identity);
                    ball.transform.localScale = Vector3.one * ballDiameter;

                    Renderer ballRenderer = ball.GetComponent<Renderer>();

                    if (ballRenderer != null && ballColors.Length > 0)
                    {
                        ballRenderer.material.color = ballColors[Random.Range(0, ballColors.Length)];
                    }

                    Rigidbody rb = ball.GetComponent<Rigidbody>();

                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.useGravity = true;
                        rb.WakeUp();
                        OnBallSpawned(rb);
                    }

                    spawned++;
                }

                yield return new WaitForSeconds(batchInterval);
            }

            Debug.Log($"Finished spawning {spawned} balls.");
        }

        private void OnBallSpawned(Rigidbody body)
        {
            body.transform.SetParent(transform, true);
            _bodies.Add(body);
            _balls.Add(body, Time.fixedTime);
            if (_playerPush != null && body.TryGetComponent(out SphereCollider ball))
                _playerPush.IgnorePlayerCollision(ball);
        }

        private void FixedUpdate()
        {
            float now = Time.fixedTime;
            if (now >= _nextRefresh)
            {
                _nextRefresh = now + RefreshInterval;
                FindPlayer();
                if (_finishedSpawning)
                    RefreshBalls(now);
            }

            if (_playerPush != null && ballPrefab != null)
                _playerPush.UpdateBallContact(this, ballPrefab.layer, ballDiameter,
                    _pushSpeed, _liftSpeed, _finishedSpawning);
        }

        private void RefreshBalls(float now)
        {
            bool hasPlayer = _player != null && _player.enabled;
            Vector3 playerCenter = hasPlayer ? _player.bounds.center : Vector3.zero;
            float activateSquared = _activateRadius * _activateRadius;
            float freezeRadius = Mathf.Max(_freezeRadius, _activateRadius + 0.1f);
            float freezeSquared = freezeRadius * freezeRadius;

            foreach (Rigidbody body in _bodies)
            {
                if (body == null)
                    continue;

                Vector3 offset = body.position - playerCenter;
                bool playerOnFloor = hasPlayer && Mathf.Abs(offset.y) <= freezeRadius;
                offset.y = 0f;
                float distanceSquared = offset.sqrMagnitude;

                if (body.isKinematic)
                {
                    if (playerOnFloor && distanceSquared <= activateSquared)
                    {
                        body.isKinematic = false;
                        body.WakeUp();
                        _balls[body] = now;
                    }
                    continue;
                }

                if ((playerOnFloor && distanceSquared <= freezeSquared) ||
                    body.linearVelocity.sqrMagnitude > LinearSpeedSquared ||
                    body.angularVelocity.sqrMagnitude > AngularSpeedSquared)
                {
                    _balls[body] = now;
                    continue;
                }

                if (body.IsSleeping() || now - _balls[body] >= SettleTime)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.isKinematic = true;
                }
            }
        }

        internal bool OwnsBall(Rigidbody body) => body != null && _balls.ContainsKey(body);

        private void FindPlayer()
        {
            if (_player != null && _playerPush != null && _player.gameObject.activeInHierarchy)
                return;

            if (_playerPush != null)
            {
                _playerPush.enabled = false;
                Destroy(_playerPush);
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            _player = player != null ? player.GetComponent<CharacterController>() : null;
            if (_player != null)
            {
                _playerPush = _player.gameObject.AddComponent<BallPitPlayerPush>();
                foreach (Rigidbody body in _bodies)
                {
                    if (body != null && body.TryGetComponent(out SphereCollider ball))
                        _playerPush.IgnorePlayerCollision(ball);
                }
            }
        }

        private void OnDisable()
        {
            if (_playerPush != null)
                _playerPush.SetStationaryColliderEnabled(false);
        }

        private void OnDestroy()
        {
            if (_playerPush != null)
                Destroy(_playerPush);
        }
    }
}
