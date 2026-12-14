using System.Collections;
using UnityEngine;

public enum GameState
{
    Title,
    Playing,
    Paused,
    PlanetDetails,
    Victory
}

/// <summary>
/// Single owner of the game's high-level state machine, screen transitions, cursor lock,
/// timeScale, and audio/camera state coordination.
/// </summary>
public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    [Header("References")]
    public SpaceShipControl ship;
    public SpaceCameraRig cameraRig;
    public HudController hud;
    public GameShellUI shell;
    public OrbitLines orbitLines;
    public PlanetScanner scanner;
    public CanvasGroup fadeOverlay;

    public GameState State { get; private set; } = GameState.Title;

    bool _isTransitioning;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        GameInput.EnsureCreated();
        GameSettings.ApplyAll();
    }

    void OnEnable()
    {
        HudController.OnDetailsClosedRequested += ClosePlanetDetails;
    }

    void OnDisable()
    {
        HudController.OnDetailsClosedRequested -= ClosePlanetDetails;
    }

    void Start()
    {
        if (ship == null) ship = FindFirstObjectByType<SpaceShipControl>();
        if (cameraRig == null) cameraRig = FindFirstObjectByType<SpaceCameraRig>();
        if (hud == null) hud = FindFirstObjectByType<HudController>();
        if (shell == null) shell = FindFirstObjectByType<GameShellUI>();
        if (orbitLines == null) orbitLines = FindFirstObjectByType<OrbitLines>();
        if (scanner == null && ship != null) scanner = ship.GetComponent<PlanetScanner>();
        if (scanner == null) scanner = FindFirstObjectByType<PlanetScanner>();

        if (orbitLines != null)
            orbitLines.SetVisible(GameSettings.ShowOrbits);

        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.OnCampaignCompleted -= ShowVictory;
            MissionManager.Instance.OnCampaignCompleted += ShowVictory;
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }

        ApplyState(GameState.Title);
    }

    void OnDestroy()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.OnCampaignCompleted -= ShowVictory;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (_isTransitioning) return;

        if (GameInput.Pressed(GameInput.Pause))
        {
            if (shell != null && shell.IsSettingsOpen)
            {
                shell.CloseSettings();
                return;
            }

            switch (State)
            {
                case GameState.Playing:
                    PauseGame();
                    break;
                case GameState.Paused:
                    ResumeGame();
                    break;
                case GameState.PlanetDetails:
                    ClosePlanetDetails();
                    break;
            }
        }
        else if (GameInput.Pressed(GameInput.Info))
        {
            // Single owner of [I]: one press = one toggle, so it can never open and close in the same frame.
            if (State == GameState.PlanetDetails)
            {
                ClosePlanetDetails();
            }
            else if (State == GameState.Playing && scanner != null)
            {
                scanner.RefreshTargets();
                var target = scanner.FocusedPlanet;
                if (target != null && target.data != null)
                    OpenPlanetDetails(target.data);
            }
        }
    }

    public void StartNewExpedition()
    {
        if (_isTransitioning) return;
        StartCoroutine(TransitionRoutine(() =>
        {
            MissionManager.Instance?.ResetProgress();
            ship?.ResetShip();
            ApplyState(GameState.Playing);
        }));
    }

    public void ContinueExpedition()
    {
        if (_isTransitioning) return;
        StartCoroutine(TransitionRoutine(() =>
        {
            ship?.ResetShip();
            ApplyState(GameState.Playing);
        }));
    }

    public void PauseGame()
    {
        if (State != GameState.Playing) return;
        ApplyState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused) return;
        ApplyState(GameState.Playing);
    }

    public void RestartExpedition()
    {
        StartNewExpedition();
    }

    public void ReturnToTitle()
    {
        if (_isTransitioning) return;
        StartCoroutine(TransitionRoutine(() =>
        {
            ship?.ResetShip();
            ApplyState(GameState.Title);
        }));
    }

    public void OpenPlanetDetails(PlanetData data)
    {
        if (State != GameState.Playing || data == null) return;
        hud?.ShowPlanetDetails(data);
        ApplyState(GameState.PlanetDetails);
    }

    public void ClosePlanetDetails()
    {
        if (State != GameState.PlanetDetails) return;
        hud?.HidePlanetDetails();
        ApplyState(GameState.Playing);
    }

    public void ShowVictory()
    {
        if (State == GameState.Victory) return;
        ApplyState(GameState.Victory);
    }

    public void ContinueFreeRoam()
    {
        if (State != GameState.Victory) return;
        ApplyState(GameState.Playing);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetStateImmediateForTest(GameState next)
    {
        ApplyState(next);
    }

    void ApplyState(GameState next)
    {
        State = next;

        bool isPlaying = next == GameState.Playing;
        bool isPaused = next == GameState.Paused || next == GameState.PlanetDetails || next == GameState.Victory;

        Time.timeScale = isPaused ? 0f : 1f;

        if (ship != null) ship.ControlsEnabled = isPlaying;
        if (cameraRig != null) cameraRig.SetTitleMode(next == GameState.Title);
        if (hud != null)
        {
            hud.SetHudVisible(isPlaying);
            if (next != GameState.PlanetDetails) hud.HidePlanetDetails();
        }
        if (shell != null) shell.ShowScreenForState(next);

        SpaceAudioManager.Instance?.SetPaused(isPaused);

        Cursor.visible = !isPlaying;
        Cursor.lockState = isPlaying ? CursorLockMode.Locked : CursorLockMode.None;
    }

    IEnumerator TransitionRoutine(System.Action midAction)
    {
        _isTransitioning = true;
        if (fadeOverlay != null)
        {
            fadeOverlay.blocksRaycasts = true;
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Clamp01(t / 0.22f);
                yield return null;
            }
            fadeOverlay.alpha = 1f;
        }

        midAction?.Invoke();

        if (fadeOverlay != null)
        {
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                fadeOverlay.alpha = 1f - Mathf.Clamp01(t / 0.25f);
                yield return null;
            }
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }
        _isTransitioning = false;
    }
}
