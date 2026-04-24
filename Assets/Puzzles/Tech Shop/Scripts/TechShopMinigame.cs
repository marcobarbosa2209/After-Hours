using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class TechShopMinigame : MonoBehaviourPunCallbacks, IMinigame
{
  [Header("Minigame Setup")]
  public MinigameZone techShopZone;
  public MinigameDoor exitDoor;
  public MinigameDoor enterDoor;

  public Transform deadPlayerSpawnPoint;

  public event Action OnMinigameCompleted;

  [Header("Tech Shop Specific")]
  [Space]
  public List<ItemPickupable> itemsToRemoveOnComplete;
  [SerializeField] private Dispenser dispenserScript;
  [SerializeField] private GameObject dispenserKey;
  public GameObject keypadObject;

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
    techShopZone.OnAllPlayersEntered += StartMinigame;
    techShopZone.OnZoneStateChanged += OnZoneStateChanged;

    dispenserScript.ToggleDispenser(true);
    dispenserScript.OnDispenserFinished += SpawnDispenserKey;

    dispenserKey.SetActive(false);

    keypadObject.GetComponents<Collider>().Where(c => c.isTrigger).ToList().First().enabled = false;

    FindFirstObjectByType<TechShopVent>().OnVentOpened += ActivateKeypad;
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
    else if (newState == ZoneStatus.Completed)
    {
      foreach (var light in roomLights)
      {
        light.SetActive(false);
      }
    }
  }

  public void StartMinigame()
  {
    foreach (var item in itemsToRemoveOnComplete)
    {
      item.GetComponentInChildren<ItemPickupable>().enabled = true;
    }
  }

  public void CompleteMinigame()
  {
    DeathManager.instance.SpawnIfDead(deadPlayerSpawnPoint != null ? deadPlayerSpawnPoint : exitDoor.transform);
    photonView.RPC("CompleteMinigameRPC", RpcTarget.AllBuffered);
  }

  [PunRPC]
  public void CompleteMinigameRPC()
  {
    OnMinigameCompleted?.Invoke();
    exitDoor.nextZone.gameObject.SetActive(true);
    exitDoor.nextZone.SetZoneState(ZoneStatus.Completed);

    exitDoor.gameObject.SetActive(true);
    enterDoor.gameObject.SetActive(false);

    exitDoor.Unlock();

    techShopZone.SetZoneState(ZoneStatus.Completed);
    techShopZone.gameObject.SetActive(false);

    exitDoor.nextZone.gameObject.SetActive(true);

    FindFirstObjectByType<PharmacyMinigame>().enterDoor.doorScript.SemiOpenDoor();

    foreach (var player in FindObjectsByType<Inventory>(FindObjectsSortMode.None))
    {
      Debug.Log("[TECHSHOPMINIGAME] Removing puzzle items from player inventory: " + player.gameObject.name);
      var inventory = player.GetComponent<Inventory>();
      if (inventory != null)
      {
        Debug.Log("[TECHSHOPMINIGAME] Inventory found. Removing items...");
        foreach (var item in itemsToRemoveOnComplete)
        {
          inventory.RemoveItemByName(item.item.name);
          Debug.Log("[TECHSHOPMINIGAME] Removed item: " + item.item.name);
        }
      }
    }
  }

  public void SpawnDispenserKey()
  {
    photonView.RPC("SpawnKeyAtDispenser", RpcTarget.AllBuffered);
  }

  [PunRPC]
  public void SpawnKeyAtDispenser()
  {
    dispenserKey.SetActive(true);
  }

  [PunRPC]
  public void ActivateKeypad()
  {
    Debug.Log("[TECHSHOPMINIGAME] Vent opened, activating keypad.");
    keypadObject.GetComponents<Collider>().Where(c => c.isTrigger).ToList().First().enabled = true;
  }

}