using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class SecurityMinigame : MonoBehaviourPunCallbacks, IMinigame
{
    [Header("Minigame Setup")]
    public MinigameZone securityZone;
    public SecurityDoorInteractable securityDoor;

    [SerializeField]
    private List<CameraPair> securityCamPairs;

    public event Action OnMinigameCompleted;

    [Header("End Game UI")]
    [SerializeField]
    private GameObject endGameUI;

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
        securityDoor.OnDoorUsed += CompleteMinigame;
        securityZone.OnAllPlayersEntered += StartMinigame;
        securityZone.OnZoneStateChanged += OnZoneStateChanged;
    }

    public void CompleteMinigame()
    {
        Debug.Log("[SECURITY MINIGAME] CompleteMinigame called");
        photonView.RPC("CompleteMinigameRPC", RpcTarget.AllBuffered);
    }

    [PunRPC]
    public void CompleteMinigameRPC()
    {
        Debug.Log("Security Minigame Completed!");

        OnMinigameCompleted?.Invoke();

        securityZone.SetZoneState(ZoneStatus.Completed);
        securityZone.gameObject.SetActive(false);

        foreach (var pair in securityCamPairs)
        {
            pair.camera.gameObject.SetActive(false);
            pair.gameObject.SetActive(false);
        }

        GameManager.instance.SetPaused(true);

        endGameUI.SetActive(true);
    }

    public void StartMinigame()
    {
        StartCoroutine(SecurityCamRoutine());
    }

    IEnumerator SecurityCamRoutine()
    {
        while (true)
        {
            foreach (var pair in securityCamPairs)
            {
                pair.camera.gameObject.SetActive(true);
                pair.gameObject.SetActive(true);

                yield return new WaitForSeconds(12f);

                pair.camera.gameObject.SetActive(false);
                pair.gameObject.SetActive(false);
            }
        }
    }
}
