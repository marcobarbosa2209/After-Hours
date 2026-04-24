using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class PharmacyMinigame : MonoBehaviourPunCallbacks, IMinigame
{
    [Header("Minigame Setup")]
    public MinigameZone pharmacyZone;
    public MinigameDoor exitDoor;
    public MinigameDoor enterDoor;

    public Transform deadPlayerSpawnPoint;

    public event Action OnMinigameCompleted;

    [Header("Pharmacy Specific")]
    [Space]
    [SerializeField]
    private GameObject speaker;

    [SerializeField]
    private AudioSource audioSource;

    [SerializeField]
    private AudioClip morseCodeClip;

    [Space]
    [SerializeField]
    private PharmacyComputer pharmacyComputer;

    [SerializeField]
    private GameObject tunnelDoor;

    [Space]
    [SerializeField]
    private PharmacySafe pharmacySafe;

    [SerializeField]
    private GameObject safeDoor;

    [SerializeField]
    private List<ItemPickupable> safeItems;

    [Space]
    [SerializeField]
    private PharmacyKeypad pharmacyKeypad;

    [Space]
    public List<ItemPickupable> puzzleItemsToRemove;
    private List<ItemPickupable> itemsToRemoveOnComplete;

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
        pharmacyZone.OnAllPlayersEntered += StartMinigame;
        pharmacyZone.OnZoneStateChanged += OnZoneStateChanged;

        audioSource = speaker.GetComponent<AudioSource>();
        audioSource.clip = morseCodeClip;
        audioSource.loop = true;

        pharmacyComputer.OnComputerActivated += OpenTunnel;
        pharmacySafe.OnSafeActivated += OpenSafe;

        itemsToRemoveOnComplete = new List<ItemPickupable>(puzzleItemsToRemove);

        foreach (var item in safeItems)
        {
            item.gameObject.SetActive(false);
        }

        foreach (var light in roomLights)
        {
            light.SetActive(false);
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

    public void CompleteMinigame()
    {
        DeathManager.instance.SpawnIfDead(
            deadPlayerSpawnPoint != null ? deadPlayerSpawnPoint : exitDoor.transform
        );
        photonView.RPC("CompleteMinigameRPC", RpcTarget.AllBuffered);
    }

    void OpenTunnel()
    {
        photonView.RPC("OpenTunnelRPC", RpcTarget.AllBuffered);
    }

    [PunRPC]
    public void OpenTunnelRPC()
    {
        audioSource.Stop();
        tunnelDoor.GetComponent<Animator>()?.SetTrigger("OpenTunnel");
    }

    void OpenSafe()
    {
        photonView.RPC("OpenSafeRPC", RpcTarget.AllBuffered);
    }

    [PunRPC]
    public void OpenSafeRPC()
    {
        safeDoor.GetComponent<Animator>()?.SetTrigger("OpenSafe");

        foreach (var item in safeItems)
        {
            item.gameObject.SetActive(true);
        }

        if (pharmacyKeypad != null)
        {
            pharmacyKeypad.EnableKeypad();
        }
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

        pharmacyZone.SetZoneState(ZoneStatus.Completed);
        pharmacyZone.gameObject.SetActive(false);

        FindFirstObjectByType<MarketMinigame>().enterDoor.doorScript.SemiOpenDoor();

        foreach (var player in FindObjectsByType<Inventory>(FindObjectsSortMode.None))
        {
            Debug.Log(
                "[PHARMACYMINIGAME] Removing puzzle items from player inventory: "
                    + player.gameObject.name
            );
            var inventory = player.GetComponent<Inventory>();
            if (inventory != null)
            {
                Debug.Log("[PHARMACYMINIGAME] Inventory found. Removing items...");
                foreach (var item in itemsToRemoveOnComplete)
                {
                    inventory.RemoveItemByName(item.item.name);
                    Debug.Log("[PHARMACYMINIGAME] Removed item: " + item.item.name);
                }
            }
        }
    }

    public void StartMinigame()
    {
        audioSource.Play();
    }
}
