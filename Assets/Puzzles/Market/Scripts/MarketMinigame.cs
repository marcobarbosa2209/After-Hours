using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class MarketMinigame : MonoBehaviourPunCallbacks, IMinigame
{
  [Header("Minigame Setup")]
  public MinigameZone marketZone;
  public MinigameDoor exitDoor;
  public MinigameDoor enterDoor;

  public Transform deadPlayerSpawnPoint;

  public event Action OnMinigameCompleted;

  [Header("Market Specific")]
  public List<ItemPickupable> allItemsInMarket;
  [Space]
  private List<ItemPickupable> itemsToRemoveOnComplete;
  [Space]
  [SerializeField] GameObject marketSpeaker;
  [SerializeField] AudioClip freshProductsClip;
  [SerializeField] bool startedPlayingAudio = false;
  [Space]
  [Header("Items")]
  [SerializeField] ColliderEvents shoppingCartCollider;
  [SerializeField] List<ItemPickupable> itemsInCart;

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
    marketZone.OnAllPlayersEntered += StartMinigame;
    marketZone.OnZoneStateChanged += OnZoneStateChanged;

    itemsToRemoveOnComplete = new List<ItemPickupable>(allItemsInMarket);

    if (shoppingCartCollider != null)
    {
      shoppingCartCollider.onTriggerEnter += ShoppingCartColliderEnter;
      shoppingCartCollider.onTriggerExit += ShoppingCartColliderExit;
      shoppingCartCollider.onTriggerStay += ShoppingCartColliderStay;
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
    StartCoroutine(RepeatAudioTimes(5));
  }

  IEnumerator RepeatAudioTimes(int times)
  {
    if (startedPlayingAudio) yield break;

    AudioSource audioSource = marketSpeaker.GetComponent<AudioSource>();
    audioSource.clip = freshProductsClip;
    audioSource.loop = false;

    startedPlayingAudio = true;

    for (int i = 0; i < times; i++)
    {
      audioSource.Play();
      yield return new WaitForSeconds(audioSource.clip.length + 3f);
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

    exitDoor.Unlock();

    marketZone.SetZoneState(ZoneStatus.Completed);
    marketZone.gameObject.SetActive(false);

    FindFirstObjectByType<StorageMinigame>().enterDoor.doorScript.SemiOpenDoor();

    foreach (var player in FindObjectsByType<Inventory>(FindObjectsSortMode.None))
    {
      Debug.Log("[MARKETMINIGAME] Removing puzzle items from player inventory: " + player.gameObject.name);
      var inventory = player.GetComponent<Inventory>();
      if (inventory != null)
      {
        Debug.Log("[MARKETMINIGAME] Inventory found. Removing items...");
        foreach (var item in itemsToRemoveOnComplete)
        {
          inventory.RemoveItemByName(item.item.name);
          Debug.Log("[MARKETMINIGAME] Removed item: " + item.item.name);
        }
      }
    }
  }

  void ShoppingCartColliderEnter(GameObject other)
  {
    Debug.Log($"[MARKETMINIGAME] Shopping cart collision enter with: {other.name}");
    RecalculateCartItems();
  }

  void ShoppingCartColliderExit(GameObject other)
  {
    Debug.Log($"[MARKETMINIGAME] Shopping cart collision exit with: {other.name}");
    RecalculateCartItems();
  }

  void ShoppingCartColliderStay(GameObject other)
  {
    // Recalculate on stay to catch any changes
    RecalculateCartItems();
  }

  void RecalculateCartItems()
  {
    // Clear the list
    itemsInCart.Clear();

    // Get all colliders currently overlapping with the shopping cart
    Collider[] overlappingColliders = Physics.OverlapBox(
      shoppingCartCollider.transform.position,
      shoppingCartCollider.GetComponent<BoxCollider>().size / 2,
      shoppingCartCollider.transform.rotation,
      LayerMask.GetMask("DroppedItem")
    );

    // Check each overlapping collider for ItemPickupable
    foreach (var collider in overlappingColliders)
    {
      ItemPickupable item = collider.GetComponent<ItemPickupable>();
      if (item != null && !item.pickedUp && !itemsInCart.Contains(item))
      {
        itemsInCart.Add(item);
        Debug.Log($"[MARKETMINIGAME] Item {item.item?.name} is in cart. Total items: {itemsInCart.Count}");
      }
    }

    Debug.Log($"[MARKETMINIGAME] Cart recalculated. Total items in cart: {itemsInCart.Count}");

    int neededCereals = 4;
    int neededWaters = 4;

    foreach (var item in itemsInCart)
    {
      if (item.item.name == "Cereal")
      {
        neededCereals--;
      }
      else if (item.item.name == "Water")
      {
        neededWaters--;
      }
      else
      {
        // reset counts if other items are found
        Debug.Log("[MARKETMINIGAME] Non-required item found in cart: " + item.item.name + ". Resetting counts.");

        neededCereals = 100;
        neededWaters = 100;
      }
    }

    if (neededCereals <= 0 && neededWaters <= 0)
    {
      Debug.Log("[MARKETMINIGAME] Minigame completed conditions met!");

      foreach (var item in itemsInCart)
      {
        item.enabled = false;
      }

      CompleteMinigame();

      
    }
  }
}
