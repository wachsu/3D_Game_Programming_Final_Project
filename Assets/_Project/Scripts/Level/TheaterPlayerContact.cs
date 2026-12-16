using System;
using UnityEngine;

namespace Game.Level
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class TheaterPlayerContact : MonoBehaviour
    {
        internal event Action<ControllerColliderHit> Contact;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Contact?.Invoke(hit);
        }
    }
}
