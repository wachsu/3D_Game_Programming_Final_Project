using Game.Core;
using UnityEngine;

namespace Game.Level
{
    public sealed class BallPitPlayerSlowdown : MonoBehaviour, Game.Core.Fx.IJumpFxOverride
    {
        [SerializeField, Range(0.1f, 1f)] private float _speedMultiplier = 0.4f;

        [SerializeField] private AudioClip _enterSound;

        private Collider _playerCollider;
        private IPlayerMotor _playerMotor;

        private void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled || _playerCollider != null || !other.CompareTag("Player") ||
                !other.TryGetComponent<IPlayerMotor>(out var motor))
                return;

            _playerCollider = other;
            _playerMotor = motor;
            PlayerZoneSpeed.Set(motor, this, _speedMultiplier);
            LevelInteractionFx.Play(transform, LevelInteractionFx.Effect.BallPit, _enterSound,
                LevelInteractionFx.Feet(other), Vector3.up);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == _playerCollider)
                RestoreSpeed();
        }

        private void OnDisable() => RestoreSpeed();

        private void RestoreSpeed()
        {
            if (_playerMotor != null)
                PlayerZoneSpeed.Clear(_playerMotor, this);

            _playerCollider = null;
            _playerMotor = null;
        }
    }
}
