// Written by Claude (AI assistant).
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>
    /// 測試用作弊：跳到指定關卡。只在 Unity Editor 和 Development Build 裡存在，正式版不會編譯進去。
    ///   Alt(Option) + 1 / 2 / 3 → 跳到第 1 / 2 / 3 關
    ///   Alt(Option) + ]         → 下一關
    ///   Alt(Option) + [         → 上一關
    /// 做法：設定 GameManager.EditorStartLevel，再重新載入 Gameplay 場景，GameManager.Start() 就會從那一關開始。
    /// 所以等於「從那一關重新開始」：分數、技能都是那一關剛開始的狀態，不用改 GameManager。
    /// 不用放進場景：遊戲一開始會自動建立 (DontDestroyOnLoad)。
    /// </summary>
    public class DebugCheats : MonoBehaviour
    {
        private static DebugCheats _instance;
        private string _message;
        private float _messageUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (_instance != null)
                return;
            var go = new GameObject("[DebugCheats]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DebugCheats>();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.altKey.isPressed)
                return;

            GameManager gm = GameManager.Instance;
            if (gm == null)
                return;   // 沙盒場景沒有 GameManager，沒有關卡可以跳

            int target = 0;
            if (kb.digit1Key.wasPressedThisFrame) target = 1;
            else if (kb.digit2Key.wasPressedThisFrame) target = 2;
            else if (kb.digit3Key.wasPressedThisFrame) target = 3;
            else if (kb.rightBracketKey.wasPressedThisFrame) target = gm.CurrentLevel + 1;
            else if (kb.leftBracketKey.wasPressedThisFrame) target = gm.CurrentLevel - 1;

            if (target == 0)
                return;
            if (target < 1 || target > gm.LevelCount)
            {
                Show($"沒有第 {target} 關");
                return;
            }
            JumpTo(gm, target);
        }

        private void JumpTo(GameManager gm, int level)
        {
            Debug.Log($"[DebugCheats] 跳到第 {level} 關");
            Show($"Cheat: 跳到第 {level} 關");
            GameManager.EditorStartLevel = level;
            // GameManager 所在的就是 Gameplay 場景；單一模式載入會把目前的關卡一起卸載
            SceneManager.LoadScene(gm.gameObject.scene.name, LoadSceneMode.Single);
        }

        private void Show(string message)
        {
            _message = message;
            _messageUntil = Time.unscaledTime + 2f;
        }

        // 畫面左下角顯示提示 2 秒
        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_message) || Time.unscaledTime > _messageUntil)
                return;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            GUI.Box(new Rect(10, Screen.height - 50, 300, 36), _message, style);
        }
    }
}
#endif
