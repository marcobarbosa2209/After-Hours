using UnityEngine;

public class InteractiveButton : MonoBehaviour
{
    public GameObject floatingIconInstance;
    public Camera playerCamera;

    public bool rotateXAxis = true;
    public bool rotateYAxis = true;
    public bool rotateZAxis = true;

    private void Update()
    {
        // rotate towards camera
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (floatingIconInstance != null && playerCamera != null)
        {
            // only rotate on selected axes
            Vector3 direction =
                floatingIconInstance.transform.position - playerCamera.transform.position;
            Vector3 eulerAngles = Quaternion.LookRotation(direction).eulerAngles;
            Vector3 currentEulerAngles = floatingIconInstance.transform.rotation.eulerAngles;
            floatingIconInstance.transform.rotation = Quaternion.Euler(
                rotateXAxis ? eulerAngles.x : currentEulerAngles.x,
                rotateYAxis ? eulerAngles.y : currentEulerAngles.y,
                rotateZAxis ? eulerAngles.z : currentEulerAngles.z
            );

            floatingIconInstance.transform.localScale = new Vector3(0.025f, 0.025f, 0.025f);
        }
    }
}
