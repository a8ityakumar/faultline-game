using UnityEngine;
using UnityEngine.UI;
using Faultline.Core;
using Faultline.Combat;
using Faultline.Abilities;
using Faultline.Save;

namespace Faultline.UI
{
    /// <summary>
    /// Lightweight runtime HUD & state overlay (Title, Playing, Paused, Victory, Defeated)
    /// designed to stay crisp on both mobile aspect ratios and desktop screens.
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
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endPanel;
        [SerializeField] private Text endTitleText;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                HandleStateChanged(GameManager.Instance.State);
            }
            if (bestScoreText != null)
            {
                bestScoreText.text = $"BEST {SaveSystem.Load().highScore}";
            }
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
            if (playerHealth != null && healthBar != null)
                healthBar.value = playerHealth.Normalized;

            if (abilities != null && energyBar != null)
                energyBar.value = abilities.EnergyNormalized;

            if (GameManager.Instance != null)
            {
                if (anchorsText != null)
                    anchorsText.text = $"ANCHORS {GameManager.Instance.StabilizedAnchors}/{GameManager.Instance.RequiredAnchors}";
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

        public void OnPlayPressed() => GameManager.Instance?.StartRun();
        public void OnPausePressed() => GameManager.Instance?.TogglePause();
        public void OnRestartPressed()
        {
            playerHealth?.ResetHealth();
            GameManager.Instance?.StartRun();
        }

        public void Configure(
            HealthComponent hp,
            SupernaturalAbilities ab,
            Slider hpBar,
            Slider enBar,
            Text anchors,
            Text score,
            Text timer,
            Text bestScore,
            GameObject title,
            GameObject hud,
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
            hudPanel = hud;
            pausePanel = pause;
            endPanel = end;
            endTitleText = endTitle;
        }

        private void HandleStateChanged(GameState state)
        {
            if (titlePanel != null) titlePanel.SetActive(state == GameState.Title);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            bool ended = state == GameState.Victory || state == GameState.Defeated;
            if (endPanel != null) endPanel.SetActive(ended);
            if (ended && endTitleText != null)
            {
                endTitleText.text = state == GameState.Victory ? "SECTOR STABILIZED" : "SIGNAL LOST";
            }
        }
    }
}
