using System;
using AfterHours;
using Photon.Pun;
using UnityEngine;

public enum ZoneStatus
{
    Locked,
    InProgress,
    Completed,
}

[RequireComponent(typeof(PhotonView))]
[RequireComponent(typeof(BoxCollider))]
public class MinigameZone : MonoBehaviourPunCallbacks
{
    public ZoneStatus zoneState = ZoneStatus.Locked;
    public int _playersInZone { get; private set; } = 0;

    public event Action OnAllPlayersEntered;
    public event Action OnAllPlayersExited;

    public event Action<ZoneStatus> OnZoneStateChanged;

    public bool startCompleted = false;

    // Track ViewIDs of players in the zone
    private System.Collections.Generic.HashSet<int> playersInZone =
        new System.Collections.Generic.HashSet<int>();

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PhotonView playerView = other.GetComponent<PhotonView>();
            // Only the local player reports their own entry
            if (playerView != null && playerView.IsMine)
            {
                photonView.RPC(
                    "RPC_SetPlayerInZone",
                    RpcTarget.AllBuffered,
                    playerView.ViewID,
                    true
                );
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PhotonView playerView = other.GetComponent<PhotonView>();
            // Only the local player reports their own exit
            if (playerView != null && playerView.IsMine)
            {
                photonView.RPC(
                    "RPC_SetPlayerInZone",
                    RpcTarget.AllBuffered,
                    playerView.ViewID,
                    false
                );
            }
        }
    }

    [PunRPC]
    public void RPC_SetPlayerInZone(int viewID, bool isInZone)
    {
        if (isInZone)
        {
            if (!playersInZone.Contains(viewID))
            {
                playersInZone.Add(viewID);
            }
        }
        else
        {
            if (playersInZone.Contains(viewID))
            {
                playersInZone.Remove(viewID);
            }
        }

        _playersInZone = playersInZone.Count;
        CheckAllPlayersInZone();
    }

    public bool AreAllPlayersInZone()
    {
        int totalPlayers =
            PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 1;
        return playersInZone.Count >= totalPlayers;
    }

    public void SetZoneState(ZoneStatus newState)
    {
        zoneState = newState;
        OnZoneStateChanged?.Invoke(newState);
    }

    public void CheckAllPlayersInZone()
    {
        if (zoneState == ZoneStatus.Locked)
            return;

        if (AreAllPlayersInZone())
        {
            OnAllPlayersEntered?.Invoke();
        }
        else if (playersInZone.Count == 0)
        {
            OnAllPlayersExited?.Invoke();
        }
    }
}
