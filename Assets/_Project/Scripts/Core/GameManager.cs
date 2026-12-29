using System;
using UnityEngine;
using Faultline.Save;

namespace Faultline.Core
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Victory,
        Defeated
    }

    /// <summary>
    /// Central coordinator for sector progression, timer, anchors, scoring, hitstop,
    /// mobile frame-rate policy, and save persistence.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool AutoStartNextScene { get; set; }

        [Header("Sector Configuration")]
        [SerializeField] private int requiredAnchors = 3;
        [SerializeField] private int currentLevel = 1;
        [SerializeField] private int targetFrameRateMobile = 60;

        public GameState State { get; private set; } = GameState.Title;
        public int StabilizedAnchors { get; private set; }
        public int RequiredAnchors => requiredAnchors;
        public int CurrentLevel => currentLevel;
        public int TotalEnemiesInLevel { get; private set; }
        public int RemainingEnemies { get; private set; }
        public bool GateUnlocked => RemainingEnemies <= 0 || StabilizedAnchors >= requiredAnchors;
        public int Score { get; private set; }
        public float ElapsedTime { get; private set; }
        public int EnemiesDefeated { get; private set; }

        public event Action<GameState> OnStateChanged;
        public event Action<int, int> OnAnchorsChanged;
        public event Action<int> OnScoreChanged;
        public event Action OnGateUnlocked;

        private float _hitstopTimer;
        private bool _inHitstop;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = targetFrameRateMobile;
            QualitySettings.vSyncCount = 0;
        }

        private void Start()
        {
            if (AutoStartNextScene)
            {
                AutoStartNextScene = false;
                StartRun();
            }
        }

        private void Update()
        {
            if (_inHitstop)
            {
                _hitstopTimer -= Time.unscaledDeltaTime;
                if (_hitstopTimer <= 0f)
                {
                    _inHitstop = false;
                    Time.timeScale = State == GameState.Paused ? 0f : 1f;
                }
            }

            if (State == GameState.Playing)
            {
                ElapsedTime += Time.deltaTime;
            }
        }

        public void StartRun()
        {
            StabilizedAnchors = 0;
            Score = 0;
            ElapsedTime = 0f;
            EnemiesDefeated = 0;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            OnAnchorsChanged?.Invoke(StabilizedAnchors, requiredAnchors);
            OnScoreChanged?.Invoke(Score);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                Time.timeScale = 0f;
                SetState(GameState.Paused);
            }
            else if (State == GameState.Paused)
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
            }
        }

        public void ReturnToTitle()
        {
            _inHitstop = false;
            Time.timeScale = 1f;
            SetState(GameState.Title);
        }

        public void RegisterAnchorStabilized()
        {
            StabilizedAnchors = Mathf.Min(StabilizedAnchors + 1, requiredAnchors);
            AddScore(500);
            OnAnchorsChanged?.Invoke(StabilizedAnchors, requiredAnchors);

            if (StabilizedAnchors >= requiredAnchors)
            {
                SaveSystem.RecordRun(Score, ElapsedTime, true);
                SetState(GameState.Victory);
            }
        }

        public void RegisterEnemySpawned()
        {
            TotalEnemiesInLevel++;
            RemainingEnemies++;
        }

        public void RegisterEnemyDefeated(int points = 150)
        {
            EnemiesDefeated++;
            if (RemainingEnemies > 0) RemainingEnemies--;
            AddScore(points);

            if (RemainingEnemies == 0 && TotalEnemiesInLevel > 0)
            {
                ProceduralAudio.Instance?.PlayAnchorComplete();
                OnGateUnlocked?.Invoke();
            }
        }

        public void SetLevelIndex(int level) => currentLevel = Mathf.Max(1, level);

        public void CompleteFinalLevel()
        {
            if (State != GameState.Playing) return;
            SaveSystem.RecordRun(Score, ElapsedTime, true);
            SetState(GameState.Victory);
        }

        public void AddScore(int delta)
        {
            Score += delta;
            OnScoreChanged?.Invoke(Score);
        }

        public void TriggerPlayerDefeated()
        {
            if (State != GameState.Playing) return;
            SaveSystem.RecordRun(Score, ElapsedTime, false);
            SetState(GameState.Defeated);
        }

        public void TriggerHitstop(float duration = 0.045f, float timeScale = 0.08f)
        {
            if (State != GameState.Playing) return;
            _inHitstop = true;
            _hitstopTimer = Mathf.Max(_hitstopTimer, duration);
            Time.timeScale = timeScale;
        }

        private void SetState(GameState next)
        {
            if (State == next) return;
            State = next;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (next == GameState.Playing)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
#endif
            OnStateChanged?.Invoke(State);
        }
    }
}
