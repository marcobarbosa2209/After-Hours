using UnityEngine;

[RequireComponent(typeof(Light))]
[RequireComponent(typeof(Animator))]
public class MinigameLight : MonoBehaviour
{
    public Light light;

    [SerializeField]
    private Animator animator;

    [SerializeField]
    private AnimationClip turnOnAnimation;

    void Start()
    {
        if (light == null)
            light = GetComponent<Light>();

        if (animator == null)
            animator = GetComponent<Animator>();
    }

    public void TurnOn()
    {
        Debug.Log("TurnOn");
        animator.SetTrigger("TurnOn");
    }

    public void TurnOff()
    {
        Debug.Log("TurnOff");
        animator.SetTrigger("TurnOff");
    }
}
