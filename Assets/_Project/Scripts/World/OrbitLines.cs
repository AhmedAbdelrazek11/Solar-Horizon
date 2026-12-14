using UnityEngine;

/// <summary>
/// Draws a faint orbit ring for every <see cref="OrbitBody"/> in the scene. Toggle with O.
/// Line width grows with camera distance so rings stay readable from anywhere.
/// </summary>
public class OrbitLines : MonoBehaviour
{
    public Material lineMaterial;
    public int segments = 256;
    [Tooltip("Line width as a fraction of the camera's distance to the ring.")]
    public float widthPerDistance = 0.0012f;
    public float minWidth = 0.25f;
    public bool visible = true;

    LineRenderer[] _lines;
    OrbitBody[] _bodies;

    void Start()
    {
        _bodies = FindObjectsByType<OrbitBody>(FindObjectsSortMode.None);
        _lines = new LineRenderer[_bodies.Length];
        for (int i = 0; i < _bodies.Length; i++)
        {
            var go = new GameObject("Orbit_" + _bodies[i].name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = segments;
            lr.sharedMaterial = lineMaterial;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.startColor = lr.endColor = _bodies[i].orbitColor;
            lr.numCapVertices = 0;
            for (int s = 0; s < segments; s++)
                lr.SetPosition(s, _bodies[i].PositionAt(360f * s / segments));
            _lines[i] = lr;
        }
        SetVisible(visible);
    }

    void Update()
    {
        if (GameInput.Pressed(GameInput.ToggleOrbits)) SetVisible(!visible);
        if (!visible) return;

        var cam = Camera.main;
        if (!cam) return;
        Vector3 cp = cam.transform.position;
        for (int i = 0; i < _lines.Length; i++)
        {
            // Distance from camera to the nearest point of the ring (ring lies roughly on the XZ plane).
            Vector3 c = _bodies[i].Center;
            Vector3 flat = new Vector3(cp.x - c.x, 0f, cp.z - c.z);
            float radial = Mathf.Abs(flat.magnitude - _bodies[i].radius);
            float dist = Mathf.Sqrt(radial * radial + (cp.y - c.y) * (cp.y - c.y));
            _lines[i].widthMultiplier = Mathf.Max(minWidth, dist * widthPerDistance);
        }
    }

    public void SetVisible(bool on)
    {
        visible = on;
        if (_lines == null) return;
        foreach (var l in _lines) if (l) l.enabled = on;
    }
}
