// Written by Claude (AI assistant).
using System;
using Game.Core;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 玩家技能：每關開始依關卡重設，救到特定 NPC 時解鎖。
    ///   第一關 只能走
    ///   第二關 可以跳；救完一個小孩 → 可以跑
    ///   第三關 可以跳、跑，有手電筒；救完一個老人 → 一次可以帶兩個人
    /// 放在 Player 身上。PlayerMotor / PlayerFlashlight 來這裡問能不能用；
    /// HUD 讀這裡的 property，並在 Changed 時更新畫面。
    /// 實作 ISaveable：讀檔時 GameManager 會先送 LevelStarted (重設)，再呼叫 RestoreState (還原解鎖)。
    /// </summary>
    public class PlayerAbilities : MonoBehaviour, ISaveable
    {
        [Header("沒有 GameManager 的測試場景用這些預設值 (關卡裡每關開始會重設)")]
        [SerializeField] private bool _canJump = true;
        [SerializeField] private bool _canRun = true;
        [SerializeField] private bool _hasFlashlight = true;

        private int _level;   // 目前第幾關 (1 開始)；0 = 沒有 GameManager (測試場景)

        public bool CanJump => _canJump;
        public bool CanRun => _canRun;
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

        // 每關開始：依關卡給初始技能
        private void OnLevelStarted(int level)
        {
            _level = level;
            _canJump = level >= 2;
            _canRun = level >= 3;          // 第二關要救完小孩才會跑；第三關一開始就會
            _hasFlashlight = level >= 3;
            EscortFollower.MaxEscorts = 1; // 每關開始都先回到一次帶一個
            Changed?.Invoke();
        }

        // 救完人：檢查有沒有解鎖新技能
        private void OnRescueCompleted(IRescueTarget target)
        {
            if (target == null)
                return;

            bool unlocked = false;
            if (_level == 2 && target.Type == NpcType.Child && !_canRun)
            {
                _canRun = true;
                unlocked = true;
            }
            else if (_level == 3 && target.Type == NpcType.Elderly && EscortFollower.MaxEscorts < 2)
            {
                EscortFollower.MaxEscorts = 2;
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
            public bool CanRun;
            public bool HasFlashlight;
            public int MaxEscorts;
        }

        public string SaveId => "PlayerAbilities";

        public string CaptureState()
        {
            return JsonUtility.ToJson(new State
            {
                CanJump = _canJump,
                CanRun = _canRun,
                HasFlashlight = _hasFlashlight,
                MaxEscorts = EscortFollower.MaxEscorts,
            });
        }

        public void RestoreState(string json)
        {
            State s = JsonUtility.FromJson<State>(json);
            if (s == null)
                return;
            _canJump = s.CanJump;
            _canRun = s.CanRun;
            _hasFlashlight = s.HasFlashlight;
            EscortFollower.MaxEscorts = Mathf.Max(1, s.MaxEscorts);
            Changed?.Invoke();
        }
    }
}
