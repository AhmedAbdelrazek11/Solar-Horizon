using System;
using UnityEngine;

/// <summary>
/// Derelict research probe orbiting Saturn that emits a proximity-scaled distress beacon.
/// </summary>
public class DistressProbe : MonoBehaviour
{
    public static DistressProbe Instance { get; private set; }
    public static event Action<DistressProbe> OnProbeRecovered;

    [Header("Settings")]
    public string probeName = "Voyager-IX Probe";
    public float scanRange = 55f;
    public float maxSignalRange = 2400f;
    public Transform saturnCenter;
    public float orbitDistance = 195f;
    public float orbitSpeed = 6f;

    [Header("Beacon Visuals")]
    public Light beaconLight;
    public Renderer beaconBulbRenderer;

    public bool IsRecovered { get; private set; }
    public float SignalStrength { get; private set; }

    float _orbitAngle = 42f;
    float _pingTimer;
    Transform _player;
    Material _bulbMat;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (beaconBulbRenderer != null)
            _bulbMat = beaconBulbRenderer.material;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        var ship = FindFirstObjectByType<SpaceShipControl>();
        if (ship != null) _player = ship.transform;
    }

    void Update()
    {
        if (saturnCenter != null)
        {
            _orbitAngle = Mathf.Repeat(_orbitAngle + orbitSpeed * Time.deltaTime, 360f);
            Vector3 offset = Quaternion.Euler(14f, _orbitAngle, 0f) * (Vector3.right * orbitDistance);
            transform.position = saturnCenter.position + offset;
            transform.Rotate(Vector3.up * 22f * Time.deltaTime, Space.Self);
        }

        if (_player == null) return;

        float dist = Vector3.Distance(transform.position, _player.position);
        SignalStrength = 1f - Mathf.Clamp01((dist - scanRange) / Mathf.Max(1f, maxSignalRange - scanRange));

        bool beaconActive = MissionManager.Instance != null && MissionManager.Instance.IsBeaconMissionActive && !IsRecovered;
        float blinkInterval = Mathf.Lerp(1.6f, 0.28f, SignalStrength);
        float pulse = Mathf.PingPong(Time.time / (blinkInterval * 0.5f), 1f);

        if (beaconLight != null)
            beaconLight.intensity = IsRecovered ? 0.4f : Mathf.Lerp(0.5f, 8f, pulse);

        if (_bulbMat != null)
        {
            Color col = IsRecovered ? Palette.SuccessGreen : Palette.AccentAmber;
            _bulbMat.color = col * (IsRecovered ? 1.5f : Mathf.Lerp(0.6f, 3.2f, pulse));
        }

        if (beaconActive && Time.timeScale > 0f)
        {
            _pingTimer -= Time.deltaTime;
            if (_pingTimer <= 0f)
            {
                _pingTimer = blinkInterval;
                SpaceAudioManager.Instance?.PlayBeaconPing(SignalStrength);
            }
        }
    }

    public void Recover()
    {
        if (IsRecovered) return;
        IsRecovered = true;
        OnProbeRecovered?.Invoke(this);
    }

    public void ResetProbe()
    {
        IsRecovered = false;
        _pingTimer = 0f;
    }
}
