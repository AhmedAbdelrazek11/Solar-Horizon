using UnityEngine;

/// <summary>
/// Arcade-smooth spacecraft controller built on the Input System and non-kinematic Rigidbody physics.
/// Calm forward/reverse acceleration, smooth A/D yaw turning with capped auto-leveling bank,
/// gentle mouse steering, rechargeable boost afterburner, airbrake, and auto-align assist.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class SpaceShipControl : MonoBehaviour
{
    [Header("Flight Speeds")]
    public float cruiseSpeed = 95f;
    public float boostSpeed = 245f;
    public float reverseSpeed = 52f;
    public float liftSpeed = 55f;
    public float acceleration = 4.2f;
    public float reverseAcceleration = 3.2f;
    public float baseDamping = 2.0f;
    public float brakeDamping = 5.5f;

    [Header("Turning & Steering")]
    public float yawTurnSpeed = 58f;
    public float mouseYawSpeed = 32f;
    public float mousePitchSpeed = 28f;
    public float maxPitchAngle = 75f;
    public float maxBankAngle = 22f;
    public float bankLerpSpeed = 5.5f;
    public float turnSmoothSpeed = 7f;
    public float autoAlignSpeed = 4.5f;

    [Header("Boost Fuel")]
    public float boostDrainPerSec = 0.24f;
    public float boostRechargePerSec = 0.24f;
    public float boostRechargeDelay = 0.75f;

    [Header("Visual Effects")]
    public GameObject engineFire;
    public ParticleSystem speedDust;
    public Renderer engineCoreRenderer;
    public TrailRenderer[] wingTrails;

    [Header("Thruster Rig")]
    public Transform thrusterPlumeOuter;
    public Transform thrusterPlumeCore;
    public ParticleSystem thrusterSparks;
    public Light thrusterLight;

    public bool ControlsEnabled { get; set; } = true;
    public Transform AutoAlignTarget { get; set; }

    public float CurrentSpeed { get; private set; }
    public float NormalizedSpeed { get; private set; }
    public float BoostFuel { get; private set; } = 1f;
    public bool IsBoosting { get; private set; }
    public bool IsAutoAligning { get; private set; }
    public float ThrottleInput { get; private set; }
    public float CurrentBankNormalized => maxBankAngle > 0.01f ? _currentBank / maxBankAngle : 0f;
    public Quaternion StabilizedRotation => Quaternion.Euler(_pitch, _yaw, _currentBank * 0.2f);

    Rigidbody _rb;
    Vector3 _spawnPos;
    Quaternion _spawnRot;
    Vector3 _baseEngineScale = new Vector3(0.01f, 0.01f, 0.01f);
    Light _engineLight;
    Material _engineCoreMat;
    Material _outerPlumeMat;
    Material _corePlumeMat;
    Vector3 _baseOuterPlumeScale = new Vector3(0.85f, 0.85f, 2.4f);
    Vector3 _baseCorePlumeScale = new Vector3(0.45f, 0.45f, 1.8f);
    Vector3 _baseOuterPlumePos;
    Vector3 _baseCorePlumePos;
    float _plumeBlend;

    float _rechargeTimer;
    bool _wasBoosting;
    Vector2 _pendingLook;
    Vector2 _smoothedLook;
    float _yaw;
    float _pitch;
    float _currentBank;
    float _smoothedTurn;
    float _smoothedThrust;

    static readonly int IntensityPropId = Shader.PropertyToID("_Intensity");
    static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.linearDamping = baseDamping;
        _rb.angularDamping = 6f;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        _spawnPos = transform.position;
        _spawnRot = transform.rotation;
        SyncHeadingFromTransform();

        if (engineFire != null)
        {
            _baseEngineScale = engineFire.transform.localScale;
            if (_baseEngineScale.sqrMagnitude < 1e-8f) _baseEngineScale = new Vector3(0.01f, 0.01f, 0.01f);
            _engineLight = engineFire.GetComponentInChildren<Light>(true);
            engineFire.SetActive(false);
        }

        if (engineCoreRenderer != null)
            _engineCoreMat = engineCoreRenderer.material;

        if (thrusterPlumeOuter != null)
        {
            _baseOuterPlumeScale = thrusterPlumeOuter.localScale;
            _baseOuterPlumePos = thrusterPlumeOuter.localPosition;
            var r = thrusterPlumeOuter.GetComponent<Renderer>();
            if (r != null) _outerPlumeMat = r.material;
        }
        if (thrusterPlumeCore != null)
        {
            _baseCorePlumeScale = thrusterPlumeCore.localScale;
            _baseCorePlumePos = thrusterPlumeCore.localPosition;
            var r = thrusterPlumeCore.GetComponent<Renderer>();
            if (r != null) _corePlumeMat = r.material;
        }
    }

    void Start()
    {
        GameInput.EnsureCreated();
    }

    void OnEnable() { FloatingOrigin.OnOriginShifted += HandleOriginShift; }
    void OnDisable() { FloatingOrigin.OnOriginShifted -= HandleOriginShift; }

    // Spawn point is cached in world space, so it has to travel with the floating origin.
    void HandleOriginShift(Vector3 delta) { _spawnPos += delta; }

    void SyncHeadingFromTransform()
    {
        Vector3 e = transform.eulerAngles;
        _yaw = e.y;
        _pitch = NormalizeAngle(e.x);
        _pitch = Mathf.Clamp(_pitch, -maxPitchAngle, maxPitchAngle);
        _currentBank = 0f;
        _smoothedTurn = 0f;
        _smoothedThrust = 0f;
    }

    static float NormalizeAngle(float a)
    {
        while (a > 180f) a -= 360f;
        while (a < -180f) a += 360f;
        return a;
    }

    public void ResetShip()
    {
        BoostFuel = 1f;
        IsBoosting = false;
        _wasBoosting = false;
        _plumeBlend = 0f;
        _pendingLook = Vector2.zero;
        _smoothedLook = Vector2.zero;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(_spawnPos, _spawnRot);
        SyncHeadingFromTransform();
        ClearTrails();
        if (SpaceCameraRig.Instance != null)
            SpaceCameraRig.Instance.SnapToTarget();
    }

    void ClearTrails()
    {
        if (wingTrails == null) return;
        for (int i = 0; i < wingTrails.Length; i++)
            if (wingTrails[i] != null) wingTrails[i].Clear();
    }

    void Update()
    {
        if (!ControlsEnabled || Time.timeScale == 0f)
        {
            ThrottleInput = 0f;
            IsBoosting = false;
            IsAutoAligning = false;
            _pendingLook = Vector2.zero;
            UpdateVisuals();
            SpaceAudioManager.Instance?.SetEngineState(0f, false, false);
            return;
        }

        float rawThrust = GameInput.ReadAxis(GameInput.Thrust);
        bool unlimitedBoost = GameSettings.UnlimitedBoost;
        if (unlimitedBoost && BoostFuel < 1f)
        {
            BoostFuel = 1f;
            _rechargeTimer = 0f;
        }

        bool wantsBoost = GameInput.Held(GameInput.Boost) && rawThrust >= -0.05f && (unlimitedBoost || BoostFuel > 0.02f);

        if (wantsBoost)
        {
            IsBoosting = true;
            ThrottleInput = Mathf.Max(rawThrust, 1f);
            if (unlimitedBoost)
            {
                BoostFuel = 1f;
                _rechargeTimer = 0f;
            }
            else
            {
                BoostFuel = Mathf.Max(0f, BoostFuel - boostDrainPerSec * Time.deltaTime);
                _rechargeTimer = boostRechargeDelay;
            }
            if (!_wasBoosting)
            {
                SpaceAudioManager.Instance?.PlayBoost();
                SpaceCameraRig.Instance?.AddTrauma(0.28f);
            }
        }
        else
        {
            IsBoosting = false;
            ThrottleInput = rawThrust;
            if (unlimitedBoost)
            {
                BoostFuel = 1f;
                _rechargeTimer = 0f;
            }
            else if (_rechargeTimer > 0f) _rechargeTimer -= Time.deltaTime;
            else BoostFuel = Mathf.Min(1f, BoostFuel + boostRechargePerSec * Time.deltaTime);
        }
        _wasBoosting = IsBoosting;

        IsAutoAligning = GameInput.Held(GameInput.AutoAlign) && AutoAlignTarget != null;

        // Sample mouse delta per rendered frame so physics cadence never drops or doubles mouse input
        _pendingLook += GameInput.ReadLook();

        CurrentSpeed = _rb.linearVelocity.magnitude;
        NormalizedSpeed = Mathf.Clamp01(CurrentSpeed / boostSpeed);

        UpdateVisuals();
        SpaceAudioManager.Instance?.SetEngineState(NormalizedSpeed, IsBoosting, true);
    }

    void FixedUpdate()
    {
        if (!ControlsEnabled || Time.timeScale == 0f)
        {
            _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, Vector3.zero, Time.fixedDeltaTime * 5f);
            _rb.angularVelocity = Vector3.zero;
            return;
        }

        float turnInput = GameInput.ReadAxis(GameInput.Strafe);
        float rollInput = GameInput.ReadAxis(GameInput.Roll);

        // 1. Heading & smooth capped bank steering
        if (IsAutoAligning && AutoAlignTarget != null)
        {
            Vector3 dir = (AutoAlignTarget.position - transform.position).normalized;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                Vector3 te = targetRot.eulerAngles;
                float targetPitch = Mathf.Clamp(NormalizeAngle(te.x), -maxPitchAngle, maxPitchAngle);
                float t = 1f - Mathf.Exp(-autoAlignSpeed * Time.fixedDeltaTime);
                _yaw = Mathf.LerpAngle(_yaw, te.y, t);
                _pitch = Mathf.Lerp(_pitch, targetPitch, t);
                _currentBank = Mathf.Lerp(_currentBank, 0f, t);
            }
            _pendingLook = Vector2.zero;
        }
        else
        {
            Vector2 rawLook = _pendingLook;
            _pendingLook = Vector2.zero;
            float sens = GameSettings.MouseSensitivity;
            float invertSign = GameSettings.InvertY ? 1f : -1f;
            Vector2 targetLook = new Vector2(rawLook.x * sens, rawLook.y * sens * invertSign);
            _smoothedLook = Vector2.Lerp(_smoothedLook, targetLook, 1f - Mathf.Exp(-12f * Time.fixedDeltaTime));

            _smoothedTurn = Mathf.Lerp(_smoothedTurn, turnInput, 1f - Mathf.Exp(-turnSmoothSpeed * Time.fixedDeltaTime));

            _yaw += _smoothedTurn * yawTurnSpeed * Time.fixedDeltaTime + _smoothedLook.x * mouseYawSpeed * 0.08f;
            _pitch = Mathf.Clamp(_pitch + _smoothedLook.y * mousePitchSpeed * 0.08f, -maxPitchAngle, maxPitchAngle);

            float desiredBank = Mathf.Clamp(-_smoothedTurn * maxBankAngle - rollInput * (maxBankAngle * 0.65f), -maxBankAngle, maxBankAngle);
            _currentBank = Mathf.Lerp(_currentBank, desiredBank, 1f - Mathf.Exp(-bankLerpSpeed * Time.fixedDeltaTime));
        }

        _rb.MoveRotation(Quaternion.Euler(_pitch, _yaw, _currentBank));

        // 2. Smooth forward/reverse linear flight (afterburner boost engages forward automatically)
        bool braking = GameInput.Held(GameInput.Brake);
        _rb.linearDamping = braking ? brakeDamping : baseDamping;

        float targetThrust = ThrottleInput;
        float rampRate = targetThrust >= 0f ? 4.5f : 3.2f;
        _smoothedThrust = Mathf.MoveTowards(_smoothedThrust, targetThrust, rampRate * Time.fixedDeltaTime);

        float lift = GameInput.ReadAxis(GameInput.Lift);

        float forwardSpeed = _smoothedThrust >= 0f
            ? (IsBoosting ? boostSpeed : cruiseSpeed) * _smoothedThrust
            : reverseSpeed * _smoothedThrust;

        Vector3 headingForward = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.forward;
        Vector3 headingUp = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.up;
        Vector3 desiredVel = headingForward * forwardSpeed + headingUp * (lift * liftSpeed);

        if (!braking)
        {
            float accel = _smoothedThrust < -0.05f ? reverseAcceleration : acceleration;
            _rb.AddForce((desiredVel - _rb.linearVelocity) * accel, ForceMode.Acceleration);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount == 0) return;
        Vector3 normal = collision.GetContact(0).normal;
        _rb.AddForce(normal * 45f, ForceMode.VelocityChange);
        SpaceCameraRig.Instance?.AddTrauma(0.55f);
        SpaceAudioManager.Instance?.PlayCollision();
    }

    void UpdateVisuals()
    {
        float targetPower = !ControlsEnabled ? 0f : (IsBoosting ? 1.25f : (ThrottleInput > 0.05f ? 0.75f : 0.15f));
        _plumeBlend = Mathf.Lerp(_plumeBlend, targetPower, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        float flicker = 0.95f + 0.06f * Mathf.Sin(Time.unscaledTime * 52f);

        UpdatePlume(thrusterPlumeOuter, _outerPlumeMat, _baseOuterPlumeScale, _baseOuterPlumePos, _plumeBlend, flicker, 0.35f);
        UpdatePlume(thrusterPlumeCore, _corePlumeMat, _baseCorePlumeScale, _baseCorePlumePos, _plumeBlend, flicker, 0.55f);

        if (thrusterSparks != null)
        {
            var em = thrusterSparks.emission;
            em.rateOverTime = !ControlsEnabled ? 0f : (IsBoosting ? 65f : (ThrottleInput > 0.05f ? 22f : 0f));
        }

        if (thrusterLight != null)
        {
            // Shuttle is 0.02 scale (0.11 units long), so keep point light tiny to avoid blowing out the white hull
            thrusterLight.intensity = !ControlsEnabled ? 0.0002f : Mathf.Lerp(0.0003f, IsBoosting ? 0.0025f : 0.0012f, Mathf.Clamp01(_plumeBlend / 1.2f)) * flicker;
            thrusterLight.color = IsBoosting ? new Color(0.45f, 0.85f, 1f) : new Color(0.22f, 0.72f, 1f);
        }

        if (engineFire != null && engineFire.activeSelf)
            engineFire.SetActive(false);

        if (_engineCoreMat != null)
        {
            float glow = !ControlsEnabled ? 0.35f : (IsBoosting ? 1.35f : (ThrottleInput > 0.05f ? 0.95f : (ThrottleInput < -0.05f ? 0.2f : 0.55f)));
            _engineCoreMat.SetColor(BaseColorPropId, new Color(0.25f, 0.82f, 1.0f, 1f) * glow * flicker);
        }

        if (wingTrails != null)
        {
            bool emitTrails = ControlsEnabled && CurrentSpeed > cruiseSpeed * 0.32f;
            for (int i = 0; i < wingTrails.Length; i++)
            {
                if (wingTrails[i] != null)
                    wingTrails[i].emitting = emitTrails;
            }
        }

        if (speedDust != null)
        {
            var emission = speedDust.emission;
            float speedFactor = ControlsEnabled ? Mathf.Clamp01(CurrentSpeed / cruiseSpeed) : 0f;
            emission.rateOverTime = Mathf.Lerp(12f, IsBoosting ? 210f : 95f, speedFactor);
        }
    }

    static void UpdatePlume(Transform plume, Material mat, Vector3 baseScale, Vector3 basePos, float power, float flicker, float baseIntensity)
    {
        if (plume == null) return;
        float lenMult = Mathf.Max(0.22f, power) * flicker;
        float radMult = Mathf.Lerp(0.55f, 1.28f, Mathf.Clamp01(power / 1.45f));
        plume.localScale = new Vector3(baseScale.x * radMult, baseScale.y * radMult, baseScale.z * lenMult);
        // Keep the front nozzle anchor stationary as length grows backward along -Z
        float halfDeltaZ = (plume.localScale.z - baseScale.z) * 0.5f;
        plume.localPosition = new Vector3(basePos.x, basePos.y, basePos.z - halfDeltaZ);

        if (mat != null)
            mat.SetFloat(IntensityPropId, baseIntensity * Mathf.Clamp(power, 0.12f, 1.8f) * flicker);
    }
}
