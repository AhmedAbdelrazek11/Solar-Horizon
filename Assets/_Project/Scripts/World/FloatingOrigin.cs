using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floating origin: keeps the player near Unity's (0,0,0) so float precision stays high anywhere in the
/// Solar System. When the focus (the ship) drifts past <see cref="threshold"/>, every root object, the ship's
/// Rigidbody, world-space trails / lines / particles are shifted back by the same amount in one frame.
///
/// Runs after every other LateUpdate (camera included), so the shifted frame renders consistently.
/// Systems that cache world positions should either read <see cref="WorldOrigin"/> (where the Sun's
/// true origin currently is) or listen to <see cref="OnOriginShifted"/>.
/// </summary>
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public class FloatingOrigin : MonoBehaviour
{
    /// <summary>Current Unity-space position of the true world origin (the Sun's frame).</summary>
    public static Vector3 WorldOrigin { get; private set; }

    /// <summary>Raised after a shift with the delta that was added to every world position.</summary>
    public static event Action<Vector3> OnOriginShifted;

    [Tooltip("Object kept near the origin. Defaults to the SpaceShipControl in the scene.")]
    public Transform focus;
    [Tooltip("Distance from (0,0,0) at which the world is re-centred on the focus.")]
    public float threshold = 500f;

    public int ShiftCount { get; private set; }

    readonly List<GameObject> _roots = new List<GameObject>();
    Vector3[] _points = new Vector3[256];
    ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[256];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        WorldOrigin = Vector3.zero;
        OnOriginShifted = null;
    }

    void Awake()
    {
        WorldOrigin = Vector3.zero;
    }

    void Start()
    {
        if (focus == null)
        {
            var ship = FindFirstObjectByType<SpaceShipControl>();
            if (ship != null) focus = ship.transform;
        }
    }

    void LateUpdate()
    {
        if (focus == null) return;
        Vector3 p = focus.position;
        if (p.sqrMagnitude < threshold * threshold) return;
        Shift(-p);
    }

    /// <summary>Adds <paramref name="delta"/> to every world-space position in the scene.</summary>
    public void Shift(Vector3 delta)
    {
        // 1. Remember true physics poses (the transform holds the interpolated pose, which lags slightly).
        var bodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        var bodyPositions = new Vector3[bodies.Length];
        for (int i = 0; i < bodies.Length; i++) bodyPositions[i] = bodies[i].position;

        // 2. Move every root object (UI canvases are screen-space, leave them alone).
        gameObject.scene.GetRootGameObjects(_roots);
        for (int i = 0; i < _roots.Count; i++)
        {
            var root = _roots[i];
            if (root.GetComponent<Canvas>() != null) continue;
            root.transform.position += delta;
        }

        // 3. Push transforms into physics, then restore exact physics poses (teleport, no interpolation smear).
        Physics.SyncTransforms();
        for (int i = 0; i < bodies.Length; i++)
            if (bodies[i] != null) bodies[i].position = bodyPositions[i] + delta;

        // 4. World-space trail / line points.
        foreach (var tr in FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None))
        {
            int n = tr.positionCount;
            if (n == 0) continue;
            EnsurePoints(n);
            tr.GetPositions(_points);
            for (int k = 0; k < n; k++) _points[k] += delta;
            tr.SetPositions(_points);
        }
        foreach (var lr in FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
        {
            if (!lr.useWorldSpace) continue;
            int n = lr.positionCount;
            if (n == 0) continue;
            EnsurePoints(n);
            lr.GetPositions(_points);
            for (int k = 0; k < n; k++) _points[k] += delta;
            lr.SetPositions(_points);
        }

        // 5. World-simulated particles.
        foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
        {
            if (ps.main.simulationSpace != ParticleSystemSimulationSpace.World) continue;
            int n = ps.particleCount;
            if (n == 0) continue;
            if (_particles.Length < n) _particles = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(n)];
            n = ps.GetParticles(_particles, n);
            for (int k = 0; k < n; k++) _particles[k].position += delta;
            ps.SetParticles(_particles, n);
        }

        WorldOrigin += delta;
        ShiftCount++;
        OnOriginShifted?.Invoke(delta);
    }

    void EnsurePoints(int n)
    {
        if (_points.Length < n) _points = new Vector3[Mathf.NextPowerOfTwo(n)];
    }
}
