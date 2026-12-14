using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Chase camera locked tightly to the ship's position with zero linear velocity lag,
/// smooth rotational follow on StabilizedRotation, subtle FOV breathing, trauma shake,
/// and an orbiting title-screen camera mode.
/// </summary>
[RequireComponent(typeof(Camera))]
public class SpaceCameraRig : MonoBehaviour
{
    public static SpaceCameraRig Instance { get; private set; }

    [Header("Target")]
    public Transform target;
    public Vector3 worldChaseOffset = new Vector3(0f, 0.078f, -0.195f);
    public Vector3 boostChaseOffset = new Vector3(0f, 0.080f, -0.232f);
    public Vector3 reverseChaseOffset = new Vector3(0f, 0.078f, -0.185f);
    public Vector3 lookAheadOffset = new Vector3(0f, 0.020f, 0.55f);

    [Header("Smoothing")]
    public float offsetLerpSpeed = 5f;
    public float rotationLerpSpeed = 12f;

    [Header("Dynamic FOV")]
    public float baseFov = 60f;
    public float boostFov = 70f;
    public float reverseFov = 57f;
    public float fovLerpSpeed = 5.0f;

    [Header("Title Orbit")]
    public bool titleOrbitMode = true;
    public float titleOrbitSpeed = 5.0f;
    public float titleOrbitDistance = 0.34f;
    public float titleOrbitHeight = 0.10f;

    [Header("Post-FX Reference")]
    public Volume globalVolume;

    Camera _cam;
    SpaceShipControl _ship;
    Quaternion _smoothedRot = Quaternion.identity;
    Vector3 _currentOffset;
    float _trauma;
    float _titleAngle = 148f;
    float _currentChromatic;
    ChromaticAberration _chromatic;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _cam = GetComponent<Camera>();
        _currentOffset = worldChaseOffset;
    }

    void Start()
    {
        if (target != null) _ship = target.GetComponent<SpaceShipControl>();
        if (globalVolume == null) globalVolume = FindFirstObjectByType<Volume>();
        if (globalVolume != null && globalVolume.profile != null)
            globalVolume.profile.TryGet(out _chromatic);

        SnapToTarget();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void AddTrauma(float amount)
    {
        _trauma = Mathf.Clamp01(_trauma + amount);
    }

    public void SetTitleMode(bool isTitle)
    {
        titleOrbitMode = isTitle;
        if (!isTitle) SnapToTarget();
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        if (_ship == null) _ship = target.GetComponent<SpaceShipControl>();
        _smoothedRot = _ship != null ? _ship.StabilizedRotation : target.rotation;
        _currentOffset = worldChaseOffset;
        transform.position = target.position + _smoothedRot * _currentOffset;
        Vector3 lookPoint = target.position + _smoothedRot * lookAheadOffset;
        transform.rotation = Quaternion.LookRotation((lookPoint - transform.position).normalized, _smoothedRot * Vector3.up);
        if (_cam) _cam.fieldOfView = baseFov;
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (_ship == null) _ship = target.GetComponent<SpaceShipControl>();

        if (titleOrbitMode)
        {
            UpdateTitleOrbit();
            return;
        }

        float speedNorm = _ship != null ? _ship.NormalizedSpeed : 0f;
        bool boosting = _ship != null && _ship.IsBoosting;
        float throttle = _ship != null ? _ship.ThrottleInput : 0f;
        Quaternion refRot = _ship != null ? _ship.StabilizedRotation : target.rotation;

        if (boosting) AddTrauma(Time.unscaledDeltaTime * 0.30f);

        // Smooth rotational follow only; position tracks target tightly with zero velocity lag
        _smoothedRot = Quaternion.Slerp(_smoothedRot, refRot, 1f - Mathf.Exp(-rotationLerpSpeed * Time.unscaledDeltaTime));

        Vector3 desiredOffset = boosting
            ? boostChaseOffset
            : (throttle < -0.05f ? reverseChaseOffset : Vector3.Lerp(worldChaseOffset, new Vector3(0f, 0.078f, -0.205f), speedNorm));
        _currentOffset = Vector3.Lerp(_currentOffset, desiredOffset, 1f - Mathf.Exp(-offsetLerpSpeed * Time.unscaledDeltaTime));

        transform.position = target.position + _smoothedRot * _currentOffset;
        Vector3 lookPoint = target.position + _smoothedRot * lookAheadOffset;
        transform.rotation = Quaternion.LookRotation((lookPoint - transform.position).normalized, _smoothedRot * Vector3.up);

        if (_trauma > 0.001f)
        {
            float shake = _trauma * _trauma;
            float t = Time.unscaledTime * 28f;
            Vector3 rotShake = new Vector3(
                (Mathf.PerlinNoise(t, 0f) - 0.5f) * 1.8f,
                (Mathf.PerlinNoise(0f, t) - 0.5f) * 1.8f,
                (Mathf.PerlinNoise(t, t) - 0.5f) * 2.2f
            ) * shake;
            transform.rotation *= Quaternion.Euler(rotShake);
            _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 1.8f);
        }

        if (_cam != null)
        {
            float targetFov = boosting
                ? boostFov
                : (throttle < -0.05f ? reverseFov : Mathf.Lerp(baseFov, boostFov, speedNorm * 0.28f));
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, 1f - Mathf.Exp(-fovLerpSpeed * Time.unscaledDeltaTime));
        }

        if (_chromatic != null)
        {
            float targetChr = boosting ? 0.16f : 0f;
            _currentChromatic = Mathf.Lerp(_currentChromatic, targetChr, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            _chromatic.intensity.value = _currentChromatic;
        }
    }

    void UpdateTitleOrbit()
    {
        _titleAngle = Mathf.Repeat(_titleAngle + titleOrbitSpeed * Time.unscaledDeltaTime, 360f);
        Vector3 offset = Quaternion.Euler(0f, _titleAngle, 0f) * new Vector3(0f, titleOrbitHeight, -titleOrbitDistance);
        transform.position = target.position + offset;

        Vector3 focal = target.position + target.forward * 0.08f + Vector3.up * 0.02f;
        transform.rotation = Quaternion.LookRotation((focal - transform.position).normalized, Vector3.up);

        if (_cam != null)
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, baseFov - 4f, Time.unscaledDeltaTime * 3f);
        if (_chromatic != null)
            _chromatic.intensity.value = 0f;
    }
}
