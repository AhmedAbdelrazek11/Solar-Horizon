using UnityEngine;

public class OrbitSun : MonoBehaviour
{
    public float orbitSpeed = 1f;
    void Update()
    {
        transform.Rotate(Vector3.up * orbitSpeed * Time.deltaTime, Space.World);
    }
}