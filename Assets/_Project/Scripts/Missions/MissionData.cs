using UnityEngine;

public enum MissionType
{
    ReachPlanet,
    ScanPlanets,
    OrbitHold,
    DistressBeacon,
    SequenceTour
}

[CreateAssetMenu(fileName = "New Mission", menuName = "Space Game/Mission Data")]
public class MissionData : ScriptableObject
{
    public string missionId;
    public string title;
    [TextArea(2, 5)]
    public string briefing;
    public MissionType type;
    public string[] targetNames;
    public float holdDuration = 8f;
    [TextArea(2, 4)]
    public string completionFact;
}
