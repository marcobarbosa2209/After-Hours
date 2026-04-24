using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class ProximitySoundSource : MonoBehaviour
{
    private SphereCollider triggerCollider;

    void Start()
    {
        triggerCollider = GetComponent<SphereCollider>();
        triggerCollider.isTrigger = true;

        if (triggerCollider.radius <= 0f)
        {
            Debug.LogWarning(
                "[ProximityVoiceController] SphereCollider radius is zero or negative. Setting to default value of 5."
            );
            triggerCollider.radius = 5f;
        }

        GetComponent<AudioSource>().volume = 0f;
    }

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        AudioSource audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            Debug.LogWarning("[ProximityVoiceController] AudioSource not found.");
            return;
        }

        double distance = Vector3.Distance(other.transform.position, transform.position);

        float maxRadius = 15f;
        if (triggerCollider is SphereCollider)
        {
            maxRadius = triggerCollider.radius * transform.localScale.x;
        }

        float volume;

        float minDistance = 1f;
        if (distance <= minDistance)
        {
            volume = 1f;
        }
        else if (distance >= maxRadius)
        {
            volume = 0f;
        }
        else
        {
            float normalizedDistance = (float)(distance - minDistance) / (maxRadius - minDistance);

            volume = 1f - (normalizedDistance * normalizedDistance);
        }

        audioSource.volume = Mathf.Clamp01(volume);
    }
}
