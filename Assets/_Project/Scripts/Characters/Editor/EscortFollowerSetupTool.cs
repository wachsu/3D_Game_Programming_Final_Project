using Game.Characters.Pathfinding;
using Game.Level;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Characters.EditorTools
{
    /// <summary>
    /// 開發輔助工具：建立護送老人 (阿罵) 的 Elder prefab，以及測試用的 EscortFollower_Test 場景。
    /// 教學用的西裝阿北 (NpcSetupTool 的 NPC_Suit) 不受影響。
    /// 選單：Tools/Characters/Create Elder Prefab、Tools/Characters/Build Escort Follower Test Scene
    /// </summary>
    public static class EscortFollowerSetupTool
    {
        // 阿罵模型：City People FREE Samples (Denys Almaral, Unity Asset Store)
        const string CityPeopleRoot = "Assets/DenysAlmaral/CityPeople";
        const string ModelPath      = CityPeopleRoot + "/Prefabs/elder/elder_Female_A.prefab";
        const string IdleClipFbx    = CityPeopleRoot + "/Animations/idle_f_1_150f.fbx";
        const string WalkClipFbx    = CityPeopleRoot + "/Animations/locom_f_slowWalk_40f.fbx";

        const string ControllerPath = "Assets/_Project/Art/Characters/Animations/ElderLocomotion.controller";
        const string PlayerPrefab   = "Assets/_Project/Prefabs/Characters/Player.prefab";
        const string ElderPrefab    = "Assets/_Project/Prefabs/Characters/Elders/Elder.prefab";
        const string SceneFolder    = "Assets/_Project/Scenes/Sandbox/MiniProjects_Characters";
        const string ScenePath      = SceneFolder + "/EscortFollower_Test.unity";

        const float ElderHeight = 1.6f;   // 規格：老人 1.6 m
        const float WalkClipSpeed = 1.2f; // slowWalk 對應的速度 (m/s)，和 EscortFollower 的 _walkSpeed 一致，腳步才不會滑

        // ---------------- Elder prefab ----------------

        [MenuItem("Tools/Characters/Create Elder Prefab")]
        public static void CreateElderPrefabMenu()
        {
            var prefab = CreateElderPrefab();
            if (prefab == null)
                return;
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }

        static GameObject CreateElderPrefab()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError($"[EscortSetup] 找不到阿罵模型：{ModelPath}");
                return null;
            }
            var controller = LoadOrCreateController();
            if (controller == null)
                return null;
            EnsureFolder("Assets/_Project/Prefabs", "Characters");
            EnsureFolder("Assets/_Project/Prefabs/Characters", "Elders");

            var root = new GameObject("Elder");

            var cc = root.AddComponent<CharacterController>();
            cc.height = ElderHeight;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, ElderHeight / 2f, 0f);
            cc.stepOffset = 0.3f;

            root.AddComponent<PathFollower>();
            root.AddComponent<EscortFollower>();

            // 模型：量出原本的高度再縮到 1.6 m，抵銷 Skin Width 讓腳底貼地
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            float modelHeight = MeasureHeight(instance);
            if (modelHeight > 0.1f)
                instance.transform.localScale = Vector3.one * (ElderHeight / modelHeight);
            instance.transform.localPosition = new Vector3(0f, -cc.skinWidth, 0f);

            DisableCityPeopleAutoPlay(instance);

            var animator = instance.GetComponent<Animator>();
            if (animator == null)
                animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;   // idle / slowWalk，用 Speed 切換
            animator.applyRootMotion = false;

            // 頭上的文字 (TextMeshPro 3D，不是 UI)
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, ElderHeight + 0.45f, 0f);
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = "";
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(6f, 1f);

            int npcLayer = LayerMask.NameToLayer("NPC");
            if (npcLayer >= 0)
                SetLayerRecursively(root, npcLayer);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ElderPrefab, out bool success);
            Object.DestroyImmediate(root);
            if (!success)
            {
                Debug.LogError($"[EscortSetup] 無法儲存 prefab：{ElderPrefab}");
                return null;
            }
            Debug.Log($"[EscortSetup] 已建立 {ElderPrefab}");
            return prefab;
        }

        // ---------------- Test scene ----------------

        [MenuItem("Tools/Characters/Build Escort Follower Test Scene")]
        public static void BuildTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            if (player == null)
            {
                Debug.LogError($"[EscortSetup] 找不到 {PlayerPrefab}（先執行 Tools/Characters/Create Player Prefab）。");
                return;
            }
            var elder = AssetDatabase.LoadAssetAtPath<GameObject>(ElderPrefab);
            if (elder == null)
                elder = CreateElderPrefab();
            if (elder == null)
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            int floorLayer = LayerMask.NameToLayer("Floor");
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            int triggerLayer = LayerMask.NameToLayer("Trigger");
            if (obstacleLayer < 0)
            {
                Debug.LogError("[EscortSetup] 找不到 Obstacle layer，請檢查 Tags and Layers。");
                return;
            }

            // 地板 30 x 20 m
            Box("Floor", null, new Vector3(0f, -0.1f, 0f), new Vector3(30f, 0.2f, 20f), floorLayer);

            // 牆：外圍四面 + 中間幾道，讓 A* 有東西可以繞
            var walls = new GameObject("Walls").transform;
            Box("Wall_N", walls, new Vector3(0f, 1.5f, 10f), new Vector3(30f, 3f, 0.4f), obstacleLayer);
            Box("Wall_S", walls, new Vector3(0f, 1.5f, -10f), new Vector3(30f, 3f, 0.4f), obstacleLayer);
            Box("Wall_E", walls, new Vector3(15f, 1.5f, 0f), new Vector3(0.4f, 3f, 20f), obstacleLayer);
            Box("Wall_W", walls, new Vector3(-15f, 1.5f, 0f), new Vector3(0.4f, 3f, 20f), obstacleLayer);
            Box("Wall_A", walls, new Vector3(-5f, 1.5f, -3f), new Vector3(0.4f, 3f, 14f), obstacleLayer);
            Box("Wall_B", walls, new Vector3(4f, 1.5f, 3f), new Vector3(0.4f, 3f, 14f), obstacleLayer);
            Box("Pillar_1", walls, new Vector3(-10f, 1.5f, 4f), new Vector3(1f, 3f, 1f), obstacleLayer);
            Box("Pillar_2", walls, new Vector3(10f, 1.5f, -4f), new Vector3(1f, 3f, 1f), obstacleLayer);

            // A* 網格：涵蓋整個地板，只把 Obstacle layer 當障礙
            var gridGo = new GameObject("AStarGrid");
            var grid = gridGo.AddComponent<AStarGrid>();
            var so = new SerializedObject(grid);
            so.FindProperty("_worldSize").vector2Value = new Vector2(30f, 20f);
            so.FindProperty("_nodeSize").floatValue = 0.5f;
            so.FindProperty("_obstacleMask").intValue = 1 << obstacleLayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 玩家、老人
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(player, scene);
            playerGo.transform.SetPositionAndRotation(new Vector3(-12f, 0f, -7f), Quaternion.identity);
            var elderGo = (GameObject)PrefabUtility.InstantiatePrefab(elder, scene);
            elderGo.transform.SetPositionAndRotation(new Vector3(-12f, 0f, -4f), Quaternion.Euler(0f, 180f, 0f));

            // 廁所觸發區 (Tag = Restroom，掛徐畹茜的 RestroomArrivalTrigger)
            var restroom = new GameObject("Restroom") { tag = "Restroom" };
            if (triggerLayer >= 0)
                restroom.layer = triggerLayer;
            restroom.transform.position = new Vector3(12f, 0f, 7f);
            var box = restroom.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1f, 0f);
            box.size = new Vector3(3f, 2f, 3f);
            restroom.AddComponent<RestroomArrivalTrigger>();

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "RestroomMarker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(restroom.transform, false);
            marker.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            marker.transform.localScale = new Vector3(3f, 0.04f, 3f);

            var signGo = new GameObject("Sign");
            signGo.transform.SetParent(restroom.transform, false);
            signGo.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            var sign = signGo.AddComponent<TextMeshPro>();
            sign.text = "WC";
            sign.fontSize = 6f;
            sign.alignment = TextAlignmentOptions.Center;
            sign.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
            signGo.transform.rotation = Quaternion.Euler(0f, 225f, 0f);   // 大致面向出生點

            // Console 印出 RescueStarted / RescueCompleted
            new GameObject("RescueEventLogger").AddComponent<RescueEventLogger>();

            // 第三人稱鏡頭 (沿用 CameraSetupTool)
            EditorApplication.ExecuteMenuItem("Tools/Characters/Setup Third Person Camera");

            EnsureFolder("Assets/_Project/Scenes", "Sandbox");
            EnsureFolder("Assets/_Project/Scenes/Sandbox", "MiniProjects_Characters");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = elderGo;
            Debug.Log($"[EscortSetup] 已建立並儲存 {ScenePath}");
        }

        // ---------------- helpers ----------------

        // 阿罵專用 Animator Controller：Speed 0 = idle，Speed 1.2 = slowWalk (1D blend tree)
        static AnimatorController LoadOrCreateController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null)
                return existing;

            var idle = LoadClip(IdleClipFbx);
            var walk = LoadClip(WalkClipFbx);
            if (idle == null || walk == null)
            {
                Debug.LogError($"[EscortSetup] 找不到動畫：{IdleClipFbx} 或 {WalkClipFbx}");
                return null;
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);   // PathFollower 會設定這個參數

            controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, WalkClipSpeed);

            AssetDatabase.SaveAssets();
            Debug.Log($"[EscortSetup] 已建立 {ControllerPath}");
            return controller;
        }

        static AnimationClip LoadClip(string fbxPath)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
            return null;
        }

        // 從所有 Renderer 的範圍量出模型高度 (腳底在原點)
        static float MeasureHeight(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return 0f;
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers)
                b.Encapsulate(r.bounds);
            return b.max.y - go.transform.position.y;
        }

        // City People 附的 CityPeople 腳本預設會隨機播動畫 (含跳舞) 並自己加碰撞器 → 關掉，只保留配色功能
        // 用名字找元件，不直接引用它的類別，所以沒匯入這個素材包時這支工具也能編譯
        static void DisableCityPeopleAutoPlay(GameObject go)
        {
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Name != "CityPeople")
                    continue;
                var so = new SerializedObject(mb);
                var prop = so.FindProperty("AutoPlayAnimations");
                if (prop != null)
                {
                    prop.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null)
                go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            if (layer >= 0)
                go.layer = layer;
            go.isStatic = true;
            return go;
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }

        static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursively(child.gameObject, layer);
        }
    }
}
