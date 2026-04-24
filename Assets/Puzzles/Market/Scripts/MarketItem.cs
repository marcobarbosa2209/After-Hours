using System.Collections;
using AfterHours;
using UnityEngine;

public class MarketItem : MonoBehaviour, IHoldable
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

    private Coroutine highlightCoroutine;

    void Awake()
    {
        if (playerCamera == null)
        {
            if (InputHandler.instance != null && InputHandler.instance.playerCamera != null)
                playerCamera = InputHandler.instance.playerCamera;

            if (playerCamera == null)
                playerCamera = Camera.main;
        }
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

            if (currentHighlightedObject == null && currentHighlightGameObject != null)
            {
                currentHighlightedObject.ShowToolHighlight(false);
                currentHighlightedObject = null;
                currentHighlightGameObject = null;
            }

            yield return new WaitForSeconds(0.1f);
        }
    }

    void CheckForInteractable()
    {
        if (playerCamera == null)
        {
            if (InputHandler.instance != null && InputHandler.instance.playerCamera != null)
                playerCamera = InputHandler.instance.playerCamera;

            if (playerCamera == null)
                playerCamera = Camera.main;

            if (playerCamera == null)
                return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Debug.Log("[MARKET ITEM] Checking for interactable...");
        Debug.Log(
            $"[MARKET ITEM] LayerMask value: {interactLayerMask.value}, Distance: {interactDistance}"
        );

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;
            Debug.Log($"[MARKET ITEM] Hit object: {hitObject.name}");

            if (hitObject.CompareTag(interactTag))
            {
                Debug.Log($"[MARKET ITEM] Object has interactable tag: {interactTag}");
                IInteractable interactible = hitObject.GetComponent<IInteractable>();
                Debug.Log($"[MARKET ITEM] Interactable component: {interactible}");
                if (interactible != null)
                {
                    Debug.Log("[MARKET ITEM] Interactable found, highlighting.");
                    if (currentHighlightedObject != interactible)
                    {
                        Debug.Log("[MARKET ITEM] New interactable, updating highlight.");
                        if (currentHighlightedObject != null)
                        {
                            currentHighlightedObject.ShowToolHighlight(false);
                            Debug.Log("[MARKET ITEM] Removing highlight from previous object.");
                        }

                        currentHighlightedObject = interactible;
                        currentHighlightGameObject = hitObject;
                        currentHighlightedObject.ShowToolHighlight(true);
                    }
                    return;
                }
            }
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
    }

    public void OnUnequip() { }

    public void Use()
    {
        CheckForInteractable();

        if (currentHighlightedObject == null)
            return;

        Item item = ownerInventory.inventory.TryGetValue(inventoryId, out item) ? item : null;

        currentHighlightedObject.OnToolUse(item);
        currentHighlightedObject.ShowToolHighlight(false);
        currentHighlightedObject = null;
        currentHighlightGameObject = null;

        ownerInventory?.ConsumeItem(inventoryId);
        ownerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);

        StopCoroutine(highlightCoroutine);
    }
}
