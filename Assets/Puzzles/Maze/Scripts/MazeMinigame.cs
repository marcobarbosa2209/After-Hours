using System;
using System.Collections.Generic;
using AfterHours;
using Photon.Pun;
using UnityEngine;

public class MazeMinigame : MonoBehaviourPunCallbacks, IMinigame
{
    [Header("Minigame Setup")]
    public MinigameZone mazeZone;
    public MinigameZone nextZone;

    [Header("Maze Specific")]
    [SerializeField]
    List<Transform> playerSpawnPoints;

    [SerializeField]
    GameObject trapdoor;

    [SerializeField]
    MazeKeypad mazeKeypad;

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

    private void Start()
    {
        mazeKeypad.OnComplete += CompleteMinigame;
        mazeZone.OnZoneStateChanged += OnZoneStateChanged;
    }

    public void CompleteMinigame()
    {
        DeathManager.instance.SpawnIfDead(
            deadPlayerSpawnPoint != null ? deadPlayerSpawnPoint : trapdoor.transform
        );
        photonView.RPC("CompleteMinigameRPC", RpcTarget.AllBuffered);
    }

    [PunRPC]
    public void CompleteMinigameRPC()
    {
        Debug.Log("Maze Minigame Completed!");

        OnMinigameCompleted?.Invoke();

        mazeZone.SetZoneState(ZoneStatus.Completed);
        mazeZone.gameObject.SetActive(false);

        nextZone.gameObject.SetActive(true);
        nextZone.SetZoneState(ZoneStatus.InProgress);

        trapdoor.GetComponent<Animator>().SetTrigger("Open");
    }

    public void StartMinigame()
    {
        mazeZone.SetZoneState(ZoneStatus.InProgress);
        mazeZone.gameObject.SetActive(true);

        FindSpawnPlayerForLocalPlayer();
    }

    public void FindSpawnPlayerForLocalPlayer()
    {
        if (playerSpawnPoints.Count == 0)
        {
            return;
        }

        int randomIndex = UnityEngine.Random.Range(0, playerSpawnPoints.Count);

        Transform spawnPoint = playerSpawnPoints[randomIndex];

        FindFirstObjectByType<FPController>().transform.position = spawnPoint.position;

        playerSpawnPoints.RemoveAt(randomIndex);
    }
}
