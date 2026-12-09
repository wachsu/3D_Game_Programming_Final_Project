using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Level
{
    public sealed class LevelSpeedTrackController : MonoBehaviour
    {
        [SerializeField] private float speedMultiplier = 1.8f;

        [SerializeField] private AudioClip _enterSound;
        [SerializeField, Min(0.1f)] private float _fxInterval = 2f;

        private float _nextFxTime;

        private EnvironmentPlayerMovement playerMovement;
        private IPlayerMotor _playerMotor;
        private Collider _playerCollider;
        private readonly HashSet<LevelSpeedTrackZone> occupiedZones = new HashSet<LevelSpeedTrackZone>();

        public void EnterZone(LevelSpeedTrackZone zone, Collider player)
        {
            if (!isActiveAndEnabled || !player.CompareTag("Player") ||
                (_playerCollider != null && _playerCollider != player))
                return;

            if (!player.TryGetComponent<IPlayerMotor>(out var motor) &&
                !player.TryGetComponent<EnvironmentPlayerMovement>(out playerMovement))
                return;

            _playerCollider = player;
            _playerMotor = motor;
            if (occupiedZones.Add(zone) && occupiedZones.Count == 1)
            {
                if (_playerMotor != null)
                    PlayerZoneSpeed.Set(_playerMotor, this, speedMultiplier);
                else
                    playerMovement.SetSpeedMultiplier(speedMultiplier);

                PlaySpeedFx();
            }
        }

        private void Update()
        {
            if (occupiedZones.Count > 0 && _playerCollider != null &&
                _playerCollider.enabled && _playerCollider.gameObject.activeInHierarchy &&
                Time.time >= _nextFxTime)
                PlaySpeedFx();
        }

        private void PlaySpeedFx()
        {
            LevelInteractionFx.Play(transform, LevelInteractionFx.Effect.Sprint, _enterSound,
                LevelInteractionFx.Feet(_playerCollider), -_playerCollider.transform.forward);
            _nextFxTime = Time.time + Mathf.Max(0.1f, _fxInterval);
        }

        public void ExitZone(LevelSpeedTrackZone zone, Collider player)
        {
            if (player == _playerCollider)
                RemoveZone(zone);
        }

        internal void RemoveZone(LevelSpeedTrackZone zone)
        {
            if (occupiedZones.Remove(zone) && occupiedZones.Count == 0)
                RestoreSpeed();
        }

        private void OnDisable()
        {
            occupiedZones.Clear();
            RestoreSpeed();
        }

        private void RestoreSpeed()
        {
            if (_playerMotor != null)
                PlayerZoneSpeed.Clear(_playerMotor, this);
            else if (playerMovement != null)
                playerMovement.SetSpeedMultiplier(1f);

            _playerMotor = null;
            _playerCollider = null;
            playerMovement = null;
        }
    }
}
