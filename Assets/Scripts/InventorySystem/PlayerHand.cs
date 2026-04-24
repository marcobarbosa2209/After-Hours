using System.Collections.Generic;
using ExitGames.Client.Photon.StructWrapping;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(Inventory))]
[RequireComponent(typeof(PhotonView))]
public class PlayerHand : MonoBehaviour
{
    [Header("Mount")]
    public Transform handMount; // ponto "HoldPoint" do jogador

    [Header("Debug")]
    public bool debugLogs = true;

    private Inventory inventory;
    private PhotonView pv;

    public string holdingInventoryId;
    private Item holdingItem;

    // Armazena referências locais (first-person interativas)
    private Dictionary<string, GameObject> heldInstances = new();
    private Dictionary<string, IHoldable> heldControllers = new();

    void Awake()
    {
        pv = GetComponent<PhotonView>();
        inventory = GetComponent<Inventory>();

        if (handMount == null)
        {
            var hp = transform.Find("HoldPoint");
            if (hp != null)
                handMount = hp;
            else
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null)
                    handMount = cam.transform;
            }
        }
    }

    // ============================================================
    // EQUIP / UNEQUIP SYSTEM
    // ============================================================

    public void EquipByInventoryId(string inventoryId)
    {
        if (string.IsNullOrEmpty(inventoryId))
        {
            if (debugLogs)
                Debug.Log("[HAND] EquipByInventoryId -> ID vazio.");
            return;
        }

        if (holdingInventoryId == inventoryId)
        {
            if (debugLogs)
                Debug.Log(
                    $"[HAND] Já estás a segurar '{holdingItem?.name ?? "<null>"}' -> guardando."
                );
            DeactivateAllHeldItems();

            holdingInventoryId = null;
            holdingItem = null;

            UiManager.instance?.ChangeSelectedItem(null);

            return;
        }

        if (!inventory.TryGetItem(inventoryId, out var item))
        {
            Debug.LogWarning($"[HAND] Equip falhou - Inventário não contém id {inventoryId}");
            return;
        }

        ActivateHeldItem(inventoryId, item);
    }

    private void DeactivateAllHeldItems()
    {
        foreach (var kvp in heldInstances)
        {
            if (kvp.Value != null)
                kvp.Value.SetActive(false);
        }
    }

    public void RegisterHeldItem(string inventoryId, Item item)
    {
        if (!pv.IsMine)
            return;

        if (item == null || item.handPrefab == null)
        {
            Debug.LogWarning("[HAND] RegisterHeldItem - item inválido ou sem handPrefab.");
            return;
        }

        if (heldInstances.ContainsKey(inventoryId))
        {
            if (debugLogs)
                Debug.Log($"[HAND] Item '{item.name}' já tem instância guardada.");
            return;
        }

        if (item.usageType != ItemUsageType.Holdable && item.usageType != ItemUsageType.Consumable)
        {
            Debug.Log($"[HAND] Item '{item.name}' não é holdable ou consumable.");
            return;
        }

        var parent = handMount != null ? handMount : transform;
        var instance = Instantiate(item.handPrefab, parent.position, Quaternion.identity, parent);

        var rb = instance.GetComponent<Rigidbody>();
        if (rb != null)
            rb.isKinematic = true;

        var ip = instance.GetComponent<ItemPickupable>();
        if (ip != null)
            ip.enabled = false; // other players cant pickup the held item

        instance.transform.localPosition = item.position;
        instance.transform.localRotation = Quaternion.Euler(item.rotation);
        instance.transform.localScale = item.scale == Vector3.zero ? Vector3.one : item.scale;
        instance.SetActive(false);

        heldInstances[inventoryId] = instance;

        var controller = instance.GetComponent<IHoldable>();
        if (controller != null)
            heldControllers[inventoryId] = controller;

        if (debugLogs)
            Debug.Log($"[HAND] Instanciado item '{item.name}' na mão e desativado.");
    }

    void ActivateHeldItem(string inventoryId, Item item)
    {
        DeactivateAllHeldItems();

        if (heldInstances.TryGetValue(inventoryId, out var target))
        {
            target.SetActive(true);
            holdingInventoryId = inventoryId;
            holdingItem = item;

            if (heldControllers.TryGetValue(inventoryId, out var controller))
            {
                controller.OnEquip(item, inventoryId, gameObject, inventory, this);
            }

            UiManager.instance?.ChangeSelectedItem(item);

            if (debugLogs)
                Debug.Log($"[HAND] Agora a segurar '{item.name}' (id:{inventoryId})");
        }
        else
        {
            Debug.LogWarning(
                $"[HAND] Equip falhou - item '{item.name}' ainda não tem instância criada!"
            );
        }
    }

    public void DropHeldItem(string inventoryId)
    {
        if (heldInstances.TryGetValue(inventoryId, out var instance))
        {
            Destroy(instance);
            heldInstances.Remove(inventoryId);
            heldControllers.Remove(inventoryId);

            if (debugLogs)
                Debug.Log($"[HAND] Instância do item '{inventoryId}' destruída após drop.");
        }

        if (holdingInventoryId == inventoryId)
        {
            holdingInventoryId = null;
            holdingItem = null;
        }

        UiManager.instance?.ChangeSelectedItem(null);
    }

    // ===========
    // USE SYSTEM
    // ===========

    public void UsePrimary()
    {
        if (!pv.IsMine)
            return;

        if (string.IsNullOrEmpty(holdingInventoryId))
        {
            if (debugLogs)
                Debug.Log("[HAND] UsePrimary: nenhum item está ativo.");
            return;
        }

        if (
            heldControllers.TryGetValue(holdingInventoryId, out var controller)
            && controller != null
        )
        {
            // Only allow Medication via Primary (Left Click)
            if (controller is MedicationController)
            {
                controller.Use();
                if (debugLogs)
                    Debug.Log($"[HAND] UsePrimary chamado em '{holdingItem?.name ?? "<null>"}'");
            }
            else
            {
                if (debugLogs)
                    Debug.Log(
                        $"[HAND] UsePrimary ignorado para '{holdingItem?.name ?? "<null>"}' (não é Medication)"
                    );
            }
        }
        else
        {
            if (debugLogs)
                Debug.Log("[HAND] UsePrimary: item ativo não tem IHoldable.");
        }
    }

    void OnInteract(UnityEngine.InputSystem.InputValue value)
    {
        if (!pv.IsMine)
            return;
        if (!value.isPressed)
            return;
        if (GameManager.instance.gamePaused || UiManager.instance.IsInventoryOpen)
            return;

        if (string.IsNullOrEmpty(holdingInventoryId))
            return;

        if (
            heldControllers.TryGetValue(holdingInventoryId, out var controller)
            && controller != null
        )
        {
            // If NOT Medication, allow usage via Interact (E)
            if (!(controller is MedicationController))
            {
                controller.Use();
                if (debugLogs)
                    Debug.Log($"[HAND] OnInteract chamado em '{holdingItem?.name ?? "<null>"}'");
            }
            else
            {
                MedicationController medicationController = controller as MedicationController;
                if (medicationController != null)
                {
                    medicationController.UseSecondary();
                }
            }
        }
    }

    public void ForceUnequipAndRemoveFromInventory(string inventoryId)
    {
        if (heldControllers.TryGetValue(inventoryId, out var controller))
            controller.OnUnequip();

        if (heldInstances.TryGetValue(inventoryId, out var instance))
        {
            Destroy(instance);
            heldInstances.Remove(inventoryId);
            heldControllers.Remove(inventoryId);
        }

        inventory.ConsumeItem(inventoryId);
        holdingInventoryId = null;
        holdingItem = null;

        UiManager.instance?.ChangeSelectedItem(null);

        if (debugLogs)
            Debug.Log("[HAND] ForceUnequipAndRemoveFromInventory executado.");
    }
}
