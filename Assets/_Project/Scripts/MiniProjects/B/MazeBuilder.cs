using Game.Characters.Pathfinding;
using Game.Core;
using UnityEngine;

namespace Game.MiniProjects.B
{
    // Mini project 4.B.2：用字串陣列描述迷宮，Play 時用迴圈生出牆、AI 和玩家起點
    // 迷宮刻意留了很多「環」，所以 AI 到玩家之間有多條路可以走
    public class MazeBuilder : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private AStarGrid _grid;
        [SerializeField] private GameObject _wallPrefab;     // 1x1x1 Cube，Layer = Obstacle
        [SerializeField] private GameObject _chaserPrefab;   // 有 ChaserAI 的角色 prefab
        [SerializeField] private Transform _player;          // 空白時找 Tag = Player

        [Header("Size")]
        [SerializeField] private float _cellSize = 2f;       // 迷宮一格幾公尺
        [SerializeField] private float _wallHeight = 2f;

        // '#' = 牆，'.' = 路，'E' = AI 起點，'P' = 玩家起點
        // 第 0 行畫在最上面 (z 最大)。20 欄 x 15 行 x 2 m = 40 x 30 m，和 AStarGrid 的大小一樣
        private readonly string[] _layout =
        {
            "####################",
            "#E...#.......#....E#",
            "#.##.#.#####.#.###.#",
            "#.#..........#...#.#",
            "#.#.####.###.###.#.#",
            "#...#..#...#.....#.#",
            "###.#..###.#.###...#",
            "#.......#.P..#.#.###",
            "#.#####.#.##.#.#...#",
            "#.#...#......#.###.#",
            "#.#.#.####.#.......#",
            "#...#......#.####.##",
            "#.###.####.#....#..#",
            "#E....#.......#...E#",
            "####################",
        };

        private Transform _wallRoot;
        private Transform _chaserRoot;

        // 用 Start 而不是 Awake：等所有物件 (AStarGrid、玩家的 CharacterController) 都 Awake 完再生迷宮
        private void Start()
        {
            if (_player == null)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found != null)
                    _player = found.transform;
            }

            _wallRoot = new GameObject("Walls").transform;
            _wallRoot.SetParent(transform, false);
            _chaserRoot = new GameObject("Chasers").transform;
            _chaserRoot.SetParent(transform, false);

            int wallCount = BuildWalls();

            // AStarGrid 在自己的 Awake 已經建過網格，那時牆還不存在
            // 先讓物理系統看到新生出來的 collider，再重建網格
            Physics.SyncTransforms();
            _grid.BuildGrid();

            int chaserCount = PlaceCharacters();
            Debug.Log($"[MazeBuilder] 生出 {wallCount} 面牆、{chaserCount} 隻 AI");
        }

        // 跑過整張字串陣列，'#' 就生一面牆，回傳牆的數量
        private int BuildWalls()
        {
            int count = 0;
            for (int row = 0; row < _layout.Length; row++)
            {
                for (int col = 0; col < _layout[row].Length; col++)
                {
                    if (_layout[row][col] != '#')
                        continue;

                    Vector3 position = CellToWorld(row, col) + Vector3.up * (_wallHeight / 2f);
                    GameObject wall = Instantiate(_wallPrefab, position, Quaternion.identity, _wallRoot);
                    wall.transform.localScale = new Vector3(_cellSize, _wallHeight, _cellSize);
                    wall.name = $"Wall_{row}_{col}";
                    count++;
                }
            }
            return count;
        }

        // 'E' 生 AI，'P' 把玩家傳送過去，回傳 AI 的數量
        private int PlaceCharacters()
        {
            int count = 0;
            for (int row = 0; row < _layout.Length; row++)
            {
                for (int col = 0; col < _layout[row].Length; col++)
                {
                    char c = _layout[row][col];
                    Vector3 position = CellToWorld(row, col);

                    if (c == 'E' && _chaserPrefab != null)
                    {
                        // 面向迷宮中心
                        Vector3 toCenter = transform.position - position;
                        toCenter.y = 0f;
                        Quaternion rotation = Quaternion.LookRotation(toCenter);

                        GameObject chaser = Instantiate(_chaserPrefab, position, rotation, _chaserRoot);
                        chaser.name = $"Chaser_{count + 1}";
                        count++;
                    }
                    else if (c == 'P' && _player != null)
                    {
                        // 有 IPlayerMotor 就用它的 Teleport (會正確處理 CharacterController)
                        if (_player.TryGetComponent(out IPlayerMotor motor))
                            motor.Teleport(position, _player.rotation);
                        else
                            _player.position = position;
                    }
                }
            }
            return count;
        }

        // 第 row 行、第 col 欄的格子中心 (地板高度)
        // row 0 在最上面，所以 z 要從「行數 - 1 - row」算
        public Vector3 CellToWorld(int row, int col)
        {
            int rows = _layout.Length;
            int cols = _layout[0].Length;

            // 迷宮左下角：讓整個迷宮的中心對齊這個物件的位置
            Vector3 bottomLeft = transform.position - new Vector3(cols * _cellSize / 2f, 0f, rows * _cellSize / 2f);

            float x = col * _cellSize + _cellSize / 2f;
            float z = (rows - 1 - row) * _cellSize + _cellSize / 2f;
            return bottomLeft + new Vector3(x, 0f, z);
        }
    }
}
