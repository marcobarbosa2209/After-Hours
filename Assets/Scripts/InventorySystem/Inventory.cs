using System;
using System.Collections.Generic;
using AfterHours;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

[RequireComponent(typeof(Collider))]
public class Inventory : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    GameObject uiPrefab;

    [SerializeField]
    Transform uiParent;

    [SerializeField]
    InventoryUI ui;

    [SerializeField]
    AudioSource audioSource;

    [SerializeField]
    Camera playerCamera; // Adicione referência à câmera

    [Header("Prefabs")]
    [SerializeField]
    GameObject droppedItemPrefab;

    [Header("Audio Clips")]
    [SerializeField]
    AudioClip pickupItemAudio;

    [SerializeField]
    AudioClip dropItemAudio;

    [Header("Raycast Settings")]
    [SerializeField]
    float raycastDistance = 5f;

    [SerializeField]
    LayerMask itemLayerMask = -1;

    [Header("State")]
    public SerializedDictionary<string, Item> inventory = new();

    private ItemPickupable currentLookedAtItem;
    private ItemPickupable currentLookedAtPickupable;
    private PhotonView photonView;

    void Awake()
    {
        photonView = GetComponent<PhotonView>();
        if (!photonView.IsMine)
            return;

        ui = FindFirstObjectByType<InventoryUI>();
        uiParent = ui.gameObject.transform;

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (playerCamera == null)
        {
            playerCamera = transform.parent.GetComponentInChildren<Camera>();
            if (
                playerCamera == null
                && InputHandler.instance != null
                && InputHandler.instance.playerController != null
            )
                playerCamera =
                    InputHandler.instance.playerController.GetComponentInChildren<Camera>();
            if (playerCamera == null)
                playerCamera = Camera.main;
        }
    }

    void Update()
    {
        if (!photonView.IsMine)
            return;

        if (playerCamera == null)
        {
            playerCamera = transform.parent.GetComponentInChildren<Camera>();
            if (
                playerCamera == null
                && InputHandler.instance != null
                && InputHandler.instance.playerController != null
            )
                playerCamera =
                    InputHandler.instance.playerController.GetComponentInChildren<Camera>();
            if (playerCamera == null)
                playerCamera = Camera.main;
        }

        CheckLookingAtItem();

        // Handle ItemPickupable pickup
        if (
            currentLookedAtItem != null
            && InputHandler.instance.interactPressed
            && !currentLookedAtItem.pickedUp
        )
        {
            Item pickedItem = currentLookedAtItem.item;

            var itemPhotonView = currentLookedAtItem.GetComponent<PhotonView>();
            if (itemPhotonView != null)
            {
                Debug.Log(
                    $"[INVENTORY] Destruindo item {pickedItem?.name} com ViewID {itemPhotonView.ViewID}"
                );
                GetComponent<PhotonView>().RPC("DestroyItem", RpcTarget.All, itemPhotonView.ViewID);
                currentLookedAtItem.PickUp();
            }
            else
            {
                Debug.LogWarning("[INVENTORY] Item não tem PhotonView, destruindo localmente.");
                Destroy(currentLookedAtItem.gameObject);
                currentLookedAtItem.PickUp();
            }

            if (
                pickedItem != null
                && (
                    pickedItem.isUniqueItem
                    || pickedItem.name == "Key"
                    || pickedItem.name == "Clothing Shop Key"
                )
            )
                UniqueItemManager.instance.CollectUniqueItem(pickedItem.name);
            else
                AddItem(pickedItem);

            if (audioSource != null && pickupItemAudio != null)
                audioSource.PlayOneShot(pickupItemAudio);

            currentLookedAtItem.ToggleOutline(false);
            currentLookedAtItem = null;
        }

        // Handle ItemPickupable pickup
        if (
            currentLookedAtPickupable != null
            && InputHandler.instance.interactPressed
            && !currentLookedAtPickupable.pickedUp
            && currentLookedAtPickupable.canPickup
        )
        {
            Item pickedItem = currentLookedAtPickupable.item;

            var itemPhotonView = currentLookedAtPickupable.GetComponent<PhotonView>();
            if (itemPhotonView != null)
            {
                Debug.Log(
                    $"[INVENTORY] Destruindo ItemPickupable {pickedItem?.name} com ViewID {itemPhotonView.ViewID}"
                );
                GetComponent<PhotonView>().RPC("DestroyItem", RpcTarget.All, itemPhotonView.ViewID);
                currentLookedAtPickupable.PickUp();
            }
            else
            {
                Debug.LogWarning(
                    "[INVENTORY] ItemPickupable não tem PhotonView, destruindo localmente."
                );
                Destroy(currentLookedAtPickupable.gameObject);
                currentLookedAtPickupable.PickUp();
            }

            if (
                pickedItem != null
                && (
                    pickedItem.isUniqueItem
                    || pickedItem.name == "Key"
                    || pickedItem.name == "Clothing Shop Key"
                )
            )
                UniqueItemManager.instance.CollectUniqueItem(pickedItem.name);
            else
                AddItem(pickedItem);

            if (audioSource != null && pickupItemAudio != null)
                audioSource.PlayOneShot(pickupItemAudio);

            currentLookedAtPickupable.ToggleOutline(false);
            currentLookedAtPickupable = null;
        }
    }

    [PunRPC]
    void DestroyItem(int photonViewId)
    {
        PhotonView targetView = PhotonView.Find(photonViewId);
        if (targetView == null)
        {
            Debug.LogWarning(
                $"[INVENTORY] DestroyItem - PhotonView com ID {photonViewId} não encontrado!"
            );
            return;
        }

        Debug.Log($"[INVENTORY] DestroyItem - A destruir objeto {targetView.gameObject.name}");
        Destroy(targetView.gameObject);
    }

    void CheckLookingAtItem()
    {
        ItemPickupable newLookedAtItem = null;
        ItemPickupable newLookedAtPickupable = null;

        if (playerCamera != null)
        {
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, raycastDistance, itemLayerMask))
            {
                // Check for ItemPickupable (old system)
                if (
                    hit.collider.transform.parent != null
                    && hit.collider.transform.parent.CompareTag("DroppedItem")
                )
                {
                    var droppedItem = hit.collider.transform.parent.GetComponent<ItemPickupable>();
                    if (droppedItem != null && !droppedItem.pickedUp)
                    {
                        newLookedAtItem = droppedItem;
                    }
                }
                // Check for ItemPickupable (new system)
                else if (hit.collider.CompareTag("DroppedItem"))
                {
                    var pickupable = hit.collider.GetComponent<ItemPickupable>();
                    if (pickupable != null && !pickupable.pickedUp && pickupable.canPickup)
                    {
                        newLookedAtPickupable = pickupable;
                    }
                }
            }
            else
            {
                currentLookedAtItem?.ToggleOutline(false);
                currentLookedAtItem = null;
                currentLookedAtPickupable?.ToggleOutline(false);
                currentLookedAtPickupable = null;
                return;
            }
        }

        // Handle ItemPickupable outline toggle
        if (currentLookedAtItem != newLookedAtItem)
        {
            if (currentLookedAtItem != null)
            {
                Debug.Log(
                    $"[INVENTORY] Deixou de olhar para {currentLookedAtItem.item?.name ?? "<null>"}"
                );
                currentLookedAtItem.ToggleOutline(false);
            }

            if (newLookedAtItem != null)
            {
                Debug.Log(
                    $"[INVENTORY] A olhar agora para {newLookedAtItem.item?.name ?? "<null>"}"
                );
                newLookedAtItem.ToggleOutline(true);
            }

            currentLookedAtItem = newLookedAtItem;
        }

        // Handle ItemPickupable outline toggle
        if (currentLookedAtPickupable != newLookedAtPickupable)
        {
            if (currentLookedAtPickupable != null)
            {
                Debug.Log(
                    $"[INVENTORY] Deixou de olhar para ItemPickupable {currentLookedAtPickupable.item?.name ?? "<null>"}"
                );
                currentLookedAtPickupable.ToggleOutline(false);
            }

            if (newLookedAtPickupable != null)
            {
                Debug.Log(
                    $"[INVENTORY] A olhar agora para ItemPickupable {newLookedAtPickupable.item?.name ?? "<null>"}"
                );
                newLookedAtPickupable.ToggleOutline(true);
            }

            currentLookedAtPickupable = newLookedAtPickupable;
        }
    }

    void AddItem(Item item)
    {
        var inventoryId = Guid.NewGuid().ToString();
        inventory.Add(inventoryId, item);

        Debug.Log(
            $"[INVENTORY] Added item '{item?.name ?? "<null>"}' with id '{inventoryId}' (inventory count={inventory.Count})"
        );

        ui.AddUIItem(inventoryId, item, DropItem, SelectItem);

        var hand = GetComponent<PlayerHand>();
        if (hand != null)
        {
            hand.RegisterHeldItem(inventoryId, item);
        }
        else
        {
            Debug.LogWarning("[INVENTORY] Nenhum PlayerHand encontrado para registrar held item.");
        }
    }

    public void SelectItem(Item item)
    {
        UiManager.instance.ChangeSelectedItem(item);
    }

    public void DropItem(string inventoryId)
    {
        Debug.Log(
            $"[INVENTORY] Drop requested for id: '{inventoryId}' (len={inventoryId?.Length})"
        );

        if (!inventory.TryGetValue(inventoryId, out var item))
        {
            try
            {
                var keys = string.Join(", ", inventory.Keys);
                Debug.LogError($"[INVENTORY] Key not found. Inventory keys: {keys}");
            }
            catch
            {
                Debug.LogError("[INVENTORY] Key not found and could not enumerate keys.");
            }

            return;
        }

        if (item == null)
        {
            Debug.LogError($"[INVENTORY] Found key '{inventoryId}' but item is null.");
            return;
        }

        var hand = GetComponent<PlayerHand>();
        if (hand != null)
        {
            hand.DropHeldItem(inventoryId);
        }

        Vector3 dropPosition = transform.position;
        if (hand != null && hand.handMount != null)
        {
            dropPosition = hand.handMount.position;
        }
        else
        {
            // Fallback to searching if hand is missing (legacy support)
            var hp = GameObject.Find("HoldPoint");
            if (hp != null)
                dropPosition = hp.transform.position;
        }

        var droppedItem = PhotonNetwork
            .Instantiate(
                item.prefab.name,
                dropPosition,
                Quaternion.identity,
                0,
                new object[] { true, false }
            )
            .GetComponent<ItemPickupable>();

        inventory.Remove(inventoryId);

        ui.RemoveUIItem(inventoryId);
        UiManager.instance.ChangeSelectedItem(null);

        if (audioSource != null && dropItemAudio != null)
            audioSource.PlayOneShot(dropItemAudio);

        Debug.Log($"[INVENTORY] Item '{item.name}' dropado com sucesso.");
    }

    public bool TryGetItem(string inventoryId, out Item item)
    {
        return inventory.TryGetValue(inventoryId, out item);
    }

    public void RemoveItemByName(string itemName)
    {
        string keyToRemove = null;
        foreach (var kvp in inventory)
        {
            if (kvp.Value != null && kvp.Value.name == itemName)
            {
                keyToRemove = kvp.Key;
                break;
            }
        }

        if (keyToRemove != null)
        {
            inventory.Remove(keyToRemove);
            ui.RemoveUIItem(keyToRemove);
            Debug.Log(
                $"[Inventory] Removed item '{itemName}' with id '{keyToRemove}' from inventory."
            );
        }
        else
        {
            Debug.LogWarning($"[Inventory] Item '{itemName}' not found in inventory to remove.");
        }
    }

    public bool ConsumeItem(string inventoryId)
    {
        if (!inventory.TryGetValue(inventoryId, out var item))
            return false;

        inventory.Remove(inventoryId);

        if (item.usageType == ItemUsageType.Consumable)
        {
            if (item.batteryRestoreTime > 0f)
            {
                WalkieTalkieAbility wta = GetComponent<WalkieTalkieAbility>();
                if (wta == null)
                {
                    Debug.LogWarning(
                        "[Inventory] Consumable item tried to restore battery, but WalkieTalkieAbility not found. Checking in parent."
                    );
                    wta = GetComponentInParent<WalkieTalkieAbility>();
                }

                if (wta != null)
                {
                    wta.AddBatteryTime(item.batteryRestoreTime);
                    Debug.Log(
                        $"[Inventory] Restored {item.batteryRestoreTime} seconds of Walkie-Talkie battery."
                    );
                }
                else
                {
                    Debug.LogWarning(
                        "[Inventory] Consumable item tried to restore battery, but WalkieTalkieAbility not found."
                    );
                }
            }
        }

        ui.RemoveUIItem(inventoryId);

        if (audioSource != null && dropItemAudio != null && item.name != "Medication")
            audioSource.PlayOneShot(dropItemAudio);

        Debug.Log($"[Inventory] Consumed item '{item.name}' (id={inventoryId})");
        return true;
    }

    public void DropAllItems()
    {
        Debug.Log("[Inventory] Dropping all items");

        var inventoryIds = new List<string>(inventory.Keys);
        foreach (var inventoryId in inventoryIds)
        {
            DropItem(inventoryId);
        }
    }

    public void HoldItem(int index)
    {
        Debug.Log($"Holding item {index}");
        if (ui == null)
            ui = FindFirstObjectByType<InventoryUI>();

        int slotIndex = Mathf.Max(0, index - 1);
        string inventoryId = ui?.GetInventoryIdAtHotbarIndex(slotIndex);
        if (string.IsNullOrEmpty(inventoryId))
        {
            Debug.Log($"[Inventory] No item in hotbar slot {index}");
            return;
        }

        var hand = GetComponent<PlayerHand>();
        if (hand == null)
            hand = gameObject.AddComponent<PlayerHand>();
        hand.EquipByInventoryId(inventoryId);
    }

    void OnHotbar1(InputValue value)
    {
        if (GameManager.instance.gamePaused || UiManager.instance.IsInventoryOpen)
            return;
        if (value.isPressed)
            HoldItem(1);
    }

    void OnHotbar2(InputValue value)
    {
        if (GameManager.instance.gamePaused || UiManager.instance.IsInventoryOpen)
            return;
        if (value.isPressed)
            HoldItem(2);
    }

    void OnHotbar3(InputValue value)
    {
        if (GameManager.instance.gamePaused || UiManager.instance.IsInventoryOpen)
            return;
        if (value.isPressed)
            HoldItem(3);
    }

    void OnHotbar4(InputValue value)
    {
        if (GameManager.instance.gamePaused || UiManager.instance.IsInventoryOpen)
            return;
        if (value.isPressed)
            HoldItem(4);
    }

    void OnHotbar5(InputValue value)
    {
        if (GameManager.instance.gamePaused || UiManager.instance.IsInventoryOpen)
            return;
        if (value.isPressed)
            HoldItem(5);
    }
}
