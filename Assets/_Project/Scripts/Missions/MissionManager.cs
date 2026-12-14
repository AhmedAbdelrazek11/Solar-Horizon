using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drives the 5-mission Solar System expedition campaign, tracks objectives,
/// updates waypoints/auto-align targets, and persists campaign progress.
/// </summary>
public class MissionManager : MonoBehaviour
{
    const string KeyMissionIndex = "SV_MissionIdx";
    const string KeyScannedList = "SV_Scanned";
    const string KeyFlightTime = "SV_FlightTime";

    public static MissionManager Instance { get; private set; }

    public List<MissionData> missions = new List<MissionData>();

    public event Action<MissionData> OnMissionStarted;
    public event Action<MissionData> OnMissionCompleted;
    public event Action OnCampaignCompleted;
    public event Action<string, string, Color> OnNotification;

    public int CurrentMissionIndex { get; private set; }
    public bool IsCampaignComplete { get; private set; }
    public int CurrentStepIndex { get; private set; }
    public float OrbitHoldTimer { get; private set; }
    public float TotalFlightTime { get; private set; }
    public int ScannedCount => _scannedPlanets.Count;

    public Transform CurrentWaypointTarget { get; private set; }
    public string CurrentWaypointLabel { get; private set; }
    public string CurrentObjectiveText { get; private set; }
    public float CurrentProgress01 { get; private set; }

    public bool IsOrbitMissionActive { get; private set; }
    public bool IsInOrbitZone { get; private set; }
    public float OrbitHoldProgress01 { get; private set; }
    public bool IsBeaconMissionActive { get; private set; }
    public float BeaconSignalStrength { get; private set; }

    public MissionData ActiveMission =>
        (!IsCampaignComplete && CurrentMissionIndex >= 0 && CurrentMissionIndex < missions.Count)
            ? missions[CurrentMissionIndex]
            : null;

    readonly HashSet<string> _scannedPlanets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    SpaceShipControl _ship;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnEnable()
    {
        PlanetTarget.OnPlanetScanned += HandlePlanetScanned;
        DistressProbe.OnProbeRecovered += HandleProbeRecovered;
    }

    void OnDisable()
    {
        PlanetTarget.OnPlanetScanned -= HandlePlanetScanned;
        DistressProbe.OnProbeRecovered -= HandleProbeRecovered;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        _ship = FindFirstObjectByType<SpaceShipControl>();
        LoadProgress();
        RefreshMissionState();
    }

    public static bool HasSavedProgress()
    {
        return PlayerPrefs.GetInt(KeyMissionIndex, 0) > 0;
    }

    public void ResetProgress()
    {
        CurrentMissionIndex = 0;
        IsCampaignComplete = false;
        CurrentStepIndex = 0;
        OrbitHoldTimer = 0f;
        TotalFlightTime = 0f;
        _scannedPlanets.Clear();

        foreach (var pt in PlanetTarget.All)
            if (pt != null) pt.ResetScan();

        if (DistressProbe.Instance != null)
            DistressProbe.Instance.ResetProbe();

        PlayerPrefs.DeleteKey(KeyMissionIndex);
        PlayerPrefs.DeleteKey(KeyScannedList);
        PlayerPrefs.DeleteKey(KeyFlightTime);
        PlayerPrefs.Save();

        RefreshMissionState();
        if (ActiveMission != null)
            OnMissionStarted?.Invoke(ActiveMission);
    }

    void SaveProgress()
    {
        PlayerPrefs.SetInt(KeyMissionIndex, CurrentMissionIndex);
        PlayerPrefs.SetString(KeyScannedList, string.Join("|", _scannedPlanets));
        PlayerPrefs.SetFloat(KeyFlightTime, TotalFlightTime);
        PlayerPrefs.Save();
    }

    void LoadProgress()
    {
        CurrentMissionIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyMissionIndex, 0), 0, missions.Count);
        IsCampaignComplete = CurrentMissionIndex >= missions.Count && missions.Count > 0;
        TotalFlightTime = PlayerPrefs.GetFloat(KeyFlightTime, 0f);
        _scannedPlanets.Clear();

        string raw = PlayerPrefs.GetString(KeyScannedList, string.Empty);
        if (!string.IsNullOrEmpty(raw))
        {
            foreach (string name in raw.Split('|'))
            {
                if (string.IsNullOrEmpty(name)) continue;
                _scannedPlanets.Add(name);
                var pt = PlanetTarget.FindByName(name);
                if (pt != null) pt.MarkScanned(true);
            }
        }
    }

    void Update()
    {
        if (_ship == null || !_ship.ControlsEnabled || Time.timeScale == 0f) return;

        if (!IsCampaignComplete)
            TotalFlightTime += Time.deltaTime;

        var mission = ActiveMission;
        if (mission == null)
        {
            IsOrbitMissionActive = false;
            IsInOrbitZone = false;
            IsBeaconMissionActive = false;
            CurrentWaypointTarget = null;
            CurrentWaypointLabel = string.Empty;
            CurrentObjectiveText = "Expedition Complete — Free Roam across the Solar System";
            CurrentProgress01 = 1f;
            _ship.AutoAlignTarget = null;
            return;
        }

        UpdateMissionEvaluation(mission);
        _ship.AutoAlignTarget = CurrentWaypointTarget;
    }

    void UpdateMissionEvaluation(MissionData mission)
    {
        IsOrbitMissionActive = false;
        IsInOrbitZone = false;
        IsBeaconMissionActive = false;

        switch (mission.type)
        {
            case MissionType.ReachPlanet:
            {
                string targetName = mission.targetNames.Length > 0 ? mission.targetNames[0] : "Earth";
                var pt = PlanetTarget.FindByName(targetName);
                CurrentWaypointTarget = pt != null ? pt.transform : null;
                CurrentWaypointLabel = targetName;
                CurrentObjectiveText = "Fly into approach range of " + targetName;
                CurrentProgress01 = 0f;

                if (pt != null && Vector3.Distance(_ship.transform.position, pt.transform.position) <= pt.approachRadius)
                    CompleteActiveMission();
                break;
            }

            case MissionType.ScanPlanets:
            {
                int done = 0;
                PlanetTarget nearestUnscanned = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < mission.targetNames.Length; i++)
                {
                    string n = mission.targetNames[i];
                    if (_scannedPlanets.Contains(n))
                    {
                        done++;
                        continue;
                    }
                    var pt = PlanetTarget.FindByName(n);
                    if (pt != null)
                    {
                        float d = Vector3.Distance(_ship.transform.position, pt.transform.position);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            nearestUnscanned = pt;
                        }
                    }
                }

                CurrentWaypointTarget = nearestUnscanned != null ? nearestUnscanned.transform : null;
                CurrentWaypointLabel = nearestUnscanned != null ? nearestUnscanned.PlanetName : string.Empty;
                CurrentObjectiveText = string.Format("Approach & hold [F] to scan inner planets ({0}/{1})", done, mission.targetNames.Length);
                CurrentProgress01 = mission.targetNames.Length > 0 ? (float)done / mission.targetNames.Length : 1f;

                if (done >= mission.targetNames.Length && mission.targetNames.Length > 0)
                    CompleteActiveMission();
                break;
            }

            case MissionType.OrbitHold:
            {
                IsOrbitMissionActive = true;
                string targetName = mission.targetNames.Length > 0 ? mission.targetNames[0] : "Jupiter";
                var pt = PlanetTarget.FindByName(targetName);
                CurrentWaypointTarget = pt != null ? pt.transform : null;
                CurrentWaypointLabel = targetName;

                if (pt != null)
                {
                    float dist = Vector3.Distance(_ship.transform.position, pt.transform.position);
                    IsInOrbitZone = dist <= pt.orbitRadius;
                    if (IsInOrbitZone)
                        OrbitHoldTimer = Mathf.Min(mission.holdDuration, OrbitHoldTimer + Time.deltaTime);
                    else
                        OrbitHoldTimer = Mathf.Max(0f, OrbitHoldTimer - Time.deltaTime * 0.5f);
                }

                OrbitHoldProgress01 = mission.holdDuration > 0f ? Mathf.Clamp01(OrbitHoldTimer / mission.holdDuration) : 1f;
                CurrentProgress01 = OrbitHoldProgress01;
                CurrentObjectiveText = string.Format("Hold low orbit around {0} ({1:0.0}s / {2:0}s)", targetName, OrbitHoldTimer, mission.holdDuration);

                if (OrbitHoldTimer >= mission.holdDuration)
                    CompleteActiveMission();
                break;
            }

            case MissionType.DistressBeacon:
            {
                IsBeaconMissionActive = true;
                var probe = DistressProbe.Instance;
                var saturn = PlanetTarget.FindByName("Saturn");
                // Point the player toward Saturn's sector; once close, point right at the probe!
                if (probe != null)
                {
                    float d = Vector3.Distance(_ship.transform.position, probe.transform.position);
                    BeaconSignalStrength = probe.SignalStrength;
                    CurrentWaypointTarget = d < 650f ? probe.transform : (saturn != null ? saturn.transform : probe.transform);
                    CurrentWaypointLabel = d < 650f ? probe.probeName : "Saturn Sector (Signal)";
                    CurrentObjectiveText = d < probe.scanRange
                        ? "Hold [F] to recover " + probe.probeName + " black box"
                        : "Track the distress ping near Saturn";
                    CurrentProgress01 = probe.IsRecovered ? 1f : BeaconSignalStrength * 0.8f;

                    if (probe.IsRecovered)
                        CompleteActiveMission();
                }
                break;
            }

            case MissionType.SequenceTour:
            {
                if (CurrentStepIndex >= mission.targetNames.Length)
                {
                    CompleteActiveMission();
                    return;
                }
                string stepTarget = mission.targetNames[CurrentStepIndex];
                var pt = PlanetTarget.FindByName(stepTarget);
                CurrentWaypointTarget = pt != null ? pt.transform : null;
                CurrentWaypointLabel = stepTarget;
                CurrentObjectiveText = string.Format("Grand Tour ({0}/{1}): Visit {2}", CurrentStepIndex, mission.targetNames.Length, stepTarget);
                CurrentProgress01 = (float)CurrentStepIndex / mission.targetNames.Length;

                if (pt != null && Vector3.Distance(_ship.transform.position, pt.transform.position) <= pt.approachRadius)
                {
                    CurrentStepIndex++;
                    CurrentProgress01 = (float)CurrentStepIndex / mission.targetNames.Length;
                    OnNotification?.Invoke("WAYPOINT REACHED", stepTarget + " logged in flight computer", Palette.AccentCyan);
                    SpaceAudioManager.Instance?.PlayMissionComplete();
                    if (CurrentStepIndex >= mission.targetNames.Length)
                        CompleteActiveMission();
                    else
                    {
                        string nextTarget = mission.targetNames[CurrentStepIndex];
                        var nextPt = PlanetTarget.FindByName(nextTarget);
                        CurrentWaypointTarget = nextPt != null ? nextPt.transform : null;
                        CurrentWaypointLabel = nextTarget;
                        CurrentObjectiveText = string.Format("Grand Tour ({0}/{1}): Visit {2}", CurrentStepIndex, mission.targetNames.Length, nextTarget);
                    }
                }
                break;
            }
        }
    }

    void HandlePlanetScanned(PlanetTarget planet)
    {
        if (planet == null) return;
        _scannedPlanets.Add(planet.PlanetName);
        OnNotification?.Invoke("PLANET SCANNED: " + planet.PlanetName.ToUpperInvariant(), "Press [I] anytime nearby to inspect planetary dossier", planet.data != null ? planet.data.titleColor : Palette.AccentCyan);
        SaveProgress();
    }

    void HandleProbeRecovered(DistressProbe probe)
    {
        OnNotification?.Invoke("BLACK BOX RECOVERED", probe.probeName + " telemetry uplink restored", Palette.AccentAmber);
    }

    void CompleteActiveMission()
    {
        var completed = ActiveMission;
        if (completed == null) return;

        SpaceAudioManager.Instance?.PlayMissionComplete();
        OnMissionCompleted?.Invoke(completed);
        OnNotification?.Invoke("MISSION COMPLETE: " + completed.title.ToUpperInvariant(), completed.completionFact, Palette.SuccessGreen);

        CurrentMissionIndex++;
        CurrentStepIndex = 0;
        OrbitHoldTimer = 0f;
        OrbitHoldProgress01 = 0f;

        if (CurrentMissionIndex >= missions.Count)
        {
            IsCampaignComplete = true;
            SaveProgress();
            RefreshMissionState();
            OnCampaignCompleted?.Invoke();
        }
        else
        {
            SaveProgress();
            RefreshMissionState();
            if (ActiveMission != null)
                OnMissionStarted?.Invoke(ActiveMission);
        }
    }

    void RefreshMissionState()
    {
        CurrentStepIndex = 0;
        OrbitHoldTimer = 0f;
        OrbitHoldProgress01 = 0f;
        var m = ActiveMission;
        if (m == null)
        {
            CurrentWaypointTarget = null;
            CurrentWaypointLabel = string.Empty;
            CurrentObjectiveText = "Expedition Complete — Free Roam across the Solar System";
            CurrentProgress01 = 1f;
            return;
        }
        CurrentObjectiveText = m.briefing;
        CurrentProgress01 = 0f;
        if (m.targetNames != null && m.targetNames.Length > 0)
        {
            var pt = PlanetTarget.FindByName(m.targetNames[0]);
            if (pt != null)
            {
                CurrentWaypointTarget = pt.transform;
                CurrentWaypointLabel = pt.PlanetName;
            }
        }
    }
}
