using AfterHours;
using UnityEngine;

public class HallucinationTrigger : MonoBehaviour
{
    [SerializeField]
    bool isOneTimeTrigger = false;

    void OnTriggerEnter(Collider other)
    {
        // Check if the object entering is the Player
        if (other.CompareTag("Player"))
        {
            Debug.Log(
                $"[DEBUGGING HALLUCINATION] [HallucinationTrigger.cs] Player entered trigger. Applying damage."
            );
            SanityManager sm = InputHandler.instance.playerController.GetComponent<SanityManager>();
            sm.sanityCounter = 100;
            sm.Dmgtaken(85);
        }
    }
}
