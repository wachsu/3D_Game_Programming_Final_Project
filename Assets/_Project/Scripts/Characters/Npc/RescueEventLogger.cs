using Game.Core;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 測試用：在 Console 印出 GameEvents 的 RescueStarted / RescueCompleted，
    /// 讓沒有 GameManager 和 HUD 的 sandbox 場景也看得到救援事件有沒有發出。
    /// </summary>
    public class RescueEventLogger : MonoBehaviour
    {
        private void OnEnable()
        {
            GameEvents.RescueStarted += OnStarted;
            GameEvents.RescueCompleted += OnCompleted;
        }

        private void OnDisable()
        {
            GameEvents.RescueStarted -= OnStarted;
            GameEvents.RescueCompleted -= OnCompleted;
        }

        private static void OnStarted(IRescueTarget t) =>
            Debug.Log($"[RescueEvent] Started: {t.DisplayName} ({t.Type}) id={t.Id}");

        private static void OnCompleted(IRescueTarget t) =>
            Debug.Log($"[RescueEvent] Completed: {t.DisplayName} ({t.Type}) id={t.Id}");
    }
}
