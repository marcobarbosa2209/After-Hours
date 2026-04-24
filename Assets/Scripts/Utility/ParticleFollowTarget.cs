using UnityEngine;

public class ParticleFollowTarget : MonoBehaviour
{
    [Tooltip("The target Transform to follow.")]
    public Transform target;

    [Tooltip("Offset from the target position.")]
    public Vector3 offset = Vector3.zero;

    [Tooltip("If true, destroys this object when the target is null or destroyed.")]
    public bool destroyWithTarget = true;

    [Tooltip(
        "If true, unparents the object on Start. Useful if you want to spawn it as a child but have it move independently."
    )]
    public bool unparentOnStart = false;

    private void Start()
    {
        // If no target is assigned, default to the parent (before unparenting)
        if (target == null && transform.parent != null)
        {
            target = transform.parent;
        }

        if (unparentOnStart)
        {
            transform.SetParent(null);
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            if (destroyWithTarget)
            {
                Destroy(gameObject);
            }
            return;
        }

        transform.position = target.position + offset;
    }
}
