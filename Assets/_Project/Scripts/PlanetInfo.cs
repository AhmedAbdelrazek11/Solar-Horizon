using UnityEngine;

/// <summary>LEGACY: replaced by PlanetTarget + PlanetScanner. Not used in SolarSystem.unity.</summary>
[System.Obsolete("Legacy planet trigger. Use PlanetTarget on the planet and PlanetScanner on the ship instead.")]
public class PlanetInfo : MonoBehaviour
{
    [Header("Planet Data")]
    public PlanetData myPlanetData;

    [Header("Vision Settings")]
    public float lookAngleThreshold = 45f;

    private bool isPlayerInRange = false;
    private bool isUIShowing = false;
    private Transform playerTransform;

    void Update()
    {
        if (!isPlayerInRange || playerTransform == null) return;

        Vector3 directionToPlanet = (transform.position - playerTransform.position).normalized;
        float angle = Vector3.Angle(playerTransform.forward, directionToPlanet);

        if (angle <= lookAngleThreshold)
        {
            if (!isUIShowing)
            {
                isUIShowing = true;
                UIManager.Instance.ShowPlanetInfo(myPlanetData);
            }

            if (Input.GetKeyDown(KeyCode.I))
            {
                UIManager.Instance.OpenPlanetDetails(myPlanetData);
            }
        }
        else if (angle > lookAngleThreshold && isUIShowing)
        {
            isUIShowing = false;
            UIManager.Instance.HidePlanetInfo();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            playerTransform = other.transform;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (isUIShowing)
            {
                isUIShowing = false;
                UIManager.Instance.HidePlanetInfo();
            }
        }
    }
}