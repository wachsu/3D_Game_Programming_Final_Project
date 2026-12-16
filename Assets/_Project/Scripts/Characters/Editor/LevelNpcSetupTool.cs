// Written by Claude (AI assistant).
using System.Collections.Generic;
using Game.Characters.Pathfinding;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Characters.EditorTools
{
    /// <summary>
    /// 一鍵把護送 NPC 需要的東西放進三關 (不動場景裡原本的物件)：
    ///   1. A* 網格 (AStarGrid)：已經有就只更新設定
    ///   2. 第 1 關：內牆設成 Obstacle layer (Level1ObstacleLayerTool)
    ///   3. NpcSpawner + 這關的 NPC 清單 (SpawnLists/Level*_Npcs.asset)：清單已經存在就不覆蓋
    /// 廁所觸發區用徐畹茜場景裡的 NpcRestroomTrigger (Tag = Restroom)，不另外放。
    /// 選單：Tools/Integration/Setup NPC In All Levels
    /// </summary>
    public static class LevelNpcSetupTool
    {
        const string LevelFolder = "Assets/_Project/Scenes/Levels/";
        const string ListFolder = "Assets/_Project/Prefabs/Characters/SpawnLists";
        const string Chars = "Assets/_Project/Prefabs/Characters/";

        class NpcSpot
        {
            public string Prefab; public Vector3 Position; public float Yaw;
            public NpcSpot(string prefab, Vector3 position, float yaw) { Prefab = prefab; Position = position; Yaw = yaw; }
        }

        class LevelSetup
        {
            public string Scene;
            public float FloorY;
            public bool ObstacleOnly;   // true：只把 Obstacle layer 當障礙 (第 1 關)；false：Default + Obstacle，並忽略 0.3 m 以下的東西
            public NpcSpot[] Npcs;
        }

        static readonly LevelSetup[] Levels =
        {
            new LevelSetup
            {
                Scene = "Level1_FoodCourt", FloorY = -5f, ObstacleOnly = true,
                Npcs = new[]
                {
                    new NpcSpot(Chars + "Adults/Adult_Male_01.prefab", new Vector3(26.3f, -5f, 0.1f), 90f),
                    new NpcSpot(Chars + "Adults/Adult_Female_02.prefab", new Vector3(26.3f, -5f, -0.8f), 90f),
                }
            },
            new LevelSetup
            {
                Scene = "Level2_ToyFloor", FloorY = 10f, ObstacleOnly = false,
                Npcs = new[]
                {
                    new NpcSpot(Chars + "Kids/Kid_Xmas.prefab", new Vector3(-2.47f, 10f, -0.31f), 90f),
                }
            },
            new LevelSetup
            {
                Scene = "Level3_Theater", FloorY = 30f, ObstacleOnly = false,
                Npcs = new[]
                {
                    new NpcSpot(Chars + "Elders/Elder.prefab", new Vector3(28.5f, 30f, 0.25f), 90f),
                    new NpcSpot(Chars + "Elders/Elder_goldhair Variant.prefab", new Vector3(28.5f, 30f, -1.5f), 90f),
                }
            },
        };

        [MenuItem("Tools/Integration/Setup NPC In All Levels")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            var report = new List<string>();

            try
            {
                foreach (LevelSetup level in Levels)
                {
                    string path = LevelFolder + level.Scene + ".unity";
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                    report.Add($"{level.Scene}: grid {SetupGrid(scene, level)}");
                    if (level.Scene == "Level1_FoodCourt")
                    {
                        Level1ObstacleLayerTool.Run();
                        report.Add("  Level 1 walls → Obstacle (see the [Level1ObstacleLayerTool] line)");
                    }
                    report.Add("  " + SetupSpawner(scene, level));

                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (previous != null && previous.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[LevelNpcSetup] 完成：\n" + string.Join("\n", report));
        }

        static string SetupGrid(UnityEngine.SceneManagement.Scene scene, LevelSetup level)
        {
            AStarGrid grid = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (grid == null) grid = root.GetComponentInChildren<AStarGrid>(true);

            bool created = grid == null;
            if (created)
                grid = new GameObject("AStarGrid").AddComponent<AStarGrid>();
            grid.transform.position = new Vector3(0f, level.FloorY, 0f);

            int obstacle = LayerMask.NameToLayer("Obstacle");
            int mask = 1 << obstacle;
            if (!level.ObstacleOnly)
                mask |= 1 << LayerMask.NameToLayer("Default");

            var so = new SerializedObject(grid);
            so.FindProperty("_worldSize").vector2Value = new Vector2(60f, 40f);
            so.FindProperty("_nodeSize").floatValue = 0.5f;
            so.FindProperty("_obstacleMask").intValue = mask;
            so.FindProperty("_agentRadius").floatValue = 0.3f;
            so.FindProperty("_stepHeight").floatValue = level.ObstacleOnly ? 0f : 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return (created ? "added" : "updated") + $" at y={level.FloorY}, mask={(level.ObstacleOnly ? "Obstacle" : "Default+Obstacle, step 0.3")}";
        }

        static string SetupSpawner(UnityEngine.SceneManagement.Scene scene, LevelSetup level)
        {
            NpcSpawner spawner = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (spawner == null) spawner = root.GetComponentInChildren<NpcSpawner>(true);
            if (spawner == null)
                spawner = new GameObject("NpcSpawner").AddComponent<NpcSpawner>();

            if (!AssetDatabase.IsValidFolder(ListFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs/Characters", "SpawnLists");
            string listPath = $"{ListFolder}/{level.Scene}_Npcs.asset";
            var list = AssetDatabase.LoadAssetAtPath<NpcSpawnList>(listPath);
            string note;
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NpcSpawnList>();
                foreach (NpcSpot spot in level.Npcs)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spot.Prefab);
                    if (prefab == null)
                    {
                        Debug.LogWarning($"[LevelNpcSetup] 找不到 {spot.Prefab}，略過");
                        continue;
                    }
                    list.Entries.Add(new NpcSpawnList.Entry { Prefab = prefab, Position = spot.Position, Yaw = spot.Yaw });
                }
                AssetDatabase.CreateAsset(list, listPath);
                note = $"NpcSpawner + new list {listPath} ({list.Entries.Count} NPC)";
            }
            else
            {
                note = $"NpcSpawner uses existing list {listPath} ({list.Entries.Count} NPC, not changed)";
            }

            var so = new SerializedObject(spawner);
            so.FindProperty("_list").objectReferenceValue = list;
            so.ApplyModifiedPropertiesWithoutUndo();
            return note;
        }
    }
}
