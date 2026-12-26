using Game.Core;
using UnityEngine;

namespace Game.Level
{
    public sealed class LevelJumpPadZone : MonoBehaviour, Game.Core.Fx.IJumpFxOverride
    {
        [SerializeField] private float jumpHeight = 4f;

        [SerializeField] private AudioClip _bounceSound;

        private EnvironmentPlayerMovement _player;
        private IPlayerMotor _playerMotor;
        private CharacterController _controller;
        private Collider _playerCollider;
        private bool _waitingForTakeoff;

        private void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled || !other.CompareTag("Player") ||
                (_playerCollider != null && other != _playerCollider))
                return;

            if (other.TryGetComponent<IPlayerMotor>(out var motor) && other is CharacterController controller)
            {
                _playerMotor = motor;
                _controller = controller;
                _playerCollider = other;
            }
            else if (other.TryGetComponent<EnvironmentPlayerMovement>(out _player))
            {
                _playerCollider = other;
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!isActiveAndEnabled || other != _playerCollider)
                return;

            if (_playerMotor == null)
            {
                if (_player != null && !_player.IsGrounded)
                    _waitingForTakeoff = false;
                else if (_player != null && !_waitingForTakeoff)
                {
                    _waitingForTakeoff = true;
                    _player.Jump(jumpHeight);
                    PlayBounce(other);
                }
                return;
            }

            if (!_controller.isGrounded)
            {
                _waitingForTakeoff = false;
            }
            else if (!_waitingForTakeoff)
            {
                _waitingForTakeoff = true;
                _playerMotor.Jump(jumpHeight);
                PlayBounce(other);
            }
        }

        private void PlayBounce(Collider player)
        {
            LevelInteractionFx.Play(transform, LevelInteractionFx.Effect.Bounce, _bounceSound,
                LevelInteractionFx.Feet(player), Vector3.up);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == _playerCollider)
                ClearPlayer();
        }

        private void OnDisable() => ClearPlayer();

        private void ClearPlayer()
        {
            _player = null;
            _playerMotor = null;
            _controller = null;
            _playerCollider = null;
            _waitingForTakeoff = false;
        }
    }
}
