using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class StorageMinigame : MonoBehaviourPunCallbacks, IMinigame
{
    [Header("Minigame Setup")]
    public MinigameZone storageZone;
    public MinigameDoor exitDoor;
    public MinigameDoor enterDoor;

    public Transform deadPlayerSpawnPoint;

    public event Action OnMinigameCompleted;

    [Header("Storage Specific")]
    [SerializeField]
    private ItemPickupable cardItem;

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

    void Start()
    {
        storageZone.OnAllPlayersEntered += StartMinigame;
        storageZone.OnZoneStateChanged += OnZoneStateChanged;
        cardItem.gameObject.SetActive(false);
    }

    public void ActivateDoor()
    {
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
    public void CompleteMinigameRPC()
    {
        exitDoor.Unlock();
        OnMinigameCompleted?.Invoke();

        storageZone.SetZoneState(ZoneStatus.Completed);
        storageZone.gameObject.SetActive(false);

        exitDoor.nextZone.gameObject.SetActive(true);

        FindFirstObjectByType<ConnectionMinigame>().enterDoor.doorScript.SemiOpenDoor();
    }

    public void StartMinigame()
    {
        enterDoor.Lock();
        cardItem.gameObject.SetActive(true);
    }
}
