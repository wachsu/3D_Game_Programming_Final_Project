using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>一個 ISaveable 元件存下的狀態（SaveId + 該元件自己序列化的 JSON）。</summary>
    [Serializable]
    public class SaveEntry
    {
        public string Id;
        public string Json;
    }

    /// <summary>存檔檔案的完整內容，以 JsonUtility 序列化成 save.json。</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string SavedAtUtc;               // ISO 8601，顯示「上次存檔時間」用
        public int Level;                       // 1-3
        public float TimeLeft;                  // 該關剩餘秒數（無限時則為 0）
        public Vector3 PlayerPosition;
        public Quaternion PlayerRotation = Quaternion.identity;
        public List<string> RescuedIds = new List<string>();
        public List<SaveEntry> Entries = new List<SaveEntry>();
    }
}
