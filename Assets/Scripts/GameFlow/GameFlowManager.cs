using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class GameFlowManager : MonoBehaviourPunCallbacks
{
    public static GameFlowManager Instance { get; private set; }

    private HashSet<int> activePlayers = new HashSet<int>();

    public int TotalActivePlayers => activePlayers.Count;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        UpdateActivePlayers();
    }

    public void LockRoom()
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        Debug.Log("[FLOW] 🔒  Sala trancada — nenhum jogador novo poderá entrar.");
    }

    public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
    {
        UpdateActivePlayers();
    }

    public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
    {
        UpdateActivePlayers();
    }

    private void UpdateActivePlayers()
    {
        activePlayers.Clear();
        foreach (var player in PhotonNetwork.PlayerList)
        {
            activePlayers.Add(player.ActorNumber);
        }

        Debug.Log($"GameFlow: {activePlayers.Count} jogadores ativos");
    }

    public bool IsPlayerActive(int actorNumber)
    {
        return activePlayers.Contains(actorNumber);
    }
}
