using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Level
{
    public sealed class TheaterPushInteraction : MonoBehaviour
    {
        [Serializable]
        private sealed class Obstacle
        {
            public Collider Collider;
            [NonSerialized] public bool IsPopcorn;
            [Min(0.1f)] public float ModelHeight = 0.55f;
        }

        [Serializable]
        private sealed class ScreeningRoom
        {
            public string Name;
            public Transform RoomRoot;
            public Vector2 CenterXZ;
            public Vector2 SizeXZ;
            [Min(0f)] public float ReleaseHeight;
            [Min(0)] public int PopcornCount;
            [Min(0)] public int SodaCount;
        }

        [SerializeField] private Obstacle _popcornTemplate;
        [SerializeField] private Obstacle _sodaTemplate;
        [SerializeField] private ScreeningRoom[] _rooms = Array.Empty<ScreeningRoom>();
        [SerializeField, Min(1)] private int _itemsPerBatch = 8;
        [SerializeField, Min(0.02f)] private float _batchInterval = 0.35f;
        [SerializeField, Min(0.1f)] private float _pushRange = 1.5f;
        [SerializeField, Min(0f)] private float _walkPushSpeed = 1.2f;
        [SerializeField, Min(0.1f)] private float _kickSpeed = 6f;

        [SerializeField] private AudioClip _popcornKickSound;
        [SerializeField] private AudioClip _sodaKickSound;

        private readonly List<Obstacle> _obstacles = new();
        private readonly HashSet<Rigidbody> _spawnedBodies = new();
        private CharacterController _controller;
        private TheaterPlayerContact _playerContact;

        private void Awake()
        {
            Rigidbody popcorn = _popcornTemplate?.Collider?.attachedRigidbody;
            Rigidbody soda = _sodaTemplate?.Collider?.attachedRigidbody;
            if (popcorn == null || soda == null)
            {
                Debug.LogWarning("Assign the popcorn and soda Rigidbody templates.", this);
                return;
            }

            popcorn.gameObject.SetActive(false);
            soda.gameObject.SetActive(false);
            foreach (ScreeningRoom room in _rooms)
            {
                if (room.RoomRoot != null && (room.PopcornCount > 0 || room.SodaCount > 0))
                    StartCoroutine(DropObstacles(room, popcorn, soda));
            }
        }

        private IEnumerator DropObstacles(ScreeningRoom room, Rigidbody popcorn, Rigidbody soda)
        {
            const float wallClearance = 0.55f;
            const float minimumSpacing = 0.75f;
            Vector2 halfSize = room.SizeXZ * 0.5f - Vector2.one * wallClearance;
            if (halfSize.x <= 0f || halfSize.y <= 0f)
            {
                Debug.LogWarning($"The drop area for {room.Name} is too small.", this);
                yield break;
            }

            int popcornLeft = Mathf.Max(0, room.PopcornCount);
            int sodaLeft = Mathf.Max(0, room.SodaCount);
            var batchPositions = new List<Vector2>();
            var delay = new WaitForSeconds(Mathf.Max(0.02f, _batchInterval));

            while (popcornLeft > 0 || sodaLeft > 0)
            {
                batchPositions.Clear();
                int batchSize = Mathf.Min(Mathf.Max(1, _itemsPerBatch), popcornLeft + sodaLeft);
                for (int attempt = 0; attempt < batchSize * 12 && batchPositions.Count < batchSize; attempt++)
                {
                    var point = room.CenterXZ + new Vector2(
                        UnityEngine.Random.Range(-halfSize.x, halfSize.x),
                        UnityEngine.Random.Range(-halfSize.y, halfSize.y));
                    if (batchPositions.Exists(other => (point - other).sqrMagnitude < minimumSpacing * minimumSpacing))
                        continue;

                    batchPositions.Add(point);
                    if (UnityEngine.Random.Range(0, popcornLeft + sodaLeft) < popcornLeft)
                    {
                        SpawnObstacle(room, point, popcorn, _popcornTemplate.ModelHeight, true);
                        popcornLeft--;
                    }
                    else
                    {
                        SpawnObstacle(room, point, soda, _sodaTemplate.ModelHeight, false);
                        sodaLeft--;
                    }
                }

                if (popcornLeft > 0 || sodaLeft > 0)
                    yield return delay;
            }
        }

        private void SpawnObstacle(ScreeningRoom room, Vector2 point, Rigidbody template, float height, bool isPopcorn)
        {
            Rigidbody copy = Instantiate(template, room.RoomRoot);
            copy.transform.SetLocalPositionAndRotation(
                new Vector3(point.x, room.ReleaseHeight, point.y), Quaternion.identity);
            copy.gameObject.SetActive(true);

            var obstacle = new Obstacle
            {
                Collider = copy.GetComponentInChildren<Collider>(),
                ModelHeight = height,
                IsPopcorn = isPopcorn
            };
            FitCollider(obstacle);
            copy.transform.localRotation = UnityEngine.Random.rotationUniform;
            _obstacles.Add(obstacle);
            _spawnedBodies.Add(copy);
        }

        private static void FitCollider(Obstacle obstacle)
        {
            Rigidbody rigidbody = obstacle.Collider != null ? obstacle.Collider.attachedRigidbody : null;
            if (rigidbody == null || rigidbody.transform.childCount == 0)
                return;

            Transform body = rigidbody.transform;
            Transform model = body.GetChild(0);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;

            Bounds bounds = GetBounds(renderers);
            if (bounds.size.y < 0.001f)
                return;

            model.localScale *= obstacle.ModelHeight / bounds.size.y;
            bounds = GetBounds(renderers);
            model.position += new Vector3(body.position.x - bounds.center.x,
                body.position.y - bounds.min.y + 0.015f, body.position.z - bounds.center.z);

            if (obstacle.Collider is BoxCollider box)
            {
                bounds = GetBounds(renderers);
                box.center = body.InverseTransformPoint(bounds.center);
                box.size = bounds.size;
            }
        }

        private static Bounds GetBounds(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private void Update()
        {
            if (_playerContact == null)
                BindPlayer();

            if (_controller != null && _controller.enabled &&
                Keyboard.current?.fKey.wasPressedThisFrame == true)
                KickObstacle();
        }

        private void BindPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null || !player.TryGetComponent(out _controller))
                return;

            if (!player.TryGetComponent(out _playerContact))
                _playerContact = player.AddComponent<TheaterPlayerContact>();

            _playerContact.Contact += PushOnContact;
        }

        private void OnDisable()
        {
            if (_playerContact != null)
                _playerContact.Contact -= PushOnContact;

            _playerContact = null;
            _controller = null;
        }

        private void PushOnContact(ControllerColliderHit hit)
        {
            Rigidbody body = hit.rigidbody;
            if (body == null || body.isKinematic || !_spawnedBodies.Contains(body))
                return;

            Vector3 direction = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up);
            if (direction.sqrMagnitude < 0.01f || hit.normal.y > 0.65f)
                return;

            direction.Normalize();
            if (Vector3.Dot(direction, hit.normal) >= -0.1f)
                return;

            Vector3 velocity = body.linearVelocity;
            float speedToAdd = _walkPushSpeed - Vector3.Dot(velocity, direction);
            if (_walkPushSpeed > 0f && speedToAdd > 0f)
                body.linearVelocity = velocity + direction * speedToAdd;
        }

        private void KickObstacle()
        {
            Bounds playerBounds = _controller.bounds;
            Vector3 forward = Vector3.ProjectOnPlane(_controller.transform.forward, Vector3.up).normalized;
            float closest = _pushRange;
            Rigidbody nearest = null;
            Obstacle closestObstacle = null;
            Vector3 pushDirection = Vector3.zero;

            foreach (Obstacle obstacle in _obstacles)
            {
                Collider collider = obstacle.Collider;
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
                    continue;
                Rigidbody body = collider.attachedRigidbody;
                if (body == null || body.isKinematic)
                    continue;

                Vector3 target = collider.bounds.center;
                if (target.y < playerBounds.min.y - 0.3f || target.y > playerBounds.max.y)
                    continue;

                Vector3 origin = playerBounds.center;
                origin.y = Mathf.Clamp(target.y, playerBounds.min.y + 0.1f, playerBounds.max.y);
                Vector3 offset = Vector3.ProjectOnPlane(target - origin, Vector3.up);
                if (offset.sqrMagnitude < 0.0001f || Vector3.Dot(offset.normalized, forward) < 0.5f)
                    continue;

                float distance = Vector3.Distance(origin, collider.ClosestPoint(origin));
                if (distance >= closest)
                    continue;

                if (Physics.Linecast(origin, target, out var hit, ~0, QueryTriggerInteraction.Ignore) &&
                    hit.collider != collider)
                    continue;

                closest = distance;
                nearest = body;
                closestObstacle = obstacle;
                pushDirection = offset.normalized;
            }

            if (nearest == null)
                return;

            float speedToAdd = _kickSpeed - Vector3.Dot(nearest.linearVelocity, pushDirection);
            if (speedToAdd <= 0f)
                return;

            nearest.AddForce(pushDirection * speedToAdd, ForceMode.VelocityChange);
            bool popcorn = closestObstacle.IsPopcorn;
            Vector3 opening = nearest.transform.TransformPoint(Vector3.up * closestObstacle.ModelHeight * 0.9f);
            LevelInteractionFx.Play(transform,
                popcorn ? LevelInteractionFx.Effect.Popcorn : LevelInteractionFx.Effect.Soda,
                popcorn ? _popcornKickSound : _sodaKickSound, opening, (pushDirection + Vector3.up).normalized);
        }
    }
}

