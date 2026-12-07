using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 每個關卡 scene 放一個，告訴 GameManager 這關的基本資訊。
    /// （規格第 5 節以外新增的介面，需在會議確認後寫回 MiniProject.md。）
    /// </summary>
    public interface ILevelContext
    {
        int LevelIndex { get; }       // 1-3
        int Floor { get; }            // -1 / 3 / 7
        float TimeLimit { get; }      // seconds, <= 0 means no limit
        Transform PlayerSpawn { get; }
    }
}
