
using UnityEngine;

namespace Game.Level
{
    public sealed class LevelSpeedTrackZone : MonoBehaviour
    {
        private LevelSpeedTrackController controller;

        private void Awake()
        {
            controller = GetComponentInParent<LevelSpeedTrackController>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (controller != null)
                controller.EnterZone(this, other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (controller != null)
                controller.ExitZone(this, other);
        }

        private void OnDisable()
        {
            if (controller != null)
                controller.RemoveZone(this);
        }
    }
}
