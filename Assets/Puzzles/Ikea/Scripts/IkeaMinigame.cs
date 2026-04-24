using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class IkeaMinigame : MonoBehaviourPunCallbacks, IMinigame
{
    [Header("Minigame Setup")]
    public MinigameZone ikeaZone;
    public IkeaDoor exitDoor;

    public MinigameZone mazeZone;
    public MazeMinigame mazeMinigame;

    public Transform deadPlayerSpawnPoint;

    [SerializeField]
    List<ItemPickupable> droppedItemsInIkea;

    public event Action OnMinigameCompleted;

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
        exitDoor.enabled = false;
        ikeaZone.OnAllPlayersEntered += StartMinigame;
        ikeaZone.OnZoneStateChanged += OnZoneStateChanged;

        foreach (var item in droppedItemsInIkea)
        {
            item.gameObject.SetActive(false);
        }
    }

    public void CompleteMinigame()
    {
        DeathManager.instance.SpawnIfDead(
            deadPlayerSpawnPoint != null ? deadPlayerSpawnPoint : transform
        );

        photonView.RPC("CompleteMinigameRPC", RpcTarget.AllBuffered);
    }

    [PunRPC]
    public void CompleteMinigameRPC()
    {
        OnMinigameCompleted?.Invoke();

        ikeaZone.gameObject.SetActive(false);
        ikeaZone.SetZoneState(ZoneStatus.Completed);

        mazeZone.gameObject.SetActive(true);
        mazeZone.SetZoneState(ZoneStatus.InProgress);

        mazeMinigame.StartMinigame();
    }

    public void StartMinigame()
    {
        foreach (var item in droppedItemsInIkea)
        {
            item.gameObject.SetActive(true);
        }

        exitDoor.enabled = true;

        exitDoor.OnDoorOpen += () =>
        {
            CompleteMinigame();
        };
    }
}
