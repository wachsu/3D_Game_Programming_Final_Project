using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Static item definitions. Register more items here (or call <see cref="Register"/>) and they show up in the inventory UI.</summary>
    public static class ItemDb
    {
        public struct Def
        {
            public string Id, Name, Glyph, Description;
            public Color Color;
            public int MaxStack;
        }

        private static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>();

        static ItemDb()
        {
            Register(new Def
            {
                Id = "treasure", Name = "Treasure", Glyph = "$", MaxStack = 99,
                Color = new Color(1f, 0.8f, 0.25f),
                Description = "A shiny find from the mall. Each one also grants a skill point."
            });
        }

        public static void Register(Def def)
        {
            if (def.MaxStack <= 0) def.MaxStack = 99;
            Defs[def.Id] = def;
        }

        public static Def Get(string id)
        {
            if (!string.IsNullOrEmpty(id) && Defs.TryGetValue(id, out var d)) return d;
            return new Def { Id = id, Name = id ?? "", Glyph = "?", Color = Color.gray, MaxStack = 99, Description = "" };
        }
    }

    /// <summary>
    /// Minecraft-style inventory data: slots 0-8 are the hotbar, slots 9-35 the storage grid.
    /// Collected treasures are added automatically. Saved / restored through <see cref="ISaveable"/>.
    /// </summary>
    public class PlayerInventory : MonoBehaviour, ISaveable
    {
        public static PlayerInventory Instance { get; private set; }

        public const int HotbarSize = 9;
        public const int Rows = 3;
        public const int Size = HotbarSize * (Rows + 1);

        [Serializable] public struct Stack
        {
            public string Id;
            public int Count;
            public bool IsEmpty => string.IsNullOrEmpty(Id) || Count <= 0;
        }

        public event Action Changed;
        public int Selected { get; private set; }

        private readonly Stack[] _slots = new Stack[Size];

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.LevelStarted += OnLevelStarted;
            GameEvents.TreasureCollected += OnTreasure;
        }

        private void OnDisable()
        {
            GameEvents.LevelStarted -= OnLevelStarted;
            GameEvents.TreasureCollected -= OnTreasure;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnLevelStarted(int level)
        {
            if (level <= 1) Clear();   // new game; a continued save restores right after this
        }

        private void OnTreasure(string id, int points, Vector3 pos) => Add("treasure", 1);

        public Stack Get(int slot) => slot >= 0 && slot < Size ? _slots[slot] : default;

        public void Select(int hotbarSlot)
        {
            hotbarSlot = Mathf.Clamp(hotbarSlot, 0, HotbarSize - 1);
            if (hotbarSlot == Selected) return;
            Selected = hotbarSlot;
            Changed?.Invoke();
        }

        public int Count(string id)
        {
            int n = 0;
            foreach (var s in _slots) if (s.Id == id) n += s.Count;
            return n;
        }

        /// <summary>Adds items (stacking first); returns how many did not fit.</summary>
        public int Add(string id, int count)
        {
            if (string.IsNullOrEmpty(id) || count <= 0) return 0;
            int max = ItemDb.Get(id).MaxStack;
            for (int i = 0; i < Size && count > 0; i++)
            {
                if (_slots[i].Id != id || _slots[i].Count >= max) continue;
                int put = Mathf.Min(count, max - _slots[i].Count);
                _slots[i].Count += put; count -= put;
            }
            for (int i = 0; i < Size && count > 0; i++)
            {
                if (!_slots[i].IsEmpty) continue;
                int put = Mathf.Min(count, max);
                _slots[i] = new Stack { Id = id, Count = put }; count -= put;
            }
            Changed?.Invoke();
            return count;
        }

        public bool Remove(string id, int count)
        {
            if (Count(id) < count) return false;
            for (int i = Size - 1; i >= 0 && count > 0; i--)
            {
                if (_slots[i].Id != id) continue;
                int take = Mathf.Min(count, _slots[i].Count);
                _slots[i].Count -= take; count -= take;
                if (_slots[i].Count <= 0) _slots[i] = default;
            }
            Changed?.Invoke();
            return true;
        }

        /// <summary>Move a stack: merges into the same item, otherwise swaps.</summary>
        public void MoveOrSwap(int from, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= Size || to >= Size) return;
            var a = _slots[from]; var b = _slots[to];
            if (!a.IsEmpty && a.Id == b.Id)
            {
                int max = ItemDb.Get(a.Id).MaxStack;
                int put = Mathf.Min(a.Count, max - b.Count);
                _slots[to].Count += put; _slots[from].Count -= put;
                if (_slots[from].Count <= 0) _slots[from] = default;
            }
            else { _slots[from] = b; _slots[to] = a; }
            Changed?.Invoke();
        }

        public void Clear()
        {
            Array.Clear(_slots, 0, Size);
            Selected = 0;
            Changed?.Invoke();
        }

        // ---- save ----
        [Serializable] private class State { public string[] Ids; public int[] Counts; public int Selected; }

        public string SaveId => "PlayerInventory";

        public string CaptureState()
        {
            var s = new State { Ids = new string[Size], Counts = new int[Size], Selected = Selected };
            for (int i = 0; i < Size; i++) { s.Ids[i] = _slots[i].Id ?? ""; s.Counts[i] = _slots[i].Count; }
            return JsonUtility.ToJson(s);
        }

        public void RestoreState(string json)
        {
            var s = JsonUtility.FromJson<State>(json);
            if (s == null || s.Ids == null) return;
            Array.Clear(_slots, 0, Size);
            for (int i = 0; i < Size && i < s.Ids.Length; i++)
                if (!string.IsNullOrEmpty(s.Ids[i])) _slots[i] = new Stack { Id = s.Ids[i], Count = s.Counts[i] };
            Selected = Mathf.Clamp(s.Selected, 0, HotbarSize - 1);
            Changed?.Invoke();
        }
    }
}
