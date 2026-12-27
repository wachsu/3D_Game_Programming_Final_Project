using System;
using System.Collections.Generic;
using Game.Characters;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Character progression: skill points are earned (rescue, treasure, level clear) and spent on upgrades.
    /// Player level (1-5) follows the total points earned. Effects are pushed into PlayerMotor / ScoreManager / GameManager.
    /// </summary>
    public class PlayerProgress : MonoBehaviour, ISaveable
    {
        public static PlayerProgress Instance { get; private set; }

        public class SkillDef
        {
            public string Id, Name, Description, Glyph;
            public int MaxLevel;
            public Color Color;
            public string PerLevel;   // shown in the panel, e.g. "+8% run speed"
        }

        public static readonly SkillDef[] Skills =
        {
            new SkillDef { Id = "swift", Name = "Swift Feet", Glyph = ">>", MaxLevel = 3, Color = new Color(0.4f, 0.85f, 1f),
                Description = "Run faster.", PerLevel = "+8% run speed per level" },
            new SkillDef { Id = "spring", Name = "Spring Legs", Glyph = "^", MaxLevel = 3, Color = new Color(0.5f, 0.95f, 0.55f),
                Description = "Jump higher.", PerLevel = "+15% jump height per level" },
            new SkillDef { Id = "timekeeper", Name = "Time Keeper", Glyph = "T", MaxLevel = 3, Color = new Color(1f, 0.6f, 0.4f),
                Description = "Every rescue gives back some time.", PerLevel = "+3 s per rescue per level" },
            new SkillDef { Id = "bounty", Name = "Bounty Hunter", Glyph = "$", MaxLevel = 3, Color = new Color(1f, 0.82f, 0.25f),
                Description = "Rescues are worth more points.", PerLevel = "+15% rescue score per level" },
        };

        // total points earned needed to reach player level 1..5
        public static readonly int[] LevelThresholds = { 0, 2, 5, 9, 14 };

        public event Action Changed;

        public int Earned { get; private set; }
        public int Spent { get; private set; }
        public int Points => Earned - Spent;
        public int MaxPlayerLevel => LevelThresholds.Length;

        public int PlayerLevel
        {
            get
            {
                int lvl = 1;
                for (int i = 0; i < LevelThresholds.Length; i++) if (Earned >= LevelThresholds[i]) lvl = i + 1;
                return lvl;
            }
        }

        /// <summary>0-1 progress towards the next player level (1 at max level).</summary>
        public float LevelProgress
        {
            get
            {
                int lvl = PlayerLevel;
                if (lvl >= LevelThresholds.Length) return 1f;
                int lo = LevelThresholds[lvl - 1], hi = LevelThresholds[lvl];
                return Mathf.Clamp01((Earned - lo) / (float)(hi - lo));
            }
        }

        private readonly Dictionary<string, int> _levels = new Dictionary<string, int>();
        private float _nextApply;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.LevelStarted += OnLevelStarted;
            GameEvents.LevelCleared += OnLevelCleared;
            GameEvents.RescueCompleted += OnRescue;
            GameEvents.TreasureCollected += OnTreasure;
        }

        private void OnDisable()
        {
            GameEvents.LevelStarted -= OnLevelStarted;
            GameEvents.LevelCleared -= OnLevelCleared;
            GameEvents.RescueCompleted -= OnRescue;
            GameEvents.TreasureCollected -= OnTreasure;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Update()
        {
            if (Time.unscaledTime < _nextApply) return;
            _nextApply = Time.unscaledTime + 0.5f;
            ApplyEffects();
        }

        private void OnLevelStarted(int level)
        {
            if (level <= 1) { Earned = 0; Spent = 0; _levels.Clear(); Changed?.Invoke(); }
        }

        private void OnLevelCleared(int level) => Grant(1);
        private void OnTreasure(string id, int points, Vector3 pos) => Grant(1);

        private void OnRescue(IRescueTarget t)
        {
            Grant(1);
            int tk = GetLevel("timekeeper");
            if (tk > 0 && GameManager.Instance != null) GameManager.Instance.AddTime(3f * tk);
        }

        public void Grant(int points)
        {
            if (points <= 0) return;
            int before = PlayerLevel;
            Earned += points;
            Changed?.Invoke();
            if (PlayerLevel > before)
                GameEvents.RaiseUpgradeUnlocked($"LEVEL UP!  Lv {PlayerLevel}", "Press K to spend your skill points");
        }

        public int GetLevel(string id) => _levels.TryGetValue(id, out var l) ? l : 0;

        public bool CanUpgrade(SkillDef s) => Points > 0 && GetLevel(s.Id) < s.MaxLevel;

        public bool TryUpgrade(string id)
        {
            foreach (var s in Skills)
            {
                if (s.Id != id || !CanUpgrade(s)) continue;
                _levels[id] = GetLevel(id) + 1;
                Spent++;
                ApplyEffects();
                Changed?.Invoke();
                GameEvents.RaiseUpgradeUnlocked(s.Name, $"Lv {_levels[id]}/{s.MaxLevel}   {s.PerLevel}");
                return true;
            }
            return false;
        }

        private void ApplyEffects()
        {
            var motor = FindFirstObjectByType<PlayerMotor>();
            if (motor != null)
            {
                motor.RunSpeedBonus = 0.08f * GetLevel("swift");
                motor.JumpHeightBonus = 0.15f * GetLevel("spring");
            }
            if (ScoreManager.Instance != null)
                ScoreManager.Instance.RescueMultiplier = 1f + 0.15f * GetLevel("bounty");
        }

        // ---- save ----
        [Serializable] private class State { public int Earned, Spent; public string[] Ids; public int[] Levels; }

        public string SaveId => "PlayerProgress";

        public string CaptureState()
        {
            var s = new State { Earned = Earned, Spent = Spent, Ids = new string[_levels.Count], Levels = new int[_levels.Count] };
            int i = 0;
            foreach (var kv in _levels) { s.Ids[i] = kv.Key; s.Levels[i] = kv.Value; i++; }
            return JsonUtility.ToJson(s);
        }

        public void RestoreState(string json)
        {
            var s = JsonUtility.FromJson<State>(json);
            if (s == null) return;
            Earned = s.Earned; Spent = s.Spent;
            _levels.Clear();
            if (s.Ids != null) for (int i = 0; i < s.Ids.Length; i++) _levels[s.Ids[i]] = s.Levels[i];
            ApplyEffects();
            Changed?.Invoke();
        }
    }
}
