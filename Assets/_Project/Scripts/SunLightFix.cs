using UnityEngine;

public class SunLightFix : MonoBehaviour
{
    public Transform sunTransform;
    public Transform playerShip;

    void Update()
    {
       
        if (sunTransform != null && playerShip != null)
        {
            Vector3 directionFromSunToPlayer = playerShip.position - sunTransform.position;
            transform.rotation = Quaternion.LookRotation(directionFromSunToPlayer);
        }
    }
}