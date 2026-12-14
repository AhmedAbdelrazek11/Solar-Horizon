using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents an explorable planet in the Solar System.
/// Replaces the legacy PlanetInfo polling script with clean static registry and events.
/// </summary>
public class PlanetTarget : MonoBehaviour
{
    public static readonly List<PlanetTarget> All = new List<PlanetTarget>();
    public static event Action<PlanetTarget> OnPlanetScanned;

    [Header("Data")]
    public PlanetData data;

    [Header("Zone Radii (world units)")]
    public float visualRadius = 24f;
    public float approachRadius = 135f;
    public float orbitRadius = 105f;

    public bool IsScanned { get; private set; }
    public string PlanetName => data != null && !string.IsNullOrEmpty(data.planetName) ? data.planetName : gameObject.name;

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public static PlanetTarget FindByName(string targetName)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (All[i] != null && string.Equals(All[i].PlanetName, targetName, StringComparison.OrdinalIgnoreCase))
                return All[i];
        }
        return null;
    }

    public void MarkScanned(bool silent = false)
    {
        if (IsScanned) return;
        IsScanned = true;
        if (!silent) OnPlanetScanned?.Invoke(this);
    }

    public void ResetScan()
    {
        IsScanned = false;
    }
}
