using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.EditorTools
{
    /// <summary>
    /// 一鍵建立 Gameplay.unity（玩家、攝影機、GameManager、HUD），
    /// 補齊 Tags / Layers，並把 Gameplay 與三個關卡 scene 加進 Build Settings。
    /// 選單：Game/Setup Gameplay Scene
    /// </summary>
    public static class MainSceneBuilder
    {
        private const string GameplayPath = "Assets/_Project/Scenes/Integration/Gameplay.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Characters/Player.prefab";
        private static readonly string[] LevelPaths =
        {
            "Assets/_Project/Scenes/Levels/Level1_FoodCourt.unity",
            "Assets/_Project/Scenes/Levels/Level2_ToyFloor.unity",
            "Assets/_Project/Scenes/Levels/Level3_Theater.unity",
        };

        [MenuItem("Game/Setup Gameplay Scene")]
        public static void Build()
        {
            EnsureTagsAndLayers();

            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (player == null)
            {
                Debug.LogError("[MainSceneBuilder] 找不到 Player prefab：" + PlayerPrefabPath);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(GameplayPath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 攝影機（燈光放在各關卡 scene，不放 Main）
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            // 玩家
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(player);
            playerGo.name = "Player";
            playerGo.transform.position = new Vector3(0f, 50f, 0f);   // 載入關卡後會被傳送

            // Cinemachine 第三人稱鏡頭（沿用角色組的工具）
            Selection.activeGameObject = playerGo;
            EditorApplication.ExecuteMenuItem("Tools/Characters/Setup Third Person Camera");

            // GameManager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            var motor = playerGo.GetComponent<IPlayerMotor>() as MonoBehaviour;
            var so = new SerializedObject(gm);
            so.FindProperty("_playerMotorBehaviour").objectReferenceValue = motor;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 4.D.3 特效：玩家跳躍音效/灰塵，GameManager 旁的全域特效（找到廁所閃光）
            playerGo.AddComponent<Game.Core.Fx.CharacterJumpFx>();
            gmGo.AddComponent<Game.Core.Fx.EffectsManager>();
            gmGo.AddComponent<Game.UI.SaveLoadToast>();

            GameHudBuilder.Build();

            EditorSceneManager.SaveScene(scene, GameplayPath);
            UpdateBuildSettings();
            Debug.Log("[MainSceneBuilder] 完成：" + GameplayPath + "。Build Settings 已更新。");
        }

        // ---------- project settings ----------

        private static void EnsureTagsAndLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

            var tags = tagManager.FindProperty("tags");
            foreach (var tag in new[] { "Restroom", "Portal", "Clue", "Pushable" })
            {
                bool found = false;
                for (int i = 0; i < tags.arraySize; i++)
                    if (tags.GetArrayElementAtIndex(i).stringValue == tag) { found = true; break; }
                if (!found)
                {
                    tags.InsertArrayElementAtIndex(tags.arraySize);
                    tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
                }
            }

            // 規格：6 Player 7 NPC 8 Obstacle 9 Floor 10 Trigger 11 Interactable 12 LowObstacle
            var layers = tagManager.FindProperty("layers");
            var wanted = new Dictionary<int, string>
            {
                { 6, "Player" }, { 7, "NPC" }, { 8, "Obstacle" }, { 9, "Floor" },
                { 10, "Trigger" }, { 11, "Interactable" }, { 12, "LowObstacle" },
            };
            foreach (var kv in wanted)
            {
                var el = layers.GetArrayElementAtIndex(kv.Key);
                if (string.IsNullOrEmpty(el.stringValue)) el.stringValue = kv.Value;
                else if (el.stringValue != kv.Value)
                    Debug.LogWarning($"[MainSceneBuilder] Layer {kv.Key} 是 \"{el.stringValue}\"，規格要求 \"{kv.Value}\"。");
            }
            tagManager.ApplyModifiedProperties();
        }

        private static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var path in new List<string>(LevelPaths) { GameplayPath })
            {
                if (!File.Exists(path)) { Debug.LogWarning("[MainSceneBuilder] 找不到 scene：" + path); continue; }
                int idx = list.FindIndex(s => s.path == path);
                if (idx >= 0) list[idx] = new EditorBuildSettingsScene(path, true);
                else list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
