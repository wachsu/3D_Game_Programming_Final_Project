// Written by Claude (AI assistant).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 一關要生成哪些 NPC、放在哪裡 (每關一份資源檔)。
    /// NPC 不直接放在場景裡，調整 NPC 時只改這個檔案，不會跟場景檔衝突。
    /// 建立：Project 視窗右鍵 → Create → Game → NPC Spawn List
    /// </summary>
    [CreateAssetMenu(fileName = "NpcSpawnList", menuName = "Game/NPC Spawn List")]
    public class NpcSpawnList : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public GameObject Prefab;
            public Vector3 Position;                 // 世界座標 (注意每關的地板高度不同：L1 = -5、L2 = 10、L3 = 30)
            [Range(-180f, 180f)] public float Yaw;   // 面向 (Y 軸旋轉角度)
        }

        public List<Entry> Entries = new List<Entry>();
    }
}
