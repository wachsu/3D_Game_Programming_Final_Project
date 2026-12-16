// Written by Claude (AI assistant).
using System.Collections.Generic;
using Game.Characters.Pathfinding;
using Game.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Characters.EditorTools
{
    /// <summary>
    /// 把場景裡已經擺好的人物模型 (City People 等 Humanoid 模型) 變成可以護送的 NPC。
    /// 用法：在 Hierarchy 選一個或多個人物 → Tools/Characters/Convert Selected To Escort NPC/(Adult | Child | Elderly)
    /// 會在原位置建一個新的根物件 (CharacterController + PathFollower + EscortFollower + 頭上文字)，
    /// 把模型移進去當子物件，所以模型的配色、帽子等修改都會保留。可以用 Cmd+Z 復原。
    /// </summary>
    public static class EscortNpcConverterTool
    {
        const string CityPeopleAnims = "Assets/DenysAlmaral/CityPeople/Animations/";
        const string ControllerFolder = "Assets/_Project/Art/Characters/Animations";
        const string ElderController = ControllerFolder + "/ElderLocomotion.controller";
        const string MaleController = ControllerFolder + "/AdultMaleLocomotion.controller";
        const string FemaleController = ControllerFolder + "/AdultFemaleLocomotion.controller";

        // 動畫原本的移動速度 (m/s，估計值)：Blend Tree 用這些門檻切換，腳步比較不會滑
        const float WalkClipSpeed = 1.4f;
        const float JogClipSpeed = 3.0f;

        const string Menu = "Tools/Characters/Convert Selected To Escort NPC/";

        [MenuItem(Menu + "Adult")] static void ToAdult() => ConvertSelection(NpcType.Adult);
        [MenuItem(Menu + "Child")] static void ToChild() => ConvertSelection(NpcType.Child);
        [MenuItem(Menu + "Elderly")] static void ToElderly() => ConvertSelection(NpcType.Elderly);

        [MenuItem(Menu + "Adult", true)]
        [MenuItem(Menu + "Child", true)]
        [MenuItem(Menu + "Elderly", true)]
        static bool HasSceneSelection()
        {
            foreach (var go in Selection.gameObjects)
                if (go.scene.IsValid()) return true;
            return false;
        }

        static void ConvertSelection(NpcType type)
        {
            int npcLayer = LayerMask.NameToLayer("NPC");
            var converted = new List<GameObject>();
            int index = 0;

            foreach (var model in Selection.gameObjects)
            {
                if (!model.scene.IsValid()) continue;
                if (model.GetComponentInParent<EscortFollower>() != null)
                {
                    Debug.LogWarning($"[EscortNpc] {model.name} 已經是護送 NPC，略過。", model);
                    continue;
                }

                bool female = IsFemale(model.name);
                var controller = LoadOrCreateController(type, female);
                if (controller == null) return;

                converted.Add(Convert(model, type, female, controller, index, npcLayer));
                index++;
            }

            if (converted.Count == 0) return;
            Selection.objects = converted.ToArray();
            EditorSceneManager.MarkSceneDirty(converted[0].scene);
            Debug.Log($"[EscortNpc] 轉換了 {converted.Count} 個 {type} NPC。記得存檔 (Cmd+S)。");
        }

        /// <summary>給其他工具用 (例如隨機小孩產生器)：把一個模型包成護送 NPC，回傳新的根物件。</summary>
        public static GameObject BuildEscortNpc(GameObject model, NpcType type, int index = 0)
        {
            bool female = IsFemale(model.name);
            var controller = LoadOrCreateController(type, female);
            if (controller == null) return null;
            return Convert(model, type, female, controller, index, LayerMask.NameToLayer("NPC"));
        }

        static GameObject Convert(GameObject model, NpcType type, bool female,
                                  RuntimeAnimatorController controller, int index, int npcLayer)
        {
            Transform t = model.transform;
            Undo.RegisterFullObjectHierarchyUndo(model, "Convert To Escort NPC");   // 讓 layer、元件的修改也能 Cmd+Z

            // 新的根物件放在模型原本的位置
            var root = new GameObject($"NPC_{type}_{model.name}");
            Undo.RegisterCreatedObjectUndo(root, "Convert To Escort NPC");
            SceneManager_MoveToScene(root, model);
            root.transform.SetParent(t.parent, false);
            root.transform.SetPositionAndRotation(t.position, t.rotation);
            root.transform.SetSiblingIndex(t.GetSiblingIndex());

            // 模型的高度 (腳底到頭頂，含帽子)
            float height = MeasureHeight(model);
            if (height < 0.5f) height = type == NpcType.Child ? 1.2f : 1.7f;

            var cc = root.AddComponent<CharacterController>();
            cc.height = height;
            cc.radius = type == NpcType.Child ? 0.25f : 0.3f;
            cc.center = new Vector3(0f, height / 2f, 0f);
            cc.stepOffset = Mathf.Min(0.3f, height * 0.25f);

            // 模型移進根物件
            Undo.SetTransformParent(t, root.transform, "Convert To Escort NPC");
            Undo.RecordObject(t, "Convert To Escort NPC");
            t.localPosition = new Vector3(0f, -cc.skinWidth, 0f);
            t.localRotation = Quaternion.identity;

            DisableCityPeopleAutoPlay(model);

            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = Undo.AddComponent<Animator>(model);
            Undo.RecordObject(animator, "Convert To Escort NPC");
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            root.AddComponent<PathFollower>();
            var follower = root.AddComponent<EscortFollower>();

            var so = new SerializedObject(follower);
            so.FindProperty("_type").enumValueIndex = (int)type;
            so.FindProperty("_displayName").stringValue = DefaultName(type, female, model.name);
            so.FindProperty("_walkSpeed").floatValue = DefaultSpeed(type);
            // 同時選好幾個人時，每個人跟玩家的距離錯開 0.8 m，才不會擠在同一個位置
            so.FindProperty("_followDistance").floatValue = 1.2f + index * 0.8f;
            so.FindProperty("_resumeDistance").floatValue = 2.0f + index * 0.8f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 頭上的文字
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, height + 0.45f, 0f);
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = "";
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(6f, 1f);

            if (npcLayer >= 0) SetLayerRecursively(root, npcLayer);
            return root;
        }

        // 新物件預設建在 active scene；模型在別的 scene (例如 additive 開著 Main) 時移過去
        static void SceneManager_MoveToScene(GameObject go, GameObject reference)
        {
            if (go.scene != reference.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, reference.scene);
        }

        static bool IsFemale(string name)
        {
            string n = name.ToLowerInvariant();
            return n.Contains("female") || n.Contains("girl") || n.Contains("woman");
        }

        static string DefaultName(NpcType type, bool female, string modelName)
        {
            switch (type)
            {
                case NpcType.Child: return female ? "Little Girl" : "Little Boy";
                case NpcType.Elderly: return female ? "Grandma" : "Grandpa";
                default: return female ? "Young Woman" : "Young Man";
            }
        }

        static float DefaultSpeed(NpcType type)
        {
            switch (type)
            {
                case NpcType.Child: return 3.5f;    // 小孩走比較快
                case NpcType.Elderly: return 1.2f;  // 老人慢
                default: return 3.0f;               // 大人正常速度
            }
        }

        // Animator：Speed 0 = idle，1.4 = walk，3.0 = jog (1D blend tree，PathFollower 會設定 Speed)
        static RuntimeAnimatorController LoadOrCreateController(NpcType type, bool female)
        {
            if (type == NpcType.Elderly)
            {
                var elder = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ElderController);
                if (elder == null)
                    Debug.LogError($"[EscortNpc] 找不到 {ElderController}，先執行 Tools/Characters/Create Elder Prefab。");
                return elder;
            }

            // 小孩沒有專屬動畫，用男生的 (Humanoid 動畫可以套到不同體型)
            bool useFemale = female && type == NpcType.Adult;
            string path = useFemale ? FemaleController : MaleController;
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;

            string g = useFemale ? "f" : "m";
            string idlePath = CityPeopleAnims + (useFemale ? "idle_f_1_150f.fbx" : "idle_m_1_200f.fbx");
            var idle = LoadClip(idlePath);
            var walk = LoadClip(CityPeopleAnims + $"locom_{g}_basicWalk_30f.fbx");
            var jog = LoadClip(CityPeopleAnims + $"locom_{g}_jogging_30f.fbx");
            if (idle == null || walk == null || jog == null)
            {
                Debug.LogError($"[EscortNpc] 找不到 City People 動畫 (idle / basicWalk / jogging)，請確認素材包已匯入。");
                return null;
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, WalkClipSpeed);
            tree.AddChild(jog, JogClipSpeed);
            AssetDatabase.SaveAssets();
            Debug.Log($"[EscortNpc] 已建立 {path}");
            return controller;
        }

        static AnimationClip LoadClip(string fbxPath)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            return null;
        }

        static float MeasureHeight(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 0f;
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b.max.y - go.transform.position.y;
        }

        // City People 的 CityPeople 腳本會隨機播動畫並自己加碰撞器 → 關掉 (用名字找，沒有素材包也能編譯)
        static void DisableCityPeopleAutoPlay(GameObject go)
        {
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Name != "CityPeople") continue;
                var so = new SerializedObject(mb);
                var prop = so.FindProperty("AutoPlayAnimations");
                if (prop == null) continue;
                prop.boolValue = false;
                so.ApplyModifiedProperties();
            }
        }

        static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }
    }
}
