using System;
using UnityEngine;

namespace Game.Core
{
    public struct LevelScoreBreakdown
    {
        public int Level;
        public int Rescued;
        public int RescuePoints;
        public int TreasuresFound;
        public int TreasuresTotal;
        public int TreasurePoints;
        public int TimeBonus;
        public int LevelTotal => RescuePoints + TreasurePoints + TimeBonus;
        public int GrandTotal;
    }

    public static class GameEvents
    {
        public static event Action<IRescueTarget> RescueStarted, RescueCompleted;
        public static event Action<IClueTrigger> ClueFound;
        public static event Action<int, int> FloorChanged;   // from, to
        public static event Action<int> LevelStarted;
        public static event Action<int> LevelCleared;        // levelIndex 1-3
        public static event Action GameWon, GameLost;
        public static event Action<bool> GamePaused;         // true = paused
        public static event Action<string, int, Vector3> TreasureCollected;
        public static event Action<int, int> ScoreChanged;
        public static event Action<LevelScoreBreakdown> LevelScoreTallied;
        public static event Action<string, string> UpgradeUnlocked;   // title, detail (給畫面上的升級提示)

        public static void RaiseRescueStarted(IRescueTarget t) => RescueStarted?.Invoke(t);
        public static void RaiseRescueCompleted(IRescueTarget t) => RescueCompleted?.Invoke(t);
        public static void RaiseClueFound(IClueTrigger c) => ClueFound?.Invoke(c);
        public static void RaiseFloorChanged(int from, int to) => FloorChanged?.Invoke(from, to);
        public static void RaiseLevelStarted(int level) => LevelStarted?.Invoke(level);
        public static void RaiseLevelCleared(int level) => LevelCleared?.Invoke(level);
        public static void RaiseGameWon() => GameWon?.Invoke();
        public static void RaiseGameLost() => GameLost?.Invoke();
        public static void RaiseGamePaused(bool paused) => GamePaused?.Invoke(paused);

        public static void RaiseTreasureCollected(string id, int points, Vector3 pos) => TreasureCollected?.Invoke(id, points, pos);
        public static void RaiseScoreChanged(int total, int delta) => ScoreChanged?.Invoke(total, delta);
        public static void RaiseLevelScoreTallied(LevelScoreBreakdown b) => LevelScoreTallied?.Invoke(b);
        public static void RaiseUpgradeUnlocked(string title, string detail) => UpgradeUnlocked?.Invoke(title, detail);
    }
}
