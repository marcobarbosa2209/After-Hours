using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public enum FoodCourtCharacter
{
    Yelena,
    Joel,
    Williams,
    Jane,
}

public class FoodTrayInteractable : MonoBehaviour, IInteractable
{
    [Header("Character Assignment")]
    [Tooltip("Which character does this food tray belong to?")]
    public FoodCourtCharacter assignedCharacter;

    [Header("Required Item")]
    [Tooltip("The correct item that should be placed on this tray")]
    public Item requiredItem;

    [Header("Valid Items")]
    [Tooltip("The list of valid items that can be placed on this tray")]
    public List<Item> validItems;

    [Header("Spawn Settings")]
    [Tooltip("Where the food item prefab will be spawned when placed")]
    public Transform itemSpawnPosition;

    [Header("State")]
    [SerializeField]
    public bool hasCorrectItem = false;

    [SerializeField]
    public GameObject spawnedItemPrefab;

    [SerializeField]
    public ItemPickupable spawnedItemPickupable; // Track the pickupable component

    public event Action<Item, bool> OnItemPlaced;

    private Renderer[] renderers;
    private PhotonView photonView;

    void Awake()
    {
        photonView = GetComponent<PhotonView>();
        if (photonView == null)
        {
            photonView = gameObject.AddComponent<PhotonView>();
        }

        renderers = GetComponentsInChildren<Renderer>();
    }

    public void TryPlaceItem(
        Item itemToPlace,
        string inventoryId,
        Inventory playerInventory,
        PlayerHand playerHand
    )
    {
        if (itemToPlace == null)
        {
            Debug.LogWarning($"[FOODTRAY] {assignedCharacter}: TryPlaceItem called with null item");
            return;
        }

        if (spawnedItemPrefab != null)
        {
            Debug.Log($"[FOODTRAY] {assignedCharacter}: Already has an item placed");
            return;
        }

        bool isValidPlacement = validItems.Contains(itemToPlace);
        if (!isValidPlacement)
        {
            Debug.LogWarning(
                $"[FOODTRAY] {assignedCharacter}: Item '{itemToPlace.name}' is not a valid item for this tray."
            );
            return;
        }

        bool isCorrectItem = itemToPlace == requiredItem;

        Debug.Log(
            $"[FOODTRAY] {assignedCharacter}: Player placing '{itemToPlace.name}'. Correct? {isCorrectItem}"
        );

        // Consume the item from player's inventory FIRST
        if (playerInventory != null && !string.IsNullOrEmpty(inventoryId))
        {
            playerInventory.ConsumeItem(inventoryId);
            playerHand?.ForceUnequipAndRemoveFromInventory(inventoryId);
            Debug.Log($"[FOODTRAY] {assignedCharacter}: Consumed item from player inventory");
        }

        // Then spawn the item on the tray via RPC
        photonView.RPC("RPC_PlaceItem", RpcTarget.AllBuffered, itemToPlace.name, isCorrectItem);
    }

    [PunRPC]
    void RPC_PlaceItem(string itemName, bool isCorrect)
    {
        Item item = Item.FindItem(itemName);
        if (item == null)
        {
            Debug.LogError($"[FOODTRAY] {assignedCharacter}: Could not find item '{itemName}'");
            return;
        }

        // Instantiate the prefab directly (it already has ItemPickupable component)
        if (itemSpawnPosition != null && item.prefab != null)
        {
            Quaternion rotation =
                item.name == "Plate" ? Quaternion.Euler(0, 0, 0) : itemSpawnPosition.rotation;

            spawnedItemPrefab = Instantiate(item.prefab, itemSpawnPosition.position, rotation);
            spawnedItemPrefab.name = $"{item.name}_OnTray"; // Rename to avoid "(Clone)" suffix

            // Get the ItemPickupable component from the prefab
            spawnedItemPickupable = spawnedItemPrefab.GetComponent<ItemPickupable>();

            if (spawnedItemPickupable == null)
            {
                Debug.LogError(
                    $"[FOODTRAY] {assignedCharacter}: Prefab for '{item.name}' doesn't have ItemPickupable component!"
                );
                Destroy(spawnedItemPrefab);
                return;
            }

            // Subscribe to pickup event - when picked up, it will clear the tray state
            spawnedItemPickupable.onPickUp += OnItemPickedUpFromTray;

            Debug.Log(
                $"[FOODTRAY] {assignedCharacter}: Spawned pickupable item '{item.name}' directly from prefab"
            );
        }

        hasCorrectItem = isCorrect;

        // Invoke event for minigame
        OnItemPlaced?.Invoke(item, isCorrect);

        Debug.Log($"[FOODTRAY] {assignedCharacter}: Item placed. Correct? {isCorrect}");

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            interactive.enabled = false;
        }
    }

    void OnItemPickedUpFromTray()
    {
        Debug.Log($"[FOODTRAY] {assignedCharacter}: Item was picked up from tray, clearing state");

        // Unsubscribe from event first
        if (spawnedItemPickupable != null)
        {
            spawnedItemPickupable.onPickUp -= OnItemPickedUpFromTray;
        }

        // Network sync the state change to all clients
        if (photonView != null)
        {
            photonView.RPC("RPC_ClearTrayState", RpcTarget.AllBuffered);
        }
        else
        {
            // Fallback for non-networked testing
            hasCorrectItem = false;
        }

        Debug.Log($"[FOODTRAY] {assignedCharacter}: Tray cleared and ready for new item");
    }

    [PunRPC]
    public void RPC_ClearTrayState()
    {
        Destroy(spawnedItemPrefab);
        Destroy(spawnedItemPickupable);

        hasCorrectItem = false;
        spawnedItemPrefab = null;
        spawnedItemPickupable = null;
        Debug.Log($"[FOODTRAY] {assignedCharacter}: Tray state cleared across network");
    }

    public void RemoveItem()
    {
        photonView.RPC("RPC_RemoveItem", RpcTarget.AllBuffered);
    }

    [PunRPC]
    void RPC_RemoveItem()
    {
        if (spawnedItemPrefab == null)
        {
            Debug.LogWarning(
                $"[FOODTRAY] {assignedCharacter}: RemoveItem called but no item to remove"
            );
            return;
        }

        // Unsubscribe from pickup event if subscribed
        if (spawnedItemPickupable != null)
        {
            spawnedItemPickupable.onPickUp -= OnItemPickedUpFromTray;
        }

        // Remember the item to re-spawn
        Item itemToSpawn = null;

        // Just pick the first valid item to respawn, or handle logic differently if needed
        if (validItems.Count > 0)
            itemToSpawn = validItems[0];

        // Destroy the current item
        Destroy(spawnedItemPrefab);
        spawnedItemPrefab = null;
        spawnedItemPickupable = null;
        hasCorrectItem = false;

        // Re-spawn the item directly from prefab so player can pick it back up
        if (itemToSpawn != null && itemSpawnPosition != null && itemToSpawn.prefab != null)
        {
            GameObject pickupable = Instantiate(
                itemToSpawn.prefab,
                itemSpawnPosition.position,
                itemSpawnPosition.rotation
            );
            pickupable.name = $"{itemToSpawn.name}_Pickupable"; // Rename to avoid "(Clone)" suffix

            Debug.Log(
                $"[FOODTRAY] {assignedCharacter}: Removed item and respawned it as pickupable"
            );
        }

        var interactive = GetComponent<Interactive>();
        if (interactive != null)
        {
            interactive.enabled = true;
        }
    }

    public bool OnToolUse(Item i)
    {
        if (i == null)
        {
            UIDebugManager.instance?.Log($"[FoodTray] {assignedCharacter}: Item is null");
            return false;
        }

        if (spawnedItemPrefab != null)
        {
            UIDebugManager.instance?.Log($"[FoodTray] {assignedCharacter}: Already has item");
            return false;
        }

        bool isValidPlacement = validItems.Contains(i);

        if (!isValidPlacement)
        {
            UIDebugManager.instance?.Log(
                $"[FoodTray] {assignedCharacter}: Item {i.name} is NOT in validItems."
            );
            return false;
        }

        bool isCorrect = (i == requiredItem);

        UIDebugManager.instance?.Log(
            $"[FoodTray] {assignedCharacter}: Placing {i.name}. Correct? {isCorrect}"
        );
        photonView.RPC("RPC_PlaceItem", RpcTarget.AllBuffered, i.name, isCorrect);
        return true;
    }

    public void ShowToolHighlight(bool show) { }
}
