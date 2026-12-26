// Written by Claude (AI assistant).
using System.Collections.Generic;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 會吸引小孩的玩具：分心的小孩 (ChildFsm) 會從最近的幾個裡挑一個跑過去。
    /// 直接掛在玩具上，Radius 是小孩會停在玩具周圍多大的範圍內。
    /// 場景裡沒有走得到的 ToyAttractor 時，小孩會在附近隨機挑一個走得到的位置。
    /// </summary>
    public class ToyAttractor : MonoBehaviour
    {
        [SerializeField] private float _radius = 1.5f;

        private static readonly List<ToyAttractor> _all = new List<ToyAttractor>();
        public static IReadOnlyList<ToyAttractor> All => _all;

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        public Vector3 RandomPoint()
        {
            Vector2 offset = Random.insideUnitCircle * _radius;
            return transform.position + new Vector3(offset.x, 0f, offset.y);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, _radius);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.5f);
        }
    }
}
