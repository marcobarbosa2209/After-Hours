using UnityEngine;

public class FlashlightController : MonoBehaviour
{
    public Light flashlight;
    public GameObject flashlightObject;
    private bool isOn = false;
    private Camera playerCamera;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip toggleSound;

    private AudioSource audioSource;

    void Awake()
    {
        playerCamera = GetComponentInParent<AfterHours.FPController>()
            ?.GetComponentInChildren<Camera>();
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (flashlight == null)
            flashlight = GetComponentInChildren<Light>();

        // Try to get AudioSource from the player (parent)
        audioSource = GetComponentInParent<AudioSource>();
        if (audioSource == null)
        {
            // Fallback: try to get it from the same object or add one if missing (though ideally it should be on the player)
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
        }

        DisableFlashlight();
    }

    public void EnableFlashlight()
    {
        if (flashlight != null)
        {
            if (playerCamera != null && flashlight.transform.parent != playerCamera.transform)
            {
                flashlight.transform.SetParent(playerCamera.transform);
                flashlight.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            flashlight.enabled = isOn;
            flashlightObject.SetActive(isOn);
        }
    }

    public void DisableFlashlight()
    {
        if (flashlight != null)
        {
            flashlight.enabled = false;
            flashlightObject.SetActive(false);
            isOn = false;
        }
    }

    public void ToggleFlashlight()
    {
        if (flashlight == null)
        {
            Debug.LogWarning("[FlashlightController] Lanterna não atribuída ou não encontrada.");
            return;
        }

        isOn = !isOn;
        flashlight.enabled = isOn;
        flashlightObject.SetActive(isOn);

        if (isOn && audioSource != null && toggleSound != null)
        {
            audioSource.PlayOneShot(toggleSound);
        }

        Debug.Log($"[FlashlightController] Lanterna toggled: {isOn}");
    }
}
