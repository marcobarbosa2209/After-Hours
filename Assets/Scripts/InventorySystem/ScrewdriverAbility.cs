using UnityEngine;

public interface ITechShopVent
{
    void OnScrewdriverUse(GameObject user);
    void ShowScrewdriverHighlight(bool show);
}

public class ScrewdriverAbility : MonoBehaviour
{
    [SerializeField]
    private float interactDistance = 5f;

    [SerializeField]
    private LayerMask interactLayerMask;

    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private string interactTag = "TechShopVent";

    private ITechShopVent currentHighlightedObject;
    private GameObject currentHighlightGameObject;

    void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = GetComponentInParent<AfterHours.FPController>()
                ?.GetComponentInChildren<Camera>();
            if (playerCamera == null)
                playerCamera = Camera.main;
        }
    }

    void Update()
    {
        CheckForInteractable();
    }

    public void DisableScrewdriver()
    {
        if (currentHighlightedObject != null)
        {
            currentHighlightedObject.ShowScrewdriverHighlight(false);
            currentHighlightedObject = null;
            currentHighlightGameObject = null;
        }
    }

    public void UseScrewdriver()
    {
        if (currentHighlightedObject != null)
        {
            currentHighlightedObject.OnScrewdriverUse(this.gameObject);
            Debug.Log(
                $"[ScrewdriverAbility] Usou a chave de fendas em {currentHighlightGameObject.name}"
            );
        }
        else
        {
            Debug.Log("[ScrewdriverAbility] Nenhuma superfície interagível à vista.");
        }
    }

    private void CheckForInteractable()
    {
        if (GetComponent<PlayerAbilityManager>().HasAbility("Screwdriver") == false)
        {
            // Debug.Log("[ScrewdriverAbility] Player does not have Screwdriver ability.");
            return;
        }

        ITechShopVent newHighlightedObject = null;
        GameObject newHighlightGameObject = null;

        if (playerCamera == null)
            return;

        // Debug.Log("[ScrewdriverAbility] Checking for interactable...");

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, interactDistance, interactLayerMask))
        {
            if (hit.collider.CompareTag(interactTag))
            {
                newHighlightGameObject = hit.collider.gameObject;
                newHighlightedObject = hit.collider.GetComponent<ITechShopVent>();
                if (newHighlightedObject == null)
                {
                    newHighlightedObject = hit.collider.GetComponentInParent<ITechShopVent>();
                    if (newHighlightedObject != null)
                        newHighlightGameObject = ((MonoBehaviour)newHighlightedObject).gameObject;
                }
            }
        }

        // Debug.Log(
        //     "[ScrewdriverAbility] Interactable found: "
        //         + (newHighlightGameObject != null ? newHighlightGameObject.name : "None")
        // );

        if (currentHighlightGameObject != newHighlightGameObject)
        {
            // Debug.Log("[ScrewdriverAbility] Highlighted object changed.");

            // Disable highlight on the OLD object
            // if (currentHighlightedObject != null)
            // {
            //     currentHighlightedObject.ShowScrewdriverHighlight(false);
            // }

            // Update references
            currentHighlightedObject = newHighlightedObject;
            currentHighlightGameObject = newHighlightGameObject;

            // Enable highlight on the NEW object
            // if (currentHighlightedObject != null)
            // {
            //     currentHighlightedObject.ShowScrewdriverHighlight(true);
            // }
        }
    }
}
