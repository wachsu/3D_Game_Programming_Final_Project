using System;
using System.Collections.Generic;
using Game.Level;
using UnityEngine;

namespace Game.Core
{
    public class ScoreManager : MonoBehaviour, ISaveable
    {
        public static ScoreManager Instance { get; private set; }

        [SerializeField] private int _pointsPerRescue = 100;
        [SerializeField] private int _timeBonusPerSecond = 10;

        /// <summary>救援得分倍率（技能 Bounty Hunter 設定）。</summary>
        public float RescueMultiplier { get; set; } = 1f;

        public int BankedScore { get; private set; }
        public int TotalScore => BankedScore + (_levelTallied ? 0 : LiveLevelScore);
        public int TreasuresFound => _collected.Count;
        public int TreasuresTotal { get; private set; }
        public LevelScoreBreakdown LastBreakdown { get; private set; }

        private readonly HashSet<string> _collected = new HashSet<string>();
        private int _treasurePoints;
        private bool _levelTallied;
        private int _lastReported;
        private bool _silent = true;

        private GameManager Gm => GameManager.Instance;
        private int RescuePts(int rescued) => Mathf.RoundToInt(rescued * _pointsPerRescue * RescueMultiplier);
        private int LiveLevelScore => RescuePts(Gm != null ? Gm.RescuedCount : 0) + _treasurePoints;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.LevelStarted += OnLevelStarted;
            GameEvents.LevelCleared += OnLevelCleared;
        }

        private void OnDisable()
        {
            GameEvents.LevelStarted -= OnLevelStarted;
            GameEvents.LevelCleared -= OnLevelCleared;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Gm != null && Gm.IsPlaying) Report();
        }

        public bool IsCollected(string treasureId) => _collected.Contains(treasureId);

        public bool CollectTreasure(string treasureId, int points, Vector3 position)
        {
            if (Gm == null || !Gm.IsPlaying || _levelTallied) return false;
            if (string.IsNullOrEmpty(treasureId) || !_collected.Add(treasureId)) return false;

            _treasurePoints += Mathf.Max(0, points);
            GameEvents.RaiseTreasureCollected(treasureId, points, position);
            Report();
            return true;
        }

        private void OnLevelStarted(int level)
        {
            if (level <= 1) BankedScore = 0;
            _collected.Clear();
            _treasurePoints = 0;
            _levelTallied = false;
            _silent = true;
            TreasuresTotal = FindObjectsByType<BonusTreasure>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

        private void OnLevelCleared(int level)
        {
            if (_levelTallied || Gm == null) return;

            int rescued = Gm.RescuedCount;
            var b = new LevelScoreBreakdown
            {
                Level = level,
                Rescued = rescued,
                RescuePoints = RescuePts(rescued),
                TreasuresFound = _collected.Count,
                TreasuresTotal = TreasuresTotal,
                TreasurePoints = _treasurePoints,
                TimeBonus = Gm.HasTimeLimit ? Mathf.CeilToInt(Gm.TimeLeft) * _timeBonusPerSecond : 0,
            };

            BankedScore += b.LevelTotal;
            _levelTallied = true;
            b.GrandTotal = BankedScore;
            LastBreakdown = b;

            GameEvents.RaiseLevelScoreTallied(b);
            Report();
        }

        private void Report()
        {
            int total = TotalScore;
            if (total == _lastReported && !_silent) return;
            int delta = _silent ? 0 : total - _lastReported;
            _lastReported = total;
            _silent = false;
            GameEvents.RaiseScoreChanged(total, delta);
        }

        [Serializable]
        private class State
        {
            public int Banked;
            public int TreasurePoints;
            public List<string> Collected = new List<string>();
        }

        public string SaveId => "ScoreManager";

        public string CaptureState() => JsonUtility.ToJson(new State
        {
            Banked = BankedScore,
            TreasurePoints = _treasurePoints,
            Collected = new List<string>(_collected),
        });

        public void RestoreState(string json)
        {
            var s = JsonUtility.FromJson<State>(json);
            if (s == null) return;
            BankedScore = s.Banked;
            _treasurePoints = s.TreasurePoints;
            _collected.Clear();
            if (s.Collected != null)
                foreach (var id in s.Collected) _collected.Add(id);
            _levelTallied = false;
            _silent = true;
        }
    }
}
