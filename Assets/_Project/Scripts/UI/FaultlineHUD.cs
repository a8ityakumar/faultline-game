using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using Faultline.Core;
using Faultline.Combat;
using Faultline.Abilities;
using Faultline.Save;

namespace Faultline.UI
{
    /// <summary>
    /// Full runtime Home Page, Settings menu, HUD, Pause, and Victory/Defeat overlay.
    /// Wires button listeners dynamically in Awake so Android touch always works.
    /// </summary>
    public class FaultlineHUD : MonoBehaviour
    {
        [Header("Player Refs")]
        [SerializeField] private HealthComponent playerHealth;
        [SerializeField] private SupernaturalAbilities abilities;

        [Header("Bars & Labels")]
        [SerializeField] private Slider healthBar;
        [SerializeField] private Slider energyBar;
        [SerializeField] private Text anchorsText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text bestScoreText;

        [Header("State Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject bossBarGroup;
        [SerializeField] private Slider bossHealthBar;
        [SerializeField] private Text bossTitleText;
        [SerializeField] private GameObject touchControlsGroup;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endPanel;
        [SerializeField] private Text endTitleText;

        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseHomeButton;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button endHomeButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValueText;
        [SerializeField] private Button qualityButton;
        [SerializeField] private Text qualityLabelText;
        [SerializeField] private Button touchToggleButton;
        [SerializeField] private Text touchToggleLabelText;
        [SerializeField] private Button resetSaveButton;

        private bool _settingsOpen;
        private float _lastButtonActionTime = -1f;
        private static readonly string[] QualityLabels = { "LOW · 30 FPS", "MEDIUM · 60 FPS", "HIGH · 60 FPS" };

        private void Awake()
        {
            // Runtime-wire every button so clicks/taps work unconditionally on Android & Desktop
            WireButton(playButton, OnPlayPressed);
            WireButton(settingsButton, OnOpenSettings);
            WireButton(settingsBackButton, OnCloseSettings);
            WireButton(pauseButton, OnPausePressed);
            WireButton(resumeButton, OnPausePressed);
            WireButton(pauseRestartButton, OnRestartPressed);
            WireButton(pauseHomeButton, OnReturnHomePressed);
            WireButton(replayButton, OnRestartPressed);
            WireButton(endHomeButton, OnReturnHomePressed);

            WireButton(qualityButton, OnCycleQuality);
            WireButton(touchToggleButton, OnToggleTouchControls);
            WireButton(resetSaveButton, OnResetSave);

            if (volumeSlider != null)
            {
                volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }
        }

        private void Start()
        {
            ApplySavedSettings();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                HandleStateChanged(GameManager.Instance.State);
            }
            RefreshHomeStats();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void Update()
        {
            HandleDirectScreenTapFallback();

            if (playerHealth != null && healthBar != null)
                healthBar.value = playerHealth.Normalized;

            if (abilities != null && energyBar != null)
                energyBar.value = abilities.EnergyNormalized;

            if (GameManager.Instance != null)
            {
                if (anchorsText != null)
                {
                    var gm = GameManager.Instance;
                    if (gm.CurrentLevel == 3)
                    {
                        var boss = FindFirstObjectByType<Faultline.AI.ApexOverlordBossAI>();
                        if (boss != null && boss.IsAwake)
                        {
                            anchorsText.text = "";
                            if (bossBarGroup != null) bossBarGroup.SetActive(true);
                            if (bossHealthBar != null) bossHealthBar.value = boss.HealthNormalized;
                            if (bossTitleText != null)
                                bossTitleText.text = $"APEX OVERLORD  ·  {Mathf.CeilToInt(boss.CurrentHealth)} / {Mathf.CeilToInt(boss.MaxHealth)}";
                        }
                        else if (boss != null)
                        {
                            if (bossBarGroup != null) bossBarGroup.SetActive(false);
                            anchorsText.text = "L3 · CLIMB TO BOSS ARENA";
                        }
                        else
                        {
                            if (bossBarGroup != null) bossBarGroup.SetActive(false);
                            anchorsText.text = "L3 · BOSS DEFEATED!";
                        }
                    }
                    else
                    {
                        if (bossBarGroup != null) bossBarGroup.SetActive(false);
                        if (gm.GateUnlocked)
                        {
                            anchorsText.text = gm.CurrentLevel == 1
                                ? "L1 CLEAR · ENTER CYAN GATE"
                                : "L2 CLEAR · ENTER LEVEL 3 GATE";
                        }
                        else
                        {
                            anchorsText.text = $"L{gm.CurrentLevel} · HOSTILES {gm.RemainingEnemies}";
                        }
                    }
                }
                if (scoreText != null)
                    scoreText.text = $"{GameManager.Instance.Score:D6}";
                if (timerText != null)
                {
                    float t = GameManager.Instance.ElapsedTime;
                    int mins = Mathf.FloorToInt(t / 60f);
                    int secs = Mathf.FloorToInt(t % 60f);
                    timerText.text = $"{mins:00}:{secs:00}";
                }
            }
        }

        public void OnPlayPressed()
        {
            _settingsOpen = false;
            Time.timeScale = 1f;
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (titlePanel != null) titlePanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(false);
            if (hudPanel != null) hudPanel.SetActive(true);
            playerHealth?.ResetHealth();
            GameManager.Instance?.StartRun();
        }

        public void OnOpenSettings()
        {
            _settingsOpen = true;
            if (titlePanel != null) titlePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            ApplySavedSettings();
        }

        public void OnCloseSettings()
        {
            _settingsOpen = false;
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (titlePanel != null) titlePanel.SetActive(true);
            RefreshHomeStats();
        }

        public void OnPausePressed() => GameManager.Instance?.TogglePause();

        public void OnRestartPressed()
        {
            _settingsOpen = false;
            Time.timeScale = 1f;
            ProceduralAudio.Instance?.PlayButtonClick();
            GameManager.AutoStartNextScene = true;
            SceneManager.LoadScene(0);
        }

        public void OnReturnHomePressed()
        {
            _settingsOpen = false;
            Time.timeScale = 1f;
            ProceduralAudio.Instance?.PlayButtonClick();
            GameManager.AutoStartNextScene = false;
            SceneManager.LoadScene(0);
        }

        public void OnVolumeChanged(float value)
        {
            var data = SaveSystem.Load();
            data.sfxVolume = Mathf.Clamp01(value);
            SaveSystem.Save(data);
            AudioListener.volume = data.sfxVolume;
            if (volumeValueText != null)
                volumeValueText.text = $"{Mathf.RoundToInt(data.sfxVolume * 100f)}%";
        }

        public void OnCycleQuality()
        {
            var data = SaveSystem.Load();
            data.qualityLevel = (data.qualityLevel + 1) % QualityLabels.Length;
            SaveSystem.Save(data);
            ApplySavedSettings();
        }

        public void OnToggleTouchControls()
        {
            var data = SaveSystem.Load();
            data.touchControlsEnabled = !data.touchControlsEnabled;
            SaveSystem.Save(data);
            ApplySavedSettings();
        }

        public void OnResetSave()
        {
            var data = SaveSystem.Load();
            data.highScore = 0;
            data.bestTimeSeconds = 0f;
            data.totalRuns = 0;
            data.victories = 0;
            SaveSystem.Save(data);
            RefreshHomeStats();
        }

        private void ApplySavedSettings()
        {
            var data = SaveSystem.Load();
            AudioListener.volume = Mathf.Clamp01(data.sfxVolume);
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(data.sfxVolume);
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(data.sfxVolume * 100f)}%";

            int q = Mathf.Clamp(data.qualityLevel, 0, QualityLabels.Length - 1);
            Application.targetFrameRate = q == 0 ? 30 : 60;
            if (QualitySettings.names.Length > 0)
            {
                QualitySettings.SetQualityLevel(Mathf.Clamp(q, 0, QualitySettings.names.Length - 1), false);
            }
            if (qualityLabelText != null) qualityLabelText.text = QualityLabels[q];

            if (touchControlsGroup != null) touchControlsGroup.SetActive(data.touchControlsEnabled);
            if (touchToggleLabelText != null) touchToggleLabelText.text = data.touchControlsEnabled ? "TOUCH: ON" : "TOUCH: OFF";
        }

        private void RefreshHomeStats()
        {
            var data = SaveSystem.Load();
            if (bestScoreText != null)
            {
                string timeStr = data.bestTimeSeconds > 0f
                    ? $"{Mathf.FloorToInt(data.bestTimeSeconds / 60f):00}:{Mathf.FloorToInt(data.bestTimeSeconds % 60f):00}"
                    : "--:--";
                bestScoreText.text = $"BEST {data.highScore}  ·  TIME {timeStr}  ·  RUNS {data.totalRuns}";
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (titlePanel != null) titlePanel.SetActive(state == GameState.Title && !_settingsOpen);
            if (settingsPanel != null) settingsPanel.SetActive(state == GameState.Title && _settingsOpen);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            bool ended = state == GameState.Victory || state == GameState.Defeated;
            if (endPanel != null) endPanel.SetActive(ended);
            if (ended && endTitleText != null)
            {
                endTitleText.text = state == GameState.Victory ? "SECTOR STABILIZED" : "SIGNAL LOST";
            }
        }

        private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (CanTriggerAction())
                {
                    ProceduralAudio.Instance?.PlayButtonClick();
                    action();
                }
            });
        }

        private bool CanTriggerAction()
        {
            if (Time.unscaledTime - _lastButtonActionTime < 0.25f) return false;
            _lastButtonActionTime = Time.unscaledTime;
            return true;
        }

        /// <summary>
        /// Bulletproof direct tap/click hit-testing across BOTH Unity Input System
        /// (Touchscreen/Mouse) and Legacy Input Manager so menu buttons respond on
        /// every Android device even if EventSystem drops a pointer event.
        /// </summary>
        private void HandleDirectScreenTapFallback()
        {
            bool pressed = false;
            Vector2 screenPos = Vector2.zero;

            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
            {
                pressed = true;
                screenPos = ts.primaryTouch.position.ReadValue();
            }
            else if (UnityEngine.Input.touchCount > 0 && UnityEngine.Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
            {
                pressed = true;
                screenPos = UnityEngine.Input.GetTouch(0).position;
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pressed = true;
                screenPos = Mouse.current.position.ReadValue();
            }
            else if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                pressed = true;
                screenPos = UnityEngine.Input.mousePosition;
            }

            if (!pressed) return;

            if (TryTapButton(playButton, screenPos)) OnPlayPressed();
            else if (TryTapButton(settingsButton, screenPos)) OnOpenSettings();
            else if (TryTapButton(settingsBackButton, screenPos)) OnCloseSettings();
            else if (TryTapButton(qualityButton, screenPos)) OnCycleQuality();
            else if (TryTapButton(touchToggleButton, screenPos)) OnToggleTouchControls();
            else if (TryTapButton(resetSaveButton, screenPos)) OnResetSave();
            else if (TryTapButton(pauseButton, screenPos)) OnPausePressed();
            else if (TryTapButton(resumeButton, screenPos)) OnPausePressed();
            else if (TryTapButton(pauseRestartButton, screenPos)) OnRestartPressed();
            else if (TryTapButton(pauseHomeButton, screenPos)) OnReturnHomePressed();
            else if (TryTapButton(replayButton, screenPos)) OnRestartPressed();
            else if (TryTapButton(endHomeButton, screenPos)) OnReturnHomePressed();
        }

        private bool TryTapButton(Button btn, Vector2 screenPos)
        {
            if (btn == null || !btn.gameObject.activeInHierarchy) return false;
            var rt = btn.transform as RectTransform;
            if (rt == null) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null)) return false;
            return CanTriggerAction();
        }

        public void ConfigureBossBar(GameObject group, Slider slider, Text label)
        {
            bossBarGroup = group;
            bossHealthBar = slider;
            bossTitleText = label;
        }

        public void ConfigureCore(
            HealthComponent hp,
            SupernaturalAbilities ab,
            Slider hpBar,
            Slider enBar,
            Text anchors,
            Text score,
            Text timer,
            Text bestScore,
            GameObject title,
            GameObject settings,
            GameObject hud,
            GameObject touchGroup,
            GameObject pause,
            GameObject end,
            Text endTitle)
        {
            playerHealth = hp;
            abilities = ab;
            healthBar = hpBar;
            energyBar = enBar;
            anchorsText = anchors;
            scoreText = score;
            timerText = timer;
            bestScoreText = bestScore;
            titlePanel = title;
            settingsPanel = settings;
            hudPanel = hud;
            touchControlsGroup = touchGroup;
            pausePanel = pause;
            endPanel = end;
            endTitleText = endTitle;
        }

        public void ConfigureButtons(
            Button play,
            Button settingsBtn,
            Button settingsBack,
            Button pauseBtn,
            Button resumeBtn,
            Button pauseRestart,
            Button pauseHome,
            Button replayBtn,
            Button endHome)
        {
            playButton = play;
            settingsButton = settingsBtn;
            settingsBackButton = settingsBack;
            pauseButton = pauseBtn;
            resumeButton = resumeBtn;
            pauseRestartButton = pauseRestart;
            pauseHomeButton = pauseHome;
            replayButton = replayBtn;
            endHomeButton = endHome;
        }

        public void ConfigureSettings(
            Slider volSlider,
            Text volText,
            Button qualBtn,
            Text qualText,
            Button touchBtn,
            Text touchText,
            Button resetBtn)
        {
            volumeSlider = volSlider;
            volumeValueText = volText;
            qualityButton = qualBtn;
            qualityLabelText = qualText;
            touchToggleButton = touchBtn;
            touchToggleLabelText = touchText;
            resetSaveButton = resetBtn;
        }
    }
}
