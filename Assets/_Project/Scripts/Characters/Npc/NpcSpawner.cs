// Written by Claude (AI assistant).
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 關卡一載入就照 NpcSpawnList 生成 NPC。每關場景放一個。
    /// - 在 Awake 生成：GameManager 載入關卡後只等一個 frame 就開始數這關要救幾個人，太晚生成會數不到。
    /// - 生成在這個物件底下：換關時新舊關卡會同時存在，NPC 一定要屬於這一關的 scene，
    ///   GameManager 才數得到，NPC 也才會抓到這一關的 A* 網格。
    /// - 名字依清單順序固定 (例如 "00_Adult_Male_01")，存檔用的 Id 才不會每次不同。
    /// </summary>
    public class NpcSpawner : MonoBehaviour
    {
        [SerializeField] private NpcSpawnList _list;

        [Header("Follow distance")]
        [SerializeField, Tooltip("第一個護送 NPC 跟玩家保持的距離 (公尺)。會蓋過 prefab 裡的設定，所有 NPC 統一在這裡調")]
        private float _followDistance = 1.2f;
        [SerializeField, Tooltip("之後每個護送 NPC 再往後錯開幾公尺，同時帶好幾個人時才不會擠在一起")]
        private float _followStagger = 0.8f;

        public NpcSpawnList List => _list;

        private void Awake()
        {
            if (_list == null)
            {
                Debug.LogWarning($"[NpcSpawner] {name} 沒有指定 NPC Spawn List", this);
                return;
            }

            int escortIndex = 0;
            for (int i = 0; i < _list.Entries.Count; i++)
            {
                NpcSpawnList.Entry entry = _list.Entries[i];
                if (entry.Prefab == null)
                    continue;

                GameObject npc = Instantiate(entry.Prefab, entry.Position, Quaternion.Euler(0f, entry.Yaw, 0f), transform);
                npc.name = $"{i:00}_{entry.Prefab.name}";

                EscortFollower follower = npc.GetComponent<EscortFollower>();
                if (follower != null)
                {
                    follower.SetFollowDistance(_followDistance + escortIndex * _followStagger);
                    escortIndex++;
                }
            }
        }

        // Scene 視窗裡畫出每個 NPC 的位置和面向 (還沒按 Play 也看得到)
        private void OnDrawGizmos()
        {
            if (_list == null)
                return;
            foreach (NpcSpawnList.Entry entry in _list.Entries)
            {
                if (entry.Prefab == null)
                    continue;
                Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
                Gizmos.DrawWireSphere(entry.Position + Vector3.up * 0.3f, 0.3f);
                Gizmos.DrawLine(entry.Position, entry.Position + Vector3.up * 1.7f);
                Vector3 forward = Quaternion.Euler(0f, entry.Yaw, 0f) * Vector3.forward;
                Gizmos.DrawLine(entry.Position + Vector3.up * 1.2f, entry.Position + Vector3.up * 1.2f + forward * 0.8f);
            }
        }
    }
}
