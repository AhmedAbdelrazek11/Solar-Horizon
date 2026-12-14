using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls Title, Pause, Settings, and Victory shell screens.
/// </summary>
public class GameShellUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject titlePanel;
    public GameObject pausePanel;
    public GameObject settingsPanel;
    public GameObject victoryPanel;

    [Header("Title Controls")]
    public Button continueButton;
    public Button launchButton;
    public Button titleSettingsButton;
    public Button titleQuitButton;

    [Header("Pause Controls")]
    public Button resumeButton;
    public Button restartButton;
    public Button pauseSettingsButton;
    public Button pauseMainMenuButton;
    public Button pauseQuitButton;

    [Header("Settings Controls")]
    public Slider musicSlider;
    public TextMeshProUGUI musicValueText;
    public Slider sfxSlider;
    public TextMeshProUGUI sfxValueText;
    public Slider sensSlider;
    public TextMeshProUGUI sensValueText;
    public Toggle invertYToggle;
    public Toggle orbitsToggle;
    public Toggle unlimitedBoostToggle;
    public Button qualityCycleButton;
    public TextMeshProUGUI qualityValueText;
    public Button settingsBackButton;

    [Header("Victory Controls")]
    public TextMeshProUGUI victoryStatsText;
    public Button freeRoamButton;
    public Button victoryRestartButton;
    public Button victoryMenuButton;

    public bool IsSettingsOpen => settingsPanel != null && settingsPanel.activeSelf;

    GameState _returnState = GameState.Title;

    void Awake()
    {
        BindButtons();
        BindSettings();
    }

    void BindButtons()
    {
        if (continueButton) continueButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.ContinueExpedition(); });
        if (launchButton) launchButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.StartNewExpedition(); });
        if (titleSettingsButton) titleSettingsButton.onClick.AddListener(() => { Click(); OpenSettings(GameState.Title); });
        if (titleQuitButton) titleQuitButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.QuitGame(); });

        if (resumeButton) resumeButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.ResumeGame(); });
        if (restartButton) restartButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.RestartExpedition(); });
        if (pauseSettingsButton) pauseSettingsButton.onClick.AddListener(() => { Click(); OpenSettings(GameState.Paused); });
        if (pauseMainMenuButton) pauseMainMenuButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.ReturnToTitle(); });
        if (pauseQuitButton) pauseQuitButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.QuitGame(); });

        if (settingsBackButton) settingsBackButton.onClick.AddListener(() => { Click(); CloseSettings(); });

        if (freeRoamButton) freeRoamButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.ContinueFreeRoam(); });
        if (victoryRestartButton) victoryRestartButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.RestartExpedition(); });
        if (victoryMenuButton) victoryMenuButton.onClick.AddListener(() => { Click(); GameFlowManager.Instance?.ReturnToTitle(); });
    }

    void BindSettings()
    {
        if (musicSlider)
            musicSlider.onValueChanged.AddListener(v =>
            {
                GameSettings.MusicVolume = v;
                if (musicValueText) musicValueText.text = Mathf.RoundToInt(v * 100f) + "%";
            });

        if (sfxSlider)
            sfxSlider.onValueChanged.AddListener(v =>
            {
                GameSettings.SfxVolume = v;
                if (sfxValueText) sfxValueText.text = Mathf.RoundToInt(v * 100f) + "%";
            });

        if (sensSlider)
            sensSlider.onValueChanged.AddListener(v =>
            {
                GameSettings.MouseSensitivity = v;
                if (sensValueText) sensValueText.text = v.ToString("0.0") + "x";
            });

        if (invertYToggle)
            invertYToggle.onValueChanged.AddListener(v => { Click(); GameSettings.InvertY = v; });

        if (orbitsToggle)
            orbitsToggle.onValueChanged.AddListener(v =>
            {
                Click();
                GameSettings.ShowOrbits = v;
                var ol = FindFirstObjectByType<OrbitLines>();
                if (ol != null) ol.SetVisible(v);
            });

        if (unlimitedBoostToggle)
            unlimitedBoostToggle.onValueChanged.AddListener(v => { Click(); GameSettings.UnlimitedBoost = v; });

        if (qualityCycleButton)
            qualityCycleButton.onClick.AddListener(() =>
            {
                Click();
                int count = Mathf.Max(1, QualitySettings.names.Length);
                GameSettings.QualityLevel = (GameSettings.QualityLevel + 1) % count;
                RefreshSettingsUI();
            });
    }

    public void ShowScreenForState(GameState state)
    {
        if (settingsPanel) settingsPanel.SetActive(false);
        if (titlePanel) titlePanel.SetActive(state == GameState.Title);
        if (pausePanel) pausePanel.SetActive(state == GameState.Paused);
        if (victoryPanel) victoryPanel.SetActive(state == GameState.Victory);

        if (state == GameState.Title && continueButton != null)
            continueButton.gameObject.SetActive(MissionManager.HasSavedProgress());

        if (state == GameState.Victory && victoryStatsText != null && MissionManager.Instance != null)
        {
            var mm = MissionManager.Instance;
            int mins = Mathf.FloorToInt(mm.TotalFlightTime / 60f);
            int secs = Mathf.FloorToInt(mm.TotalFlightTime % 60f);
            victoryStatsText.text = string.Format(
                "MISSIONS COMPLETED:  {0} / {0}\nPLANETS SCANNED:     {1} / 8\nEXPEDITION TIME:     {2:00}:{3:00}",
                mm.missions.Count, mm.ScannedCount, mins, secs);
        }
    }

    public void OpenSettings(GameState returnTo)
    {
        _returnState = returnTo;
        if (titlePanel) titlePanel.SetActive(false);
        if (pausePanel) pausePanel.SetActive(false);
        if (settingsPanel) settingsPanel.SetActive(true);
        RefreshSettingsUI();
    }

    public void CloseSettings()
    {
        if (settingsPanel) settingsPanel.SetActive(false);
        ShowScreenForState(_returnState);
    }

    void RefreshSettingsUI()
    {
        if (musicSlider) musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        if (musicValueText) musicValueText.text = Mathf.RoundToInt(GameSettings.MusicVolume * 100f) + "%";

        if (sfxSlider) sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        if (sfxValueText) sfxValueText.text = Mathf.RoundToInt(GameSettings.SfxVolume * 100f) + "%";

        if (sensSlider) sensSlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
        if (sensValueText) sensValueText.text = GameSettings.MouseSensitivity.ToString("0.0") + "x";

        if (invertYToggle) invertYToggle.SetIsOnWithoutNotify(GameSettings.InvertY);
        if (orbitsToggle) orbitsToggle.SetIsOnWithoutNotify(GameSettings.ShowOrbits);
        if (unlimitedBoostToggle) unlimitedBoostToggle.SetIsOnWithoutNotify(GameSettings.UnlimitedBoost);

        if (qualityValueText && QualitySettings.names.Length > 0)
        {
            int idx = Mathf.Clamp(GameSettings.QualityLevel, 0, QualitySettings.names.Length - 1);
            qualityValueText.text = QualitySettings.names[idx].ToUpperInvariant();
        }
    }

    static void Click() => SpaceAudioManager.Instance?.PlayUiClick();
}
