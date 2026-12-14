using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drives the in-flight NASA telemetry HUD, 3D-to-2D waypoint marker, contextual scan/orbit prompts,
/// animated toast notifications, and the planetary details dossier.
/// </summary>
public class HudController : MonoBehaviour
{
    public static event Action OnDetailsClosedRequested;

    [Header("HUD Root")]
    public GameObject hudRoot;
    public CanvasGroup hudGroup;

    [Header("Mission Tracker")]
    public TextMeshProUGUI missionTagText;
    public TextMeshProUGUI missionTitleText;
    public TextMeshProUGUI missionObjectiveText;
    public Image missionProgressFill;

    [Header("Waypoint Marker")]
    public RectTransform waypointRoot;
    public Image waypointDiamond;
    public RectTransform waypointArrow;
    public TextMeshProUGUI waypointLabel;
    public TextMeshProUGUI waypointDistText;

    [Header("Contextual Prompts & Gauges")]
    public GameObject promptPanel;
    public TextMeshProUGUI promptText;
    public GameObject scanBarRoot;
    public Image scanBarFill;
    public GameObject orbitGaugeRoot;
    public Image orbitGaugeFill;
    public TextMeshProUGUI orbitGaugeText;
    public GameObject beaconMeterRoot;
    public Image beaconMeterFill;
    public TextMeshProUGUI beaconMeterText;

    [Header("Bottom Telemetry")]
    public TextMeshProUGUI speedText;
    public Image boostBarFill;
    public GameObject autoAlignBadge;

    [Header("Toast Banner")]
    public CanvasGroup toastGroup;
    public TextMeshProUGUI toastTitle;
    public TextMeshProUGUI toastSubtitle;
    public Image toastAccentBar;

    [Header("Planet Details Dossier")]
    public GameObject detailsPanel;
    public Image detailAccentBar;
    public TextMeshProUGUI detailNameText;
    public TextMeshProUGUI detailDescText;
    public Image detailPlanetImage;
    public Button detailCloseButton;

    SpaceShipControl _ship;
    PlanetScanner _scanner;
    Camera _cam;
    Coroutine _toastRoutine;
    bool _hudHiddenByUser;

    void Awake()
    {
        if (detailCloseButton != null)
            detailCloseButton.onClick.AddListener(() =>
            {
                SpaceAudioManager.Instance?.PlayUiClick();
                OnDetailsClosedRequested?.Invoke();
            });
    }

    void OnEnable()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.OnNotification += ShowToast;
    }

    void OnDisable()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.OnNotification -= ShowToast;
    }

    void Start()
    {
        _ship = FindFirstObjectByType<SpaceShipControl>();
        _scanner = FindFirstObjectByType<PlanetScanner>();
        _cam = Camera.main;

        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.OnNotification -= ShowToast;
            MissionManager.Instance.OnNotification += ShowToast;
        }

        if (toastGroup != null) toastGroup.alpha = 0f;
        if (detailsPanel != null) detailsPanel.SetActive(false);
    }

    public void SetHudVisible(bool visible)
    {
        if (hudRoot != null) hudRoot.SetActive(visible && !_hudHiddenByUser);
    }

    public void ShowPlanetDetails(PlanetData data)
    {
        if (detailsPanel == null || data == null) return;
        if (detailNameText != null) detailNameText.text = data.planetName.ToUpperInvariant();
        if (detailDescText != null) detailDescText.text = data.description;
        if (detailPlanetImage != null) detailPlanetImage.sprite = data.planetIcon;
        if (detailAccentBar != null) detailAccentBar.color = data.titleColor;
        detailsPanel.SetActive(true);
    }

    public void HidePlanetDetails()
    {
        if (detailsPanel != null) detailsPanel.SetActive(false);
    }

    public void ShowToast(string title, string subtitle, Color accent)
    {
        if (toastGroup == null) return;
        if (_toastRoutine != null) StopCoroutine(_toastRoutine);
        _toastRoutine = StartCoroutine(ToastRoutine(title, subtitle, accent));
    }

    IEnumerator ToastRoutine(string title, string subtitle, Color accent)
    {
        if (toastTitle != null) toastTitle.text = title;
        if (toastSubtitle != null) toastSubtitle.text = subtitle;
        if (toastAccentBar != null) toastAccentBar.color = accent;

        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            toastGroup.alpha = Mathf.Clamp01(t / 0.25f);
            yield return null;
        }
        toastGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(3.6f);

        t = 0f;
        while (t < 0.45f)
        {
            t += Time.unscaledDeltaTime;
            toastGroup.alpha = 1f - Mathf.Clamp01(t / 0.45f);
            yield return null;
        }
        toastGroup.alpha = 0f;
    }

    void Update()
    {
        if (GameInput.Pressed(GameInput.ToggleHud) && hudRoot != null && _ship != null && _ship.ControlsEnabled)
        {
            _hudHiddenByUser = !_hudHiddenByUser;
            hudRoot.SetActive(!_hudHiddenByUser);
        }

        if (hudRoot == null || !hudRoot.activeInHierarchy) return;

        UpdateMissionTracker();
        UpdateWaypoint();
        UpdateContextAndGauges();
        UpdateTelemetry();
    }

    void UpdateMissionTracker()
    {
        var mm = MissionManager.Instance;
        if (mm == null) return;

        var m = mm.ActiveMission;
        if (m == null)
        {
            if (missionTagText != null) missionTagText.text = "EXPEDITION COMPLETE";
            if (missionTitleText != null) missionTitleText.text = "FREE ROAM";
            if (missionObjectiveText != null) missionObjectiveText.text = mm.CurrentObjectiveText;
            if (missionProgressFill != null) SetBarFill(missionProgressFill, 1f);
            return;
        }

        if (missionTagText != null)
            missionTagText.text = string.Format("MISSION {0:00} / {1:00}", mm.CurrentMissionIndex + 1, mm.missions.Count);
        if (missionTitleText != null)
            missionTitleText.text = m.title.ToUpperInvariant();
        if (missionObjectiveText != null)
            missionObjectiveText.text = mm.CurrentObjectiveText;
        if (missionProgressFill != null)
            SetBarFill(missionProgressFill, mm.CurrentProgress01);
    }

    void UpdateWaypoint()
    {
        if (waypointRoot == null) return;
        var mm = MissionManager.Instance;
        if (mm == null || mm.CurrentWaypointTarget == null || _cam == null || _ship == null)
        {
            waypointRoot.gameObject.SetActive(false);
            return;
        }

        waypointRoot.gameObject.SetActive(true);
        Vector3 worldPos = mm.CurrentWaypointTarget.position;
        float dist = Vector3.Distance(_ship.transform.position, worldPos);
        if (waypointLabel != null) waypointLabel.text = mm.CurrentWaypointLabel.ToUpperInvariant();
        if (waypointDistText != null) waypointDistText.text = dist >= 1000f ? string.Format("{0:0.00} KM", dist / 1000f) : string.Format("{0:0} M", dist);

        Vector3 screenPos = _cam.WorldToScreenPoint(worldPos);
        bool behind = screenPos.z < 0f;
        if (behind)
        {
            screenPos.x = Screen.width - screenPos.x;
            screenPos.y = Screen.height - screenPos.y;
        }

        float margin = 64f;
        bool onScreen = !behind &&
                        screenPos.x >= margin && screenPos.x <= Screen.width - margin &&
                        screenPos.y >= margin && screenPos.y <= Screen.height - margin;

        if (onScreen)
        {
            waypointRoot.position = new Vector3(screenPos.x, screenPos.y, 0f);
            if (waypointDiamond != null) waypointDiamond.enabled = true;
            if (waypointArrow != null) waypointArrow.gameObject.SetActive(false);
        }
        else
        {
            Vector3 center = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
            Vector3 dir = (new Vector3(screenPos.x, screenPos.y, 0f) - center).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.up;

            float maxX = Screen.width * 0.5f - margin;
            float maxY = Screen.height * 0.5f - margin;
            float tx = Mathf.Abs(dir.x) > 0.001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 0.001f ? maxY / Mathf.Abs(dir.y) : float.MaxValue;
            float scale = Mathf.Min(tx, ty);

            waypointRoot.position = center + dir * scale;
            if (waypointDiamond != null) waypointDiamond.enabled = false;
            if (waypointArrow != null)
            {
                waypointArrow.gameObject.SetActive(true);
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                waypointArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    void UpdateContextAndGauges()
    {
        if (_scanner != null && promptPanel != null && promptText != null)
        {
            if (_scanner.FocusedProbe != null && !_scanner.FocusedProbe.IsRecovered &&
                MissionManager.Instance != null && MissionManager.Instance.IsBeaconMissionActive)
            {
                promptPanel.SetActive(true);
                promptText.text = "[F]  RECOVER  " + _scanner.FocusedProbe.probeName.ToUpperInvariant();
            }
            else if (_scanner.FocusedPlanet != null)
            {
                promptPanel.SetActive(true);
                string pName = _scanner.FocusedPlanet.PlanetName.ToUpperInvariant();
                promptText.text = _scanner.FocusedPlanet.IsScanned
                    ? pName + " (SCANNED)   |   [I]  INSPECT DATA"
                    : pName + "   |   [F]  HOLD TO SCAN   |   [I]  DATA";
            }
            else
            {
                promptPanel.SetActive(false);
            }
        }

        if (scanBarRoot != null)
        {
            bool showScan = _scanner != null && _scanner.IsScanning;
            scanBarRoot.SetActive(showScan);
            if (showScan && scanBarFill != null)
                SetBarFill(scanBarFill, _scanner.ScanProgress01);
        }

        var mm = MissionManager.Instance;
        if (orbitGaugeRoot != null)
        {
            bool showOrbit = mm != null && mm.IsOrbitMissionActive;
            orbitGaugeRoot.SetActive(showOrbit);
            if (showOrbit)
            {
                if (orbitGaugeFill != null) SetBarFill(orbitGaugeFill, mm.OrbitHoldProgress01);
                if (orbitGaugeText != null)
                    orbitGaugeText.text = mm.IsInOrbitZone
                        ? string.Format("ORBIT LOCKED  {0:0}%", mm.OrbitHoldProgress01 * 100f)
                        : "APPROACH JUPITER ORBIT ZONE";
            }
        }

        if (beaconMeterRoot != null)
        {
            bool showBeacon = mm != null && mm.IsBeaconMissionActive;
            beaconMeterRoot.SetActive(showBeacon);
            if (showBeacon)
            {
                if (beaconMeterFill != null) SetBarFill(beaconMeterFill, mm.BeaconSignalStrength);
                if (beaconMeterText != null)
                    beaconMeterText.text = string.Format("DISTRESS SIGNAL  {0:0}%", mm.BeaconSignalStrength * 100f);
            }
        }
    }

    void UpdateTelemetry()
    {
        if (_ship == null) return;
        if (speedText != null)
            speedText.text = string.Format("{0:000} M/S", _ship.CurrentSpeed);
        if (boostBarFill != null)
        {
            SetBarFill(boostBarFill, _ship.BoostFuel);
            boostBarFill.color = _ship.BoostFuel < 0.22f
                ? Palette.WarningRed
                : (_ship.IsBoosting ? Palette.AccentAmber : Palette.AccentCyan);
        }
        if (autoAlignBadge != null)
            autoAlignBadge.SetActive(_ship.IsAutoAligning);
    }

    static void SetBarFill(Image bar, float value01)
    {
        if (bar == null) return;
        float v = Mathf.Clamp01(value01);
        if (bar.type == Image.Type.Filled && bar.sprite != null)
        {
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.fillAmount = v;
        }
        else
        {
            bar.rectTransform.anchorMax = new Vector2(v, 1f);
        }
    }
}
