using Photon.Pun;
using UnityEngine;
using UnityEngine.UIElements;

public class SanityManager : MonoBehaviour
{
    [SerializeField]
    private UIDocument _uiDocument;
    private VisualElement _mask;
    public float sanityCounter = 100f;

    private float timeElapsed = 0f;

    [SerializeField]
    private float sanityDrainInterval = 120f;

    [SerializeField]
    private float sanityDrainAmount = 5f;

    void Start()
    {
        if (_uiDocument == null)
        {
            _uiDocument = GameObject.Find("SanityBar").GetComponent<UIDocument>();
            if (_uiDocument == null)
            {
                Debug.LogError("[SanityManager] UIDocument is null!");
            }
        }

        if (_uiDocument != null)
        {
            var root = _uiDocument.rootVisualElement;
            _mask = root.Q<VisualElement>("SB-Mask");
        }
        else
        {
            Debug.LogError("[SanityManager] UIDocument is null!");
        }
    }

    void Update()
    {
        timeElapsed += Time.deltaTime;

        if (timeElapsed >= sanityDrainInterval)
        {
            DrainSanityOverTime();
            timeElapsed = 0f;
        }

        if (_mask != null)
        {
            _mask.style.width = Length.Percent(sanityCounter);
        }
        else
        {
            Debug.LogError("[SanityManager] Mask is null!");
        }
    }

    void DrainSanityOverTime()
    {
        sanityCounter -= sanityDrainAmount;
        sanityCounter = Mathf.Clamp(sanityCounter, 0, 100);

        CheckSanityThresholds();

        Debug.Log(
            $"[SanityManager] Time-based sanity drain: -{sanityDrainAmount}, current sanity: {sanityCounter}"
        );
    }

    public void Dmgtaken(float dmg)
    {
        sanityCounter -= dmg;
        sanityCounter = Mathf.Clamp(sanityCounter, 0, 100);

        CheckSanityThresholds();

        Debug.Log($"[SanityManager] Dmg taken: {dmg}, current sanity: {sanityCounter}");
    }

    public void HealingItem(float healing)
    {
        float oldSanity = sanityCounter;
        sanityCounter += healing;
        sanityCounter = Mathf.Clamp(sanityCounter, 0, 100);

        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [SanityManager.cs] HealingItem called. Healing: {healing}, Old Sanity: {oldSanity}, New Sanity: {sanityCounter}"
        );

        // Check if we need to stop effects
        if (HallucinationManager.instance != null)
        {
            // If we healed above the lowest threshold (15), stop all effects
            if (sanityCounter > 15)
            {
                Debug.Log(
                    $"[DEBUGGING HALLUCINATION] [SanityManager.cs] Sanity ({sanityCounter}) > 15. Calling StopEffects."
                );
                HallucinationManager.instance.StopEffects();
            }
            else
            {
                Debug.Log(
                    $"[DEBUGGING HALLUCINATION] [SanityManager.cs] Sanity ({sanityCounter}) <= 15. NOT calling StopEffects. Checking thresholds instead."
                );
                CheckSanityThresholds();
            }
        }

        Debug.Log($"[DEBUGGING HALLUCINATION] [SanityManager.cs] HealingItem finished.");
    }

    private void CheckSanityThresholds()
    {
        if (HallucinationManager.instance == null)
            return;

        Debug.Log(
            $"[DEBUGGING HALLUCINATION] [SanityManager.cs] CheckSanityThresholds called. Current Sanity: {sanityCounter}"
        );

        if (sanityCounter <= 0)
        {
            Debug.Log(
                $"[DEBUGGING HALLUCINATION] [SanityManager.cs] Sanity <= 0. Triggering StartDeadSanityEffect."
            );
            HallucinationManager.instance.StartDeadSanityEffect();
        }
        else if (sanityCounter <= 5)
        {
            Debug.Log(
                $"[DEBUGGING HALLUCINATION] [SanityManager.cs] Sanity <= 5. Triggering StartVeryLowSanityEffect."
            );
            HallucinationManager.instance.StartVeryLowSanityEffect();
        }
        else if (sanityCounter <= 15)
        {
            Debug.Log(
                $"[DEBUGGING HALLUCINATION] [SanityManager.cs] Sanity <= 15. Triggering StartLowSanityEffect."
            );
            HallucinationManager.instance.StartLowSanityEffect();
        }
        else
        {
            Debug.Log(
                $"[DEBUGGING HALLUCINATION] [SanityManager.cs] Sanity > 15. No threshold met."
            );
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.name == "DeathDebugCollider")
        {
            PhotonView myPV = GetComponent<PhotonView>();

            if (!myPV.IsMine)
                return;

            Debug.Log(
                $"[SanityManager] Player {myPV.OwnerActorNr} entrou em DeathDebugCollider - A chamar RPC"
            );

            PhotonView deathManagerPV = DeathManager.instance.GetComponent<PhotonView>();
            deathManagerPV.RPC("RPC_KillPlayer", RpcTarget.All, myPV.OwnerActorNr);
        }
    }
}
