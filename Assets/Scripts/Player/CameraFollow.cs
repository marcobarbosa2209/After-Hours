using AfterHours;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public FPController fpController; // Reference to FPController
    public Transform target;          // Player root (CharacterController)
    public float followSpeed = 10f;   // Smooth follow speed

    private float eyeHeight;          // Current camera height

    void Start()
    {
        if (fpController == null)
        {
            Debug.LogError("CameraFollow: FPController not assigned!");
        }

        // Initialize eye height based on stance
        if (fpController != null)
        {
            if (fpController.Proning) eyeHeight = fpController.CameraProneLocalY;
            else if (fpController.Crouching) eyeHeight = fpController.CameraCrouchLocalY;
            else eyeHeight = fpController.CameraStandingLocalY;
        }
    }

    void LateUpdate()
    {
        if (target == null || fpController == null) return;

        // Update eye height based on stance every frame
        if (fpController.Proning) eyeHeight = fpController.CameraProneLocalY;
        else if (fpController.Crouching) eyeHeight = fpController.CameraCrouchLocalY;
        else eyeHeight = fpController.CameraStandingLocalY;

        // Follow player root position with smooth interpolation
        Vector3 desiredPosition = target.position + Vector3.up * eyeHeight;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);

        // Follow yaw rotation only
        transform.rotation = Quaternion.Euler(0, target.eulerAngles.y, 0);
    }

    // Optional: manually update height if needed
    public void UpdateEyeHeight(float newHeight)
    {
        eyeHeight = newHeight;
    }
}
