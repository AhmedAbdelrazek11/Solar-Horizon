using UnityEngine;

/// <summary>
/// Keeps radial Sun lighting globals and the ship-tracking Directional Light aligned with the Sun's
/// current world position (including after FloatingOrigin shifts). Runs after FloatingOrigin (10000).
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(10001)]
public class SunLightFix : MonoBehaviour
{
    public Transform sunTransform;
    public Transform playerShip;
    public Transform saturnTransform;

    static readonly int SunWorldPosId = Shader.PropertyToID("_SunWorldPosition");
    static readonly int SaturnBodySphereId = Shader.PropertyToID("_SaturnBodySphere");

    void OnEnable()
    {
        if (Application.isPlaying)
            FloatingOrigin.OnOriginShifted += HandleOriginShift;

        ResolveReferences();
        SyncLighting();
    }

    void OnDisable()
    {
        if (Application.isPlaying)
            FloatingOrigin.OnOriginShifted -= HandleOriginShift;
    }

    void Update()
    {
        SyncLighting();
    }

    void LateUpdate()
    {
        SyncLighting();
    }

    void HandleOriginShift(Vector3 _)
    {
        SyncLighting();
    }

    void ResolveReferences()
    {
        if (sunTransform == null)
        {
            var sunGo = GameObject.Find("Sun Sphere");
            if (sunGo != null) sunTransform = sunGo.transform;
        }
        if (saturnTransform == null)
        {
            var satGo = GameObject.Find("Saturn");
            if (satGo != null) saturnTransform = satGo.transform;
        }
        if (playerShip == null)
        {
            var ship = FindFirstObjectByType<SpaceShipControl>();
            if (ship != null) playerShip = ship.transform;
        }
    }

    public void SyncLighting()
    {
        ResolveReferences();

        Vector3 sunPos = sunTransform != null ? sunTransform.position : FloatingOrigin.WorldOrigin;
        Shader.SetGlobalVector(SunWorldPosId, new Vector4(sunPos.x, sunPos.y, sunPos.z, 1f));

        if (saturnTransform != null)
        {
            Vector3 satPos = saturnTransform.position;
            float satRadius = Mathf.Abs(saturnTransform.lossyScale.x);
            Shader.SetGlobalVector(SaturnBodySphereId, new Vector4(satPos.x, satPos.y, satPos.z, satRadius));
        }

        if (sunTransform != null && playerShip != null)
        {
            Vector3 directionFromSunToPlayer = playerShip.position - sunTransform.position;
            if (directionFromSunToPlayer.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(directionFromSunToPlayer);
        }
    }
}
