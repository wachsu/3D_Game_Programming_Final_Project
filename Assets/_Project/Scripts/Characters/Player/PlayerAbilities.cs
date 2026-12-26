// Written by Claude (AI assistant).
using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 玩家技能：每關開始依關卡重設，救到特定 NPC 時解鎖。
    ///   第一關 可以走、跑
    ///   第二關 可以跳；救完一個小孩 → 跑得更快
    ///   第三關 可以跳、跑得更快，有手電筒；救完一個老人 → 一次可以帶兩個人
    /// 放在 Player 身上。PlayerMotor / PlayerFlashlight 來這裡問能不能用；
    /// HUD 讀這裡的 property，並在 Changed 時更新畫面。
    /// 實作 ISaveable：讀檔時 GameManager 會先送 LevelStarted (重設)，再呼叫 RestoreState (還原解鎖)。
    /// </summary>
    public class PlayerAbilities : MonoBehaviour, ISaveable
    {
        [Header("沒有 GameManager 的測試場景用這些預設值 (關卡裡每關開始會重設)")]
        [SerializeField] private bool _canJump = true;
        [SerializeField] private bool _hasFastRun = false;
        [SerializeField] private bool _hasFlashlight = true;

        [Header("跑更快：解鎖後跑速變成幾倍 (走路不變)")]
        [SerializeField, Min(1f)] private float _fastRunMultiplier = 1.25f;

        private int _level;   // 目前第幾關 (1 開始)；0 = 沒有 GameManager (測試場景)

        // 剛解鎖、等著顯示的提示。晚一個 frame 才送出，因為讀檔時 LevelStarted 之後會馬上 RestoreState，
        // 那些技能是本來就有的，不用再提示一次。
        private readonly List<(string title, string detail)> _notices = new List<(string, string)>();

        public bool CanJump => _canJump;
        public bool HasFastRun => _hasFastRun;
        public float RunSpeedMultiplier => _hasFastRun ? _fastRunMultiplier : 1f;
        public bool HasFlashlight => _hasFlashlight;
        public int MaxEscorts => EscortFollower.MaxEscorts;

        /// <summary>任何技能改變時觸發，給 HUD、手電筒更新用。</summary>
        public event Action Changed;

        private void OnEnable()
        {
            GameEvents.LevelStarted += OnLevelStarted;
            GameEvents.RescueCompleted += OnRescueCompleted;
        }

        private void OnDisable()
        {
            GameEvents.LevelStarted -= OnLevelStarted;
            GameEvents.RescueCompleted -= OnRescueCompleted;
        }

        private void Update()
        {
            if (_notices.Count == 0)
                return;
            foreach (var (title, detail) in _notices)
                GameEvents.RaiseUpgradeUnlocked(title, detail);
            _notices.Clear();
        }

        // 每關開始：依關卡給初始技能
        private void OnLevelStarted(int level)
        {
            // 只提示上一關還沒有的技能；_level == 0 代表剛開始玩，還沒有任何技能
            bool isNew = _level == 0;
            bool hadJump = !isNew && _canJump;
            bool hadFastRun = !isNew && _hasFastRun;
            bool hadFlashlight = !isNew && _hasFlashlight;

            _level = level;
            _canJump = level >= 2;
            _hasFastRun = level >= 3;      // 第二關要救完小孩才會跑更快；第三關一開始就有
            _hasFlashlight = level >= 3;
            EscortFollower.MaxEscorts = 1; // 每關開始都先回到一次帶一個

            _notices.Clear();
            if (_canJump && !hadJump)
                NotifyJump();
            if (_hasFastRun && !hadFastRun)
                NotifyFastRun();
            if (_hasFlashlight && !hadFlashlight)
                NotifyFlashlight();
            Changed?.Invoke();
        }

        private void NotifyJump() => _notices.Add(("NEW ABILITY: JUMP", "Press R to jump"));
        private void NotifyFastRun() => _notices.Add(("RUN SPEED UP!", "Hold Shift to run even faster"));
        private void NotifyFlashlight() => _notices.Add(("NEW ABILITY: FLASHLIGHT", "Press Q to turn it on or off"));
        private void NotifyTwoEscorts() => _notices.Add(("ESCORT UPGRADE!", "You can now guide 2 people at once"));

        // 救完人：檢查有沒有解鎖新技能
        private void OnRescueCompleted(IRescueTarget target)
        {
            if (target == null)
                return;

            bool unlocked = false;
            if (_level == 2 && target.Type == NpcType.Child && !_hasFastRun)
            {
                _hasFastRun = true;
                NotifyFastRun();
                unlocked = true;
            }
            else if (_level == 3 && target.Type == NpcType.Elderly && EscortFollower.MaxEscorts < 2)
            {
                EscortFollower.MaxEscorts = 2;
                NotifyTwoEscorts();
                unlocked = true;
            }

            if (!unlocked)
                return;
            Changed?.Invoke();

            // GameManager 每救一人也會自動存檔，但它和這裡誰先收到 RescueCompleted 不一定。
            // 它先存的話，存檔裡會少了剛解鎖的技能，所以這裡再存一次 (過關時 SaveGame 會自己略過)。
            if (GameManager.Instance != null)
                GameManager.Instance.SaveGame(true);
        }

        // ---- ISaveable ----

        [Serializable]
        private class State
        {
            public bool CanJump;
            public bool HasFastRun;
            public bool HasFlashlight;
            public int MaxEscorts;
        }

        public string SaveId => "PlayerAbilities";

        public string CaptureState()
        {
            return JsonUtility.ToJson(new State
            {
                CanJump = _canJump,
                HasFastRun = _hasFastRun,
                HasFlashlight = _hasFlashlight,
                MaxEscorts = EscortFollower.MaxEscorts,
            });
        }

        public void RestoreState(string json)
        {
            State s = JsonUtility.FromJson<State>(json);
            if (s == null)
                return;
            _notices.Clear();
            _canJump = s.CanJump;
            _hasFastRun = s.HasFastRun || _level >= 3;   // 舊存檔沒有這個欄位，第三關一定有
            _hasFlashlight = s.HasFlashlight;
            EscortFollower.MaxEscorts = Mathf.Max(1, s.MaxEscorts);
            Changed?.Invoke();
        }
    }
}
