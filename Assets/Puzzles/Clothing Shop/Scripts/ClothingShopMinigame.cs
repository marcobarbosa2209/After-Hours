using System;
using System.Collections.Generic;
using ExitGames.Client.Photon.StructWrapping;
using Photon.Pun;
using UnityEngine;

public class ClothingShopMinigame : MonoBehaviourPunCallbacks, IMinigame
{
    [Header("Minigame Setup")]
    public MinigameZone shopZone;
    public MinigameDoor exitDoor;

    [Header("Clothing Shop Specific")]
    public MinigameDoor enterDoor;

    public Register registerScript;
    public ComputerInteract computerScript;

    public List<ItemPickupable> neededItems;
    public List<ItemPickupable> itemsToRemoveOnComplete;

    public event Action OnMinigameCompleted;

    public Transform deadPlayerSpawnPoint;

    [Header("Lighting")]
    public List<GameObject> roomLights = new List<GameObject>();
    private Transform lightsParent;

    void Awake()
    {
        lightsParent = transform.Find("Lights");
        roomLights.Clear();
        if (lightsParent != null)
        {
            foreach (Transform child in lightsParent)
            {
                roomLights.Add(child.gameObject);
                child.gameObject.SetActive(false);
            }
        }
    }

    void Start()
    {
        shopZone.OnAllPlayersEntered += StartMinigame;
        shopZone.OnZoneStateChanged += OnZoneStateChanged;

        foreach (var item in neededItems)
        {
            item.onPickUp += () =>
                photonView.RPC("ItemPickedUp", RpcTarget.AllBuffered, neededItems.IndexOf(item));
            item.GetComponent<ItemPickupable>().enabled = false;
        }

        itemsToRemoveOnComplete = new List<ItemPickupable>(neededItems);
        exitDoor.OnDoorOpen += () =>
        {
            foreach (var light in roomLights)
            {
                light.SetActive(false);
            }
        };
    }

    public void StartMinigame()
    {
        foreach (var item in neededItems)
        {
            item.GetComponent<ItemPickupable>().enabled = false;
        }
    }

    private void OnZoneStateChanged(ZoneStatus newState)
    {
        if (newState == ZoneStatus.InProgress)
        {
            foreach (var light in roomLights)
            {
                light.SetActive(true);
            }
        }
    }

    public void CompletePuzzle()
    {
        if (computerScript != null)
        {
            computerScript.ExitTypingMode();
        }
        ComputerInteract.isActivated = true;

        exitDoor.gameObject.SetActive(true);
        enterDoor.gameObject.SetActive(false);

        exitDoor.Unlock();

        shopZone.SetZoneState(ZoneStatus.Completed);
        shopZone.gameObject.SetActive(false);

        CompleteMinigame();
    }

    public void CompleteMinigame()
    {
        DeathManager.instance.SpawnIfDead(
            deadPlayerSpawnPoint != null ? deadPlayerSpawnPoint : exitDoor.transform
        );
        photonView.RPC("CompleteMinigameRPC", RpcTarget.AllBuffered);
    }

    [PunRPC]
    private void CompleteMinigameRPC()
    {
        OnMinigameCompleted?.Invoke();
        exitDoor.nextZone.gameObject.SetActive(true);
        exitDoor.nextZone.SetZoneState(ZoneStatus.Completed);

        FindFirstObjectByType<TechShopMinigame>().enterDoor.doorScript.SemiOpenDoor();

        foreach (var player in FindObjectsByType<Inventory>(FindObjectsSortMode.None))
        {
            Debug.Log(
                "[CLOTHINGSHOPMINIGAME] Removing puzzle items from player inventory: "
                    + player.gameObject.name
            );
            var inventory = player.GetComponent<Inventory>();
            if (inventory != null)
            {
                Debug.Log("[CLOTHINGSHOPMINIGAME] Inventory found. Removing items...");
                foreach (var item in itemsToRemoveOnComplete)
                {
                    inventory.RemoveItemByName(item.item.name);
                    Debug.Log("[CLOTHINGSHOPMINIGAME] Removed item: " + item.item.name);
                }
            }
        }
    }

    [PunRPC]
    public void ItemPickedUp(int index)
    {
        Debug.Log($"[CLOTHINGSHOPMINIGAME] ItemPickedUp RPC chamado para index {index}");
        neededItems.RemoveAt(index);
        if (neededItems.Count == 0)
        {
            photonView.RPC("ActivateRegister", RpcTarget.AllBuffered);
        }
    }

    [PunRPC]
    public void ActivateRegister()
    {
        registerScript.enabled = true;
        computerScript.enabled = true;
    }
}
