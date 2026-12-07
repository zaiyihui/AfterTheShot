using UnityEngine;

public class Crosshair : MonoBehaviour
{
    private void Update()
    {
        transform.position = Input.mousePosition;
    }
}
