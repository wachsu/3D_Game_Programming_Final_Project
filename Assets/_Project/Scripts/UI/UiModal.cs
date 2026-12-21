using System;
using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>Tracks the full-screen panels (inventory, skills): freezes time, frees the cursor, and keeps the pause menu from stealing Esc.</summary>
    public static class UiModal
    {
        private static Action _closeCurrent;
        private static int _closedFrame = -1;

        public static bool IsOpen => _closeCurrent != null;
        /// <summary>True while a panel is open or was closed this very frame (so the same Esc press doesn't also open the pause menu).</summary>
        public static bool BlocksPause => IsOpen || _closedFrame == Time.frameCount;

        public static void Open(Action onClose)
        {
            _closeCurrent?.Invoke();   // switching panels
            _closeCurrent = onClose;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public static void Closed()
        {
            _closeCurrent = null;
            _closedFrame = Time.frameCount;
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Playing)
            {
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}
