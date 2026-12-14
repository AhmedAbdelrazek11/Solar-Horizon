using UnityEngine;

/// <summary>
/// Moves a body on a circular orbit around a center (the Sun by default).
/// Objects in <see cref="followers"/> (e.g. Saturn's ring) keep their offset and travel along.
/// </summary>
[DisallowMultipleComponent]
public class OrbitBody : MonoBehaviour
{
    [Tooltip("Orbit center. Leave empty to orbit the world origin (the Sun).")]
    public Transform center;
    public float radius = 1000f;
    [Tooltip("Current angle on the orbit, in degrees.")]
    public float angle;
    [Tooltip("Orbit speed in degrees per second.")]
    public float degreesPerSecond = 0.8f;
    [Tooltip("Tilt of the orbital plane, in degrees.")]
    public float inclination;
    public Color orbitColor = new Color(0.55f, 0.7f, 1f, 0.35f);
    public Transform[] followers;

    Vector3[] _followerOffsets;

    // Without an explicit center, orbit the true world origin (the Sun), which moves under a FloatingOrigin shift.
    public Vector3 Center => center ? center.position : FloatingOrigin.WorldOrigin;

    void Awake()
    {
        if (followers == null) return;
        _followerOffsets = new Vector3[followers.Length];
        for (int i = 0; i < followers.Length; i++)
            if (followers[i]) _followerOffsets[i] = followers[i].position - transform.position;
    }

    void Update()
    {
        angle = Mathf.Repeat(angle + degreesPerSecond * Time.deltaTime, 360f);
        Place();
    }

    public Vector3 PositionAt(float deg)
    {
        Vector3 flat = Quaternion.Euler(0f, deg, 0f) * Vector3.right * radius;
        return Center + Quaternion.Euler(inclination, 0f, 0f) * flat;
    }

    public void Place()
    {
        transform.position = PositionAt(angle);
        if (followers == null || _followerOffsets == null) return;
        for (int i = 0; i < followers.Length; i++)
            if (followers[i]) followers[i].position = transform.position + _followerOffsets[i];
    }

    /// <summary>Editor helper: snap to the current angle and remember follower offsets.</summary>
    public void InitializeFromCurrentPosition()
    {
        Vector3 d = transform.position - Center;
        radius = new Vector2(d.x, d.z).magnitude;
        angle = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
    }
}
