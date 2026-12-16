// Written by Claude (AI assistant).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Characters.EditorTools
{
    /// <summary>
    /// NpcSpawner 的 Inspector 和 Scene 視窗工具：
    /// - 選取 NpcSpawner 時，Scene 視窗裡每個 NPC 位置都有移動/旋轉把手，拖了會直接存進 NPC Spawn List。
    /// - 「Create Spawn List」：還沒有清單時，幫這一關建一份。
    /// - 「Capture NPCs From Scene」：把場景裡已經擺好的護送 NPC 記進清單，可以選擇順便從場景刪掉。
    /// </summary>
    [CustomEditor(typeof(NpcSpawner))]
    public class NpcSpawnerEditor : Editor
    {
        const string ListFolder = "Assets/_Project/Prefabs/Characters/SpawnLists";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var spawner = (NpcSpawner)target;
            NpcSpawnList list = spawner.List;

            EditorGUILayout.Space();
            if (list == null)
            {
                EditorGUILayout.HelpBox("還沒有 NPC Spawn List。", MessageType.Info);
                if (GUILayout.Button("Create Spawn List"))
                    CreateList(spawner);
                return;
            }

            EditorGUILayout.HelpBox($"{list.Entries.Count} 個 NPC。選取這個物件時，可以在 Scene 視窗直接拖每個 NPC 的位置和面向。", MessageType.None);
            if (GUILayout.Button("Capture NPCs From Scene"))
                Capture(spawner, list);
            if (GUILayout.Button("Select Spawn List"))
                Selection.activeObject = list;
        }

        // Scene 視窗：每個 NPC 一組移動 + 旋轉把手
        private void OnSceneGUI()
        {
            var spawner = (NpcSpawner)target;
            NpcSpawnList list = spawner.List;
            if (list == null)
                return;

            for (int i = 0; i < list.Entries.Count; i++)
            {
                NpcSpawnList.Entry entry = list.Entries[i];
                if (entry.Prefab == null)
                    continue;

                Handles.Label(entry.Position + Vector3.up * 2.1f, $"{i:00} {entry.Prefab.name}");
                Quaternion rot = Quaternion.Euler(0f, entry.Yaw, 0f);

                EditorGUI.BeginChangeCheck();
                Vector3 newPos = Handles.PositionHandle(entry.Position, rot);
                Quaternion newRot = Handles.Disc(rot, entry.Position + Vector3.up * 0.05f, Vector3.up, 0.8f, false, 15f);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(list, "Move NPC Spawn");
                    entry.Position = newPos;
                    entry.Yaw = Mathf.Round(Mathf.DeltaAngle(0f, newRot.eulerAngles.y));
                    EditorUtility.SetDirty(list);
                }
            }
        }

        static void CreateList(NpcSpawner spawner)
        {
            if (!AssetDatabase.IsValidFolder(ListFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs/Characters", "SpawnLists");
            string sceneName = spawner.gameObject.scene.name;
            string path = AssetDatabase.GenerateUniqueAssetPath($"{ListFolder}/{sceneName}_Npcs.asset");
            var list = CreateInstance<NpcSpawnList>();
            AssetDatabase.CreateAsset(list, path);
            AssetDatabase.SaveAssets();

            var so = new SerializedObject(spawner);
            so.FindProperty("_list").objectReferenceValue = list;
            so.ApplyModifiedProperties();
            Debug.Log($"[NpcSpawner] 建立了 {path}", list);
        }

        // 把場景裡的護送 NPC 記進清單 (只收 prefab 的實例，因為清單存的是 prefab)
        static void Capture(NpcSpawner spawner, NpcSpawnList list)
        {
            var captured = new List<GameObject>();
            var skipped = new List<string>();
            var lostOverrides = new List<string>();

            foreach (GameObject root in spawner.gameObject.scene.GetRootGameObjects())
            {
                foreach (EscortFollower follower in root.GetComponentsInChildren<EscortFollower>(true))
                {
                    GameObject go = follower.gameObject;
                    if (go.transform.IsChildOf(spawner.transform))
                        continue;

                    GameObject instanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(go);
                    string path = instanceRoot == go ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) : null;
                    var prefab = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null)
                    {
                        skipped.Add(go.name);
                        continue;
                    }
                    if (PrefabUtility.HasPrefabInstanceAnyOverrides(go, false))
                        lostOverrides.Add(go.name);

                    Undo.RecordObject(list, "Capture NPCs");
                    list.Entries.Add(new NpcSpawnList.Entry
                    {
                        Prefab = prefab,
                        Position = go.transform.position,
                        Yaw = Mathf.Round(Mathf.DeltaAngle(0f, go.transform.eulerAngles.y))
                    });
                    captured.Add(go);
                }
            }
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();

            string msg = $"記進清單：{captured.Count} 個 NPC。";
            if (skipped.Count > 0)
                msg += $"\n\n略過 (不是 prefab 的實例，請先存成 prefab 再放回來)：\n{string.Join("\n", skipped)}";
            if (lostOverrides.Count > 0)
                msg += $"\n\n注意：這些 NPC 在場景裡有改過東西 (例如配色、拿掉眼鏡)，清單只記 prefab，生成出來會是 prefab 原本的樣子：\n{string.Join("\n", lostOverrides)}";
            Debug.Log("[NpcSpawner] " + msg.Replace("\n", " "), list);

            if (captured.Count > 0 &&
                EditorUtility.DisplayDialog("Capture NPCs", msg + "\n\n要把這些 NPC 從場景刪掉嗎？(之後由 NpcSpawner 生成，可以 Cmd+Z 復原)", "刪掉", "保留"))
            {
                foreach (GameObject go in captured)
                    Undo.DestroyObjectImmediate(go);
            }
            else if (captured.Count == 0)
            {
                EditorUtility.DisplayDialog("Capture NPCs", msg, "OK");
            }
        }
    }
}
