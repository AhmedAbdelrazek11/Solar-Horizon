using UnityEngine;

public class RotateSelf : MonoBehaviour
{

    public float rotationSpeed = 12f;

    void Update()
    {

        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.Self);
    }
}
