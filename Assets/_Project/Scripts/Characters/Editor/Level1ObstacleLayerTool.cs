// Written by Claude (AI assistant) for the integration of Level 1.
// One-off tool: puts the food-court furniture prefabs and the Level 1 interior walls on the
// Obstacle layer, so AStarGrid (which only checks the Obstacle layer) treats them as blocked.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Characters.EditorTools
{
    public static class Level1ObstacleLayerTool
    {
        private const string FurnitureFolder = "Assets/_Project/Prefabs/FoodCourt/Furniture/";

        private static readonly string[] FurniturePrefabs =
        {
            "DiningSet", "Plant", "Restaurant", "Cleaning_trolley",
            "DiningSetRound", "trayreturn", "ice_cream_cart", "hot_dog_stand",
        };

        // Paths under the active FoodCourtEnvironment. A path may match several siblings with the same name.
        private static readonly string[] SceneWalls =
        {
            "Environment/CartPark/WallC",
            "Environment/CartPark/WallWithDoor/WallL",
            "Environment/CartPark/WallWithDoor/WallM/WallB (3)",
            "Environment/CartPark/WallWithDoor/WallR",
            "Environment/SinkandTrayReturn/DividerR",
            "Environment/SinkandTrayReturn/WallL",
            "Environment/SinkandTrayReturn/TrayReturn/WallL (1)",
            "Environment/SinkandTrayReturn/StaffOnly_4/StaffOnly",
            "RestroomArea/DividerL",
            "RestroomArea/Wall",
            "RestroomArea/WallB",
            "RestroomArea/WallWithDoor/WallL",
            "RestroomArea/WallWithDoor/WallM/WallB (3)",
            "RestroomArea/WallWithDoor/WallR",
            "RestroomArea/StaffOnly_3/StaffOnly",
            "Storefronts/StaffOnly/StaffOnly",
            "Storefronts/StaffOnly_2/StaffOnly (1)",
        };

        [MenuItem("Tools/Integration/Set Level 1 Obstacle Layers")]
        public static void Run()
        {
            int obstacle = LayerMask.NameToLayer("Obstacle");
            if (obstacle < 0)
            {
                Debug.LogError("[Level1ObstacleLayerTool] Layer 'Obstacle' not found.");
                return;
            }

            // 1. Prefabs
            int prefabCount = 0;
            foreach (string name in FurniturePrefabs)
            {
                string path = FurnitureFolder + name + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogWarning($"[Level1ObstacleLayerTool] Prefab not found: {path}");
                    continue;
                }
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                SetLayerRecursive(root.transform, obstacle);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                prefabCount++;
            }

            // 2. Walls in the open Level 1 scene
            var scene = EditorSceneManager.GetActiveScene();
            Transform env = null;
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == "FoodCourtEnvironment") env = go.transform;

            int wallCount = 0;
            if (env == null)
            {
                Debug.LogWarning("[Level1ObstacleLayerTool] Open Level1_FoodCourt first to fix the walls. Prefabs were still updated.");
            }
            else
            {
                foreach (string path in SceneWalls)
                {
                    List<Transform> found = FindAll(env, path);
                    if (found.Count == 0) Debug.LogWarning($"[Level1ObstacleLayerTool] Not found: {path}");
                    foreach (Transform t in found)
                    {
                        Undo.RegisterFullObjectHierarchyUndo(t.gameObject, "Set Obstacle Layer");
                        SetLayerRecursive(t, obstacle);
                        wallCount++;
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Level1ObstacleLayerTool] Done: {prefabCount} prefabs, {wallCount} scene walls set to Obstacle. Save the scene (Cmd+S).");
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayerRecursive(child, layer);
        }

        private static List<Transform> FindAll(Transform root, string path)
        {
            var current = new List<Transform> { root };
            foreach (string part in path.Split('/'))
            {
                var next = new List<Transform>();
                foreach (Transform parent in current)
                    foreach (Transform child in parent)
                        if (child.name == part) next.Add(child);
                current = next;
            }
            return current;
        }
    }
}
