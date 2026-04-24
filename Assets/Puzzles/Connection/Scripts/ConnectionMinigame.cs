using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ConnectionMinigame : MonoBehaviourPunCallbacks, IMinigame
{
  [Header("Minigame Setup")]
  public MinigameZone connectionZone;
  public MinigameDoor exitDoor;
  public MinigameDoor enterDoor;

  public Transform deadPlayerSpawnPoint;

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
    connectionZone.OnAllPlayersEntered += StartMinigame;
    connectionZone.OnZoneStateChanged += OnZoneStateChanged;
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
    enterDoor.Lock();

    connectionZone.SetZoneState(ZoneStatus.Completed);
    connectionZone.gameObject.SetActive(false);

    exitDoor.doorScript.SemiOpenDoor();
  }

  public void StartMinigame()
  {
    CompleteMinigame();
  }
}