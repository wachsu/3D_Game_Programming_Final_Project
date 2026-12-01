using System.IO;
using Game.Core;
using Game.Core.Fx;
using Game.UI.Demo;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>一鍵建立 4.D.3 角色特效示範場景（選單：Game/Build Character Fx Demo Scene）。</summary>
    public static class CharacterFxDemoSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandbox/MiniProjects_D/D_CharacterFx_Demo.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Characters/Player.prefab";

        [MenuItem("Game/Build Character Fx Demo Scene")]
        public static void Build()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (player == null)
            {
                Debug.LogError("[CharacterFxDemo] 找不到 Player prefab：" + PlayerPrefabPath);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light");
            light.AddComponent<Light>().type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(50f, 1f, 50f);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.layer = LayerMask.NameToLayer("Floor");
            Tint(floor, new Color(0.35f, 0.38f, 0.42f));

            // 迴圈產生 24 個高度遞增的跳躍台（0.2 ~ 2.0 m），用來測試輕 / 重落地
            var steps = new GameObject("JumpSteps").transform;
            for (int i = 0; i < 24; i++)
            {
                int row = i / 6, col = i % 6;
                float h = 0.2f + (i % 6) * 0.36f;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Step_" + i;
                cube.transform.SetParent(steps);
                cube.transform.localScale = new Vector3(2f, h, 2f);
                cube.transform.position = new Vector3(-8f + col * 3.2f, h * 0.5f, 4f + row * 3.2f);
                cube.layer = LayerMask.NameToLayer("Obstacle");
                Tint(cube, Color.HSVToRGB((i * 0.04f) % 1f, 0.4f, 0.9f));
            }

            // 廁所門（只是視覺標示，讓閃光出現在門口）
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "RestroomDoor";
            door.transform.localScale = new Vector3(2f, 3f, 0.3f);
            door.transform.position = new Vector3(0f, 1.5f, -18f);
            Object.DestroyImmediate(door.GetComponent<BoxCollider>());
            Tint(door, new Color(0.2f, 0.6f, 0.9f));

            // 玩家 + 第三人稱鏡頭 + 跳躍特效
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(player);
            playerGo.name = "Player";
            playerGo.transform.position = new Vector3(0f, 0.1f, -4f);
            playerGo.AddComponent<CharacterJumpFx>();
            Selection.activeGameObject = playerGo;
            EditorApplication.ExecuteMenuItem("Tools/Characters/Setup Third Person Camera");

            // 假 NPC：E 帶路、再按 E 抵達 -> RescueCompleted -> 閃光
            var npcs = new GameObject("DemoNpcs").transform;
            var defs = new (string id, string name, NpcType type, Vector3 pos)[]
            {
                ("npc_01", "Uncle Wang", NpcType.Adult, new Vector3(-4f, 1f, -10f)),
                ("npc_02", "Mei", NpcType.Child, new Vector3(4f, 1f, -10f)),
                ("npc_03", "Grandpa Lin", NpcType.Elderly, new Vector3(0f, 1f, -14f)),
            };
            foreach (var d in defs)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = d.name;
                go.transform.SetParent(npcs);
                go.transform.position = d.pos;
                go.layer = LayerMask.NameToLayer("NPC");
                Object.DestroyImmediate(go.GetComponent<CapsuleCollider>());
                Tint(go, new Color(1f, 0.75f, 0.4f));
                var npc = go.AddComponent<DemoRescueNpc>();
                var so = new SerializedObject(npc);
                so.FindProperty("_id").stringValue = d.id;
                so.FindProperty("_displayName").stringValue = d.name;
                so.FindProperty("_type").enumValueIndex = (int)d.type;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            new GameObject("GameUiDemoDriver").AddComponent<GameUiDemoDriver>();
            new GameObject("EffectsManager").AddComponent<EffectsManager>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[CharacterFxDemo] 完成：" + ScenePath);
        }

        private static void Tint(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var mat = new Material(r.sharedMaterial) { color = c };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            r.sharedMaterial = mat;
        }
    }
}
