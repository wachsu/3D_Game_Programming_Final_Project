using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>顯示「已存檔 / 已讀取存檔」提示與 F5 / F9 操作說明；掛在 Main scene 任一物件上。</summary>
    public class SaveLoadToast : MonoBehaviour
    {
        [SerializeField] private float _duration = 1.8f;
        private string _message;
        private float _until;
        private GUIStyle _style;

        private void OnEnable() => GameManager.SaveLoadMessage += Show;
        private void OnDisable() => GameManager.SaveLoadMessage -= Show;

        private void Show(string message)
        {
            _message = message;
            _until = Time.unscaledTime + _duration;
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_message) || Time.unscaledTime > _until) return;
            _style ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            var rect = new Rect(Screen.width / 2f - 200, Screen.height - 110, 400, 40);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(rect, _message, _style);
        }
    }
}
