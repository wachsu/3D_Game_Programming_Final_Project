using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    public enum GameState { Loading, Playing, Paused, LevelCleared, Won, Lost }

    /// <summary>
    /// 導演：additive 載入關卡 scene、把玩家傳到出生點、統計救援人數、計時、判斷勝敗。
    /// Gameplay.unity 永遠存在；關卡 scene 一次只載入一個。
    /// </summary>
    public class GameManager : MonoBehaviour, IGameStatus
    {
        public static GameManager Instance { get; private set; }

        /// <summary>由 EditorPlayBootstrap 設定：直接在關卡 scene 按 Play 時，從該關開始。</summary>
        public static int EditorStartLevel = 0;

        /// <summary>由主選單 Continue 設定：進入 Main 後讀取 save.json 從存檔繼續。</summary>
        public static bool ContinueRequested;

        /// <summary>存檔 / 讀檔完成時觸發（參數：訊息），給 UI 顯示提示。</summary>
        public static event System.Action<string> SaveLoadMessage;

        [Header("References")]
        [Tooltip("掛有 IPlayerMotor 的玩家元件")]
        [SerializeField] private MonoBehaviour _playerMotorBehaviour;

        [Header("Levels (Build Settings 要包含這些 scene)")]
        [SerializeField] private string[] _levelSceneNames =
            { "Level1_FoodCourt", "Level2_ToyFloor", "Level3_Theater" };
        [SerializeField] private float _defaultTimeLimit = 180f;
        [SerializeField] private float _clearDelay = 2.5f;

        public GameState State { get; private set; } = GameState.Loading;
        public int CurrentLevel { get; private set; }          // 1-based
        public int CurrentFloor { get; private set; }
        public int TotalTargets { get; private set; }
        public int RescuedCount { get; private set; }
        public int RemainingTargets => Mathf.Max(0, TotalTargets - RescuedCount);
        public float TimeLeft { get; private set; }
        public bool HasTimeLimit { get; private set; }
        public float TimeLimit { get; private set; }
        public bool IsPlaying => State == GameState.Playing;
        public int LevelCount => _levelSceneNames.Length;

        private IPlayerMotor _player;
        private Scene _levelScene;
        private bool _levelSceneValid;
        private bool _hasPlayerFloor;
        private readonly HashSet<string> _rescuedIds = new HashSet<string>();
        private SaveData _pendingRestore;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            if (GetComponent<ScoreManager>() == null) gameObject.AddComponent<ScoreManager>();
            if (GetComponent<PlayerInventory>() == null) gameObject.AddComponent<PlayerInventory>();
            if (GetComponent<PlayerProgress>() == null) gameObject.AddComponent<PlayerProgress>();
            if (GetComponent<Game.UI.PauseMenu>() == null) gameObject.AddComponent<Game.UI.PauseMenu>();
            _player = _playerMotorBehaviour as IPlayerMotor;
            if (_player == null)
                Debug.LogError("[GameManager] Player Motor Behaviour 沒有指定，或沒有實作 IPlayerMotor。", this);
        }

        private void OnEnable() => GameEvents.RescueCompleted += OnRescueCompleted;
        private void OnDisable() => GameEvents.RescueCompleted -= OnRescueCompleted;
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            int start = EditorStartLevel > 0 ? EditorStartLevel : 1;
            EditorStartLevel = 0;

            SaveData saved = null;
            if (ContinueRequested)
            {
                ContinueRequested = false;
                if (SaveSystem.TryRead(out saved)) start = Mathf.Clamp(saved.Level, 1, _levelSceneNames.Length);
                else SaveLoadMessage?.Invoke("存檔無法讀取，改從第 1 關開始");
            }
            StartCoroutine(LoadLevelRoutine(start, saved));
        }

        private void Update()
        {
            switch (State)
            {
                case GameState.Playing:
                    var hotkeys = Keyboard.current;
                    if (hotkeys != null)
                    {
                        if (hotkeys.f5Key.wasPressedThisFrame) SaveGame();
                        else if (hotkeys.f9Key.wasPressedThisFrame) LoadSavedGame();
                    }
                    if (HasTimeLimit)
                    {
                        TimeLeft -= Time.deltaTime;
                        if (TimeLeft <= 0f)
                        {
                            TimeLeft = 0f;
                            State = GameState.Lost;
                            GameEvents.RaiseGameLost();
                        }
                    }
                    break;
                case GameState.Won:
                case GameState.Lost:
                    var kb = Keyboard.current;
                    if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                        Restart();
                    break;
            }
        }

        /// <summary>Playing → Paused：凍結時間與計時。</summary>
        public bool Pause()
        {
            if (State != GameState.Playing) return false;
            State = GameState.Paused;
            Time.timeScale = 0f;
            GameEvents.RaiseGamePaused(true);
            return true;
        }

        /// <summary>Paused → Playing。</summary>
        public bool Resume()
        {
            if (State != GameState.Paused) return false;
            Time.timeScale = 1f;
            State = GameState.Playing;
            GameEvents.RaiseGamePaused(false);
            return true;
        }

        public void AddTime(float seconds)
        {
            if (State != GameState.Playing || !HasTimeLimit || seconds <= 0f) return;
            TimeLeft = Mathf.Min(TimeLeft + seconds, TimeLimit);
        }

        public void Restart()
        {
            if (State == GameState.Loading) return;
            Time.timeScale = 1f;
            StartCoroutine(LoadLevelRoutine(1));
        }

        // ---------- save & load ----------

        /// <summary>把目前進度寫入 save.json（只在 Playing 狀態可存）。</summary>
        public bool SaveGame(bool silent = false)
        {
            if (State != GameState.Playing && State != GameState.Paused) return false;

            var data = new SaveData
            {
                Level = CurrentLevel,
                TimeLeft = TimeLeft,
                RescuedIds = new List<string>(_rescuedIds)
            };
            var pos = _playerMotorBehaviour != null ? _playerMotorBehaviour.transform : null;
            if (pos != null) { data.PlayerPosition = pos.position; data.PlayerRotation = pos.rotation; }

            var seen = new HashSet<string>();
            foreach (var s in FindSaveables())
            {
                string id = s.SaveId;
                if (string.IsNullOrEmpty(id) || !seen.Add(id))
                {
                    Debug.LogWarning($"[GameManager] SaveId 空白或重複（\"{id}\"），略過。", this);
                    continue;
                }
                data.Entries.Add(new SaveEntry { Id = id, Json = s.CaptureState() });
            }

            bool ok = SaveSystem.Write(data);
            if (!silent) SaveLoadMessage?.Invoke(ok ? "已存檔" : "存檔失敗");
            return ok;
        }

        /// <summary>讀取 save.json 並回到存檔時的狀態（可在遊戲中途呼叫）。</summary>
        public bool LoadSavedGame()
        {
            if (State == GameState.Loading) return false;
            Time.timeScale = 1f;
            if (!SaveSystem.TryRead(out var data))
            {
                SaveLoadMessage?.Invoke("沒有可讀取的存檔");
                return false;
            }
            StartCoroutine(LoadLevelRoutine(Mathf.Clamp(data.Level, 1, _levelSceneNames.Length), data));
            return true;
        }

        private IEnumerable<ISaveable> FindSaveables()
        {
            // 關卡 scene 與 Main scene 內的 ISaveable 都收集（玩家、UI 狀態等放在 Main）
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                        if (mb is ISaveable s) yield return s;
            }
        }

        private void ApplyRestore(SaveData data)
        {
            var byId = new Dictionary<string, string>();
            foreach (var e in data.Entries) byId[e.Id] = e.Json;
            foreach (var s in FindSaveables())
                if (byId.TryGetValue(s.SaveId, out var json))
                {
                    try { s.RestoreState(json); }
                    catch (System.Exception ex) { Debug.LogError($"[GameManager] 還原 \"{s.SaveId}\" 失敗：{ex.Message}", this); }
                }

            _rescuedIds.Clear();
            foreach (var id in data.RescuedIds) _rescuedIds.Add(id);
            RescuedCount = Mathf.Min(_rescuedIds.Count, TotalTargets);

            if (HasTimeLimit) TimeLeft = Mathf.Clamp(data.TimeLeft, 1f, TimeLimit);
            if (_player != null) _player.Teleport(data.PlayerPosition, data.PlayerRotation);
        }

        // ---------- level flow ----------

        private IEnumerator LoadLevelRoutine(int level, SaveData restore = null)
        {
            State = GameState.Loading;
            if (level < 1 || level > _levelSceneNames.Length)
            {
                Debug.LogError($"[GameManager] 關卡編號 {level} 超出範圍。", this);
                yield break;
            }

            string sceneName = _levelSceneNames[level - 1];

            // 重載同一關（Restart / 讀檔）：先卸載舊的，避免同名 scene 同時存在
            if (_levelSceneValid && _levelScene.isLoaded && _levelScene.name == sceneName)
            {
                yield return SceneManager.UnloadSceneAsync(_levelScene);
                _levelSceneValid = false;
            }

            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogError($"[GameManager] 無法載入 \"{sceneName}\"，請確認已加入 Build Settings。", this);
                yield break;
            }
            yield return op;

            var newScene = SceneManager.GetSceneByName(sceneName);
            SceneManager.SetActiveScene(newScene);   // 讓該關的燈光 / 天空盒生效

            if (_levelSceneValid && _levelScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_levelScene);
            _levelScene = newScene;
            _levelSceneValid = true;

            SetupLevel(newScene, level);
            yield return null;   // 讓物件的 Start 先跑完
            CountTargets(newScene);
            GameEvents.RaiseLevelStarted(CurrentLevel);
            if (restore != null) ApplyRestore(restore);
            State = GameState.Playing;
            if (restore == null) SaveGame(true);   // 每關開始自動存檔
            else SaveLoadMessage?.Invoke("已讀取存檔");
        }

        private void SetupLevel(Scene scene, int level)
        {
            ILevelContext ctx = FindInScene<ILevelContext>(scene);
            Transform spawn = null;
            float limit = _defaultTimeLimit;
            int floor = level;

            if (ctx != null)
            {
                level = ctx.LevelIndex > 0 ? ctx.LevelIndex : level;
                floor = ctx.Floor;
                limit = ctx.TimeLimit;
                spawn = ctx.PlayerSpawn;
                if (spawn == null)
                    Debug.LogError($"[GameManager] {scene.name} 的 LevelContext 沒有指定 PlayerSpawn。", this);
            }
            else
            {
                Debug.LogWarning($"[GameManager] {scene.name} 沒有 LevelContext，改找名為 PlayerSpawn 的物件，並使用預設限時。", this);
                foreach (var root in scene.GetRootGameObjects())
                {
                    var t = FindDeep(root.transform, "PlayerSpawn");
                    if (t != null) { spawn = t; break; }
                }
            }

            int prevFloor = CurrentFloor;
            CurrentLevel = level;
            CurrentFloor = floor;
            HasTimeLimit = limit > 0f;
            TimeLimit = limit;
            TimeLeft = limit;
            RescuedCount = 0;
            _rescuedIds.Clear();

            if (spawn != null && _player != null)
                _player.Teleport(spawn.position, spawn.rotation);

            if (_hasPlayerFloor && prevFloor != floor)
                GameEvents.RaiseFloorChanged(prevFloor, floor);
            _hasPlayerFloor = true;
        }

        private void CountTargets(Scene scene)
        {
            TotalTargets = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb is IRescueTarget) TotalTargets++;
            if (TotalTargets == 0)
                Debug.LogWarning($"[GameManager] {scene.name} 找不到任何 IRescueTarget，這關不會自動過關。", this);
        }

        private void OnRescueCompleted(IRescueTarget target)
        {
            if (State != GameState.Playing || target == null) return;
            if (!_rescuedIds.Add(target.Id)) return;   // 同一個 NPC 只算一次
            RescuedCount++;
            bool cleared = TotalTargets > 0 && RescuedCount >= TotalTargets;
            if (!cleared) SaveGame(true);   // 每救一人自動存檔
            if (TotalTargets > 0 && RescuedCount >= TotalTargets)
                StartCoroutine(LevelClearedRoutine());
        }

        private IEnumerator LevelClearedRoutine()
        {
            State = GameState.LevelCleared;
            GameEvents.RaiseLevelCleared(CurrentLevel);
            yield return new WaitForSeconds(_clearDelay);

            if (CurrentLevel >= _levelSceneNames.Length)
            {
                State = GameState.Won;
                GameEvents.RaiseGameWon();
            }
            else
            {
                yield return LoadLevelRoutine(CurrentLevel + 1);
            }
        }

        // ---------- helpers ----------

        private static T FindInScene<T>(Scene scene) where T : class
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb is T found) return found;
            return null;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
