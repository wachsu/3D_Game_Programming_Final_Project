#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>
    /// 只在 Editor 生效：直接在關卡 scene 按 Play 時，自動把 Gameplay 疊上來，
    /// 並從該關開始。Gameplay 本身按 Play 時不做任何事。
    /// </summary>
    public static class EditorPlayBootstrap
    {
        private const string GameplaySceneName = "Gameplay";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            if (SceneManager.GetSceneByName(GameplaySceneName).isLoaded) return;

            Scene levelScene = SceneManager.GetActiveScene();
            int startLevel = 0;
            foreach (var root in levelScene.GetRootGameObjects())
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb is ILevelContext ctx) { startLevel = ctx.LevelIndex; break; }
            if (startLevel <= 0) return;   // 不是關卡 scene（例如 Sandbox）

            if (!Application.CanStreamedLevelBeLoaded(GameplaySceneName))
            {
                Debug.LogError("[EditorPlayBootstrap] Gameplay 不在 Build Settings 裡，無法自動載入。");
                return;
            }

            GameManager.EditorStartLevel = startLevel;
            var op = SceneManager.LoadSceneAsync(GameplaySceneName, LoadSceneMode.Additive);
            op.completed += _ =>
            {
                // GameManager 會自己再載入該關，所以把手動開啟的這份卸掉
                if (levelScene.isLoaded) SceneManager.UnloadSceneAsync(levelScene);
            };
        }
    }
}
#endif
