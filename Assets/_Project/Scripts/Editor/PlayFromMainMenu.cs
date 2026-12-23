using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// 打開 Main 場景按 Play 時，改從主選單開始（跟打包後的遊戲一樣）。
    /// 打開其他場景（關卡、Sandbox）時照原本的行為，直接執行該場景。
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromMainMenu
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string MenuScenePath = "Assets/_Project/Scenes/Sandbox/MiniProjects_E/E_MainMenu_Demo.unity";

        static PlayFromMainMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                bool fromMain = SceneManager.GetActiveScene().path == MainScenePath;
                EditorSceneManager.playModeStartScene = fromMain
                    ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath)
                    : null;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                // 用完就清掉，避免影響 Test Runner 等其他進入 Play 的工具
                EditorSceneManager.playModeStartScene = null;
            }
        }
    }
}
