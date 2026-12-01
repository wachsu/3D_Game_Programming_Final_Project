using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class BallPitPlayerPush : MonoBehaviour
    {
        private const float PushLead = 0.22f;
        private const float PushHeight = 1.05f;
        private const float MaxLiftHeight = 0.65f;
        private const float LiftCooldown = 0.5f;

        private readonly Collider[] _nearby = new Collider[128];
        private readonly RaycastHit[] _obstructions = new RaycastHit[12];
        private readonly Dictionary<Rigidbody, float> _nextLiftAt = new Dictionary<Rigidbody, float>();
        private CharacterController _controller;
        private Rigidbody _stationaryBody;
        private CapsuleCollider _stationaryCollider;

        private void Awake() => _controller = GetComponent<CharacterController>();

        internal void UpdateBallContact(LocalizedBallPit pit, int ballLayer, float ballDiameter,
            float pushSpeed, float liftSpeed, bool pushEnabled)
        {
            if (!_controller.enabled)
            {
                SetStationaryColliderEnabled(false);
                return;
            }

            Bounds bounds = _controller.bounds;
            Vector3 movement = _controller.velocity;
            movement.y = 0f;
            bool isMoving = movement.sqrMagnitude > 0.01f;
            if (isMoving)
                SetStationaryColliderEnabled(false);
            else
                UpdateStationaryCollider(bounds, ballLayer);

            if (pushEnabled)
                PushNearby(pit, ballLayer, ballDiameter, pushSpeed, liftSpeed, bounds, movement, isMoving);
        }

        private void UpdateStationaryCollider(Bounds bounds, int ballLayer)
        {
            if (_stationaryCollider == null)
            {
                var proxy = new GameObject("Ball-only player collider") { layer = gameObject.layer };
                _stationaryBody = proxy.AddComponent<Rigidbody>();
                _stationaryBody.isKinematic = true;
                _stationaryBody.useGravity = false;
                _stationaryBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                _stationaryCollider = proxy.AddComponent<CapsuleCollider>();
                _stationaryCollider.enabled = false;
                _stationaryCollider.includeLayers = 1 << ballLayer;
                _stationaryCollider.excludeLayers = ~(1 << ballLayer);
                _stationaryCollider.layerOverridePriority = 1;
            }

            // This body receives ball contacts without transferring them to the player motor.
            float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            if (!Mathf.Approximately(_stationaryCollider.radius, radius))
                _stationaryCollider.radius = radius;
            if (!Mathf.Approximately(_stationaryCollider.height, bounds.size.y))
                _stationaryCollider.height = bounds.size.y;

            if (!_stationaryCollider.enabled)
                _stationaryBody.position = bounds.center;
            else if (_stationaryBody.position != bounds.center)
                _stationaryBody.MovePosition(bounds.center);

            SetStationaryColliderEnabled(true);
        }

        internal void SetStationaryColliderEnabled(bool enabled)
        {
            if (_stationaryCollider != null && _stationaryCollider.enabled != enabled)
                _stationaryCollider.enabled = enabled;
        }

        private void OnDisable() => SetStationaryColliderEnabled(false);

        private void OnDestroy()
        {
            if (_stationaryBody != null)
                Destroy(_stationaryBody.gameObject);
        }

        private void PushNearby(LocalizedBallPit pit, int ballLayer, float ballDiameter,
            float pushSpeed, float liftSpeed, Bounds bounds, Vector3 movement, bool isMoving)
        {
            float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            Vector3 ahead = isMoving ? movement.normalized * PushLead : Vector3.zero;
            Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            Vector3 basePoint = feet + ahead;
            float queryRadius = radius + ahead.magnitude;
            int count = Physics.OverlapCapsuleNonAlloc(basePoint + Vector3.up * radius,
                basePoint + Vector3.up * Mathf.Max(radius, PushHeight - radius),
                queryRadius, _nearby, 1 << ballLayer, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider ball = _nearby[i];
                Rigidbody body = ball.attachedRigidbody;
                if (!pit.OwnsBall(body))
                    continue;

                IgnorePlayerCollision(ball);
                if (!isMoving || body.isKinematic)
                    continue;

                Vector3 offset = body.position - feet;
                float height = offset.y;
                if (height < -ballDiameter * 0.5f || height > PushHeight)
                    continue;

                offset.y = 0f;
                float ballRadius = ballDiameter * 0.5f;
                float contactRadius = radius + ballRadius;
                if (offset.sqrMagnitude > contactRadius * contactRadius)
                {
                    Vector3 anticipatedOffset = offset - ahead;
                    if (ahead == Vector3.zero || Vector3.Dot(offset, ahead) <= 0f ||
                        anticipatedOffset.sqrMagnitude > contactRadius * contactRadius)
                        continue;
                }

                Vector3 outward = offset.sqrMagnitude > 0.0001f ? offset.normalized : transform.right;
                Squeeze(ball, body, outward, height, ballDiameter, pushSpeed, liftSpeed);
            }
        }

        internal void IgnorePlayerCollision(Collider ball)
        {
            if (_controller.enabled && !Physics.GetIgnoreCollision(_controller, ball))
                Physics.IgnoreCollision(_controller, ball);
        }

        private void Squeeze(Collider ball, Rigidbody body, Vector3 outward, float height,
            float diameter, float pushSpeed, float liftSpeed)
        {
            float probeRadius = diameter * 0.3f;
            float sideDistance = diameter * 0.75f;
            Vector3 direction = outward;
            bool blocked = IsBlocked(ball, body.position, probeRadius, direction, sideDistance);
            if (blocked)
            {
                Vector3 tangent = Vector3.Cross(Vector3.up, outward);
                direction = (outward + tangent).normalized;
                blocked = IsBlocked(ball, body.position, probeRadius, direction, sideDistance);
                if (blocked)
                {
                    direction = (outward - tangent).normalized;
                    blocked = IsBlocked(ball, body.position, probeRadius, direction, sideDistance);
                }
            }

            Vector3 originalVelocity = body.linearVelocity;
            Vector3 velocity = originalVelocity;
            if (blocked)
            {
                direction = outward;
                bool ready = !_nextLiftAt.TryGetValue(body, out float nextLift) || Time.fixedTime >= nextLift;
                if (liftSpeed > 0f && ready && height < MaxLiftHeight && velocity.y <= 0.2f &&
                    !IsBlocked(ball, body.position, probeRadius, Vector3.up, diameter * 0.8f))
                {
                    velocity.y = liftSpeed;
                    _nextLiftAt[body] = Time.fixedTime + LiftCooldown;
                }
            }

            float outwardSpeed = Vector3.Dot(velocity, direction);
            if (outwardSpeed < pushSpeed)
                velocity += direction * (pushSpeed - outwardSpeed);
            if (velocity != originalVelocity)
                body.linearVelocity = velocity;
        }

        private bool IsBlocked(Collider ownBall, Vector3 origin, float radius, Vector3 direction, float distance)
        {
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, _obstructions,
                distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _obstructions[i].collider;
                if (hit != ownBall && hit != _controller && hit != _stationaryCollider && !hit.transform.IsChildOf(transform))
                    return true;
            }
            return count == _obstructions.Length;
        }
    }
}
