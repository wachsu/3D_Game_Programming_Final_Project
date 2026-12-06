using Game.Core;
using UnityEngine;

namespace Game.Level
{
    public sealed class LevelContext : MonoBehaviour, ILevelContext
    {
        [SerializeField, Min(1)] private int _levelIndex = 1;
        [SerializeField] private int _floor = -1;
        [SerializeField, Min(1f)] private float _timeLimit = 180f;
        [SerializeField] private Transform _playerSpawn;

        public int LevelIndex => _levelIndex;
        public int Floor => _floor;
        public float TimeLimit => _timeLimit;
        public Transform PlayerSpawn => _playerSpawn;
    }
}
