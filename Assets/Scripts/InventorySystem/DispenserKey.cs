using System.Collections;
using AfterHours;
using UnityEngine;

public class DispenserKey : MonoBehaviour, IHoldable
{
    [SerializeField]
    private float interactDistance = 3f;

    [SerializeField]
    private LayerMask interactLayerMask;

    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private string interactTag = "Interactable";

    private IInteractable currentHighlightedObject;
    private GameObject currentHighlightGameObject;

    string inventoryId;
    Inventory ownerInventory;
    PlayerHand ownerHand;
    GameObject ownerObject;
    Item item;

    private Coroutine highlightCoroutine;

    void Awake()
    {
        // Camera will be set in OnEquip
    }

    void Start()
    {
        highlightCoroutine = StartCoroutine(HighlightCoroutine());
    }

    IEnumerator HighlightCoroutine()
    {
        while (true)
        {
            CheckForInteractable();
            yield return new WaitForSeconds(0.1f);
        }
    }

    void CheckForInteractable()
    {
        if (playerCamera == null)
        {
            if (ownerObject != null)
                playerCamera = ownerObject.GetComponentInChildren<Camera>();

            if (
                playerCamera == null
                && InputHandler.instance != null
                && InputHandler.instance.playerController != null
            )
                playerCamera =
                    InputHandler.instance.playerController.GetComponentInChildren<Camera>();

            if (playerCamera == null)
                playerCamera = Camera.main;

            if (playerCamera == null)
                return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;
            IInteractable interactible = hitObject.GetComponent<IInteractable>();

            // Check tag OR component existence (more robust)
            if (
                interactible != null
                && (
                    hitObject.CompareTag(interactTag)
                    || hitObject.GetComponent<IInteractable>() != null
                )
            )
            {
                if (currentHighlightedObject != interactible)
                {
                    if (currentHighlightedObject != null)
                        currentHighlightedObject.ShowToolHighlight(false);

                    currentHighlightedObject = interactible;
                    currentHighlightGameObject = hitObject;
                    currentHighlightedObject.ShowToolHighlight(true);
                }
                return;
            }
        }

        // Nothing found, clear highlight
        if (currentHighlightedObject != null)
        {
            currentHighlightedObject.ShowToolHighlight(false);
            currentHighlightedObject = null;
            currentHighlightGameObject = null;
        }
    }

    public void OnEquip(
        Item item,
        string inventoryId,
        GameObject owner,
        Inventory ownerInventory,
        PlayerHand hand
    )
    {
        this.inventoryId = inventoryId;
        this.ownerInventory = ownerInventory;
        this.ownerHand = hand;
        ownerObject = owner;
        this.item = item;

        if (ownerObject != null)
        {
            playerCamera = ownerObject.GetComponentInChildren<Camera>();
            UIDebugManager.instance?.Log(
                $"[DispenserKey] OnEquip: Owner found. Camera: {playerCamera?.name}"
            );
        }
        else
        {
            UIDebugManager.instance?.Log($"[DispenserKey] OnEquip: Owner is NULL!");
        }
    }

    public void OnUnequip() { }

    public void Use()
    {
        CheckForInteractable();

        if (currentHighlightedObject == null)
        {
            UIDebugManager.instance?.Log(
                $"[DispenserKey] Use: No highlighted object found. Raycast failed?"
            );
            return;
        }

        UIDebugManager.instance?.Log(
            $"[DispenserKey] Use: interacting with {currentHighlightGameObject?.name}"
        );
        bool consume = currentHighlightedObject.OnToolUse(item);
        currentHighlightedObject.ShowToolHighlight(false);
        currentHighlightedObject = null;
        currentHighlightGameObject = null;

        if (consume)
        {
            UIDebugManager.instance?.Log($"[DispenserKey] Use: Item consumed.");
            ownerInventory?.ConsumeItem(inventoryId);
            ownerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);
        }
        else
        {
            UIDebugManager.instance?.Log(
                $"[DispenserKey] Use: Interaction returned false (not consumed)."
            );
        }

        StopCoroutine(highlightCoroutine);
    }
}
