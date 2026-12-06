using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 通用 ISaveable：記錄物件的位置、旋轉與啟用狀態。掛在 NPC、可推動障礙等需要存檔的物件上。
    /// SaveId 預設用場景內的階層路徑，同一關內不可重複；也可手動指定。
    /// </summary>
    public class SaveableTransform : MonoBehaviour, ISaveable
    {
        [SerializeField, Tooltip("留空則使用階層路徑")] private string _saveId;

        [Serializable]
        private struct State
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public bool Active;
        }

        public string SaveId => string.IsNullOrEmpty(_saveId) ? HierarchyPath(transform) : _saveId;

        public string CaptureState() => JsonUtility.ToJson(new State
        {
            Position = transform.position,
            Rotation = transform.rotation,
            Active = gameObject.activeSelf
        });

        public void RestoreState(string json)
        {
            var s = JsonUtility.FromJson<State>(json);
            var cc = GetComponent<CharacterController>();
            var rb = GetComponent<Rigidbody>();
            if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(s.Position, s.Rotation);
            if (cc != null) cc.enabled = true;
            if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            Physics.SyncTransforms();
            gameObject.SetActive(s.Active);
        }

        private static string HierarchyPath(Transform t)
        {
            string path = t.name;
            for (var p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return t.gameObject.scene.name + ":" + path;
        }
    }
}
