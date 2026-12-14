using System;
using UnityEngine;

/// <summary>
/// Attached to the player spacecraft. Detects nearby planets or the distress probe,
/// handles hold-[F] scanning, and exposes the focused planet for [I] inspection.
/// The [I] key itself is owned by GameFlowManager (single owner = no same-frame open/close).
/// </summary>
public class PlanetScanner : MonoBehaviour
{
    public float scanDuration = 1.8f;
    public float lookAngleLimit = 60f;

    /// <summary>Planet in the look cone and approach radius (used for scanning, prompts, and [I] inspect).</summary>
    public PlanetTarget FocusedPlanet { get; private set; }
    public DistressProbe FocusedProbe { get; private set; }
    public float ScanProgress01 { get; private set; }
    public bool IsScanning { get; private set; }

    SpaceShipControl _ship;
    float _scanTimer;

    void Awake()
    {
        _ship = GetComponent<SpaceShipControl>();
    }

    void Update()
    {
        if (_ship == null || !_ship.ControlsEnabled || Time.timeScale == 0f)
        {
            ResetScanState();
            return;
        }

        RefreshTargets();

        bool canScanPlanet = FocusedPlanet != null && !FocusedPlanet.IsScanned;
        bool canScanProbe = FocusedProbe != null && !FocusedProbe.IsRecovered &&
                            MissionManager.Instance != null && MissionManager.Instance.IsBeaconMissionActive;

        if ((canScanPlanet || canScanProbe) && GameInput.Held(GameInput.Scan))
        {
            IsScanning = true;
            _scanTimer += Time.deltaTime;
            ScanProgress01 = Mathf.Clamp01(_scanTimer / scanDuration);
            SpaceAudioManager.Instance?.SetScanning(true, ScanProgress01);

            if (_scanTimer >= scanDuration)
            {
                if (canScanProbe) FocusedProbe.Recover();
                else if (canScanPlanet) FocusedPlanet.MarkScanned();

                SpaceAudioManager.Instance?.PlayMissionComplete();
                ResetScanState();
            }
        }
        else
        {
            ResetScanState();
        }
    }

    void ResetScanState()
    {
        IsScanning = false;
        _scanTimer = 0f;
        ScanProgress01 = 0f;
        SpaceAudioManager.Instance?.SetScanning(false, 0f);
    }

    int _lastRefreshFrame = -1;

    /// <summary>Recomputes FocusedProbe and FocusedPlanet (once per frame).</summary>
    public void RefreshTargets()
    {
        if (_lastRefreshFrame == Time.frameCount) return;
        _lastRefreshFrame = Time.frameCount;

        FocusedProbe = null;
        var probe = DistressProbe.Instance;
        if (probe != null && !probe.IsRecovered && MissionManager.Instance != null && MissionManager.Instance.IsBeaconMissionActive)
        {
            if (Vector3.Distance(transform.position, probe.transform.position) <= probe.scanRange)
                FocusedProbe = probe;
        }

        PlanetTarget best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < PlanetTarget.All.Count; i++)
        {
            var pt = PlanetTarget.All[i];
            if (pt == null) continue;
            float dist = Vector3.Distance(transform.position, pt.transform.position);
            if (dist > pt.approachRadius) continue;

            Vector3 dir = (pt.transform.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, dir);
            if (angle <= lookAngleLimit && dist < bestScore)
            {
                bestScore = dist;
                best = pt;
            }
        }
        FocusedPlanet = best;
    }
}
