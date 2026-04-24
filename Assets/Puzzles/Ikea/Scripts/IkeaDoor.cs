using AfterHours;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

public class IkeaDoor : MonoBehaviourPun
{
    public event System.Action OnDoorOpen;

    // Track ViewIDs of players near the door
    private System.Collections.Generic.HashSet<int> playersNearDoor =
        new System.Collections.Generic.HashSet<int>();

    private bool isNear = false;

    void Start()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract += OnInteract;
        }
    }

    void OnDestroy()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onInteract -= OnInteract;
        }
    }

    void OnInteract(InputValue value)
    {
        if (!value.isPressed)
            return;

        if (isNear)
        {
            Debug.Log("IkeaDoor Player pressed E and ALL players are near. Opening door.");
            UIDebugManager.instance?.Log("[IkeaDoor] Opening door via Interact");
            OnDoorOpen?.Invoke();
        }
        else
        {
            int totalPlayers =
                PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 1;
            string msg =
                $"[IkeaDoor] Cannot open. Players near: {playersNearDoor.Count}, Required: {totalPlayers}";
            Debug.Log(msg);
            UIDebugManager.instance?.Log(msg);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        UIDebugManager.instance?.Log($"[IkeaDoor] Trigger Enter: {other.name} (Tag: {other.tag})");

        if (other.CompareTag("Player"))
        {
            PhotonView playerView = other.GetComponent<PhotonView>();
            // Only the local player reports their own entry
            if (playerView != null && playerView.IsMine)
            {
                UIDebugManager.instance?.Log($"[IkeaDoor] Local Player Entered. Sending RPC.");
                photonView.RPC(
                    "RPC_SetPlayerNearDoor",
                    RpcTarget.AllBuffered,
                    playerView.ViewID,
                    true
                );
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        UIDebugManager.instance?.Log($"[IkeaDoor] Trigger Exit: {other.name} (Tag: {other.tag})");

        if (other.CompareTag("Player"))
        {
            PhotonView playerView = other.GetComponent<PhotonView>();
            // Only the local player reports their own exit
            if (playerView != null && playerView.IsMine)
            {
                UIDebugManager.instance?.Log($"[IkeaDoor] Local Player Exited. Sending RPC.");
                photonView.RPC(
                    "RPC_SetPlayerNearDoor",
                    RpcTarget.AllBuffered,
                    playerView.ViewID,
                    false
                );
            }
        }
    }

    [PunRPC]
    public void RPC_SetPlayerNearDoor(int viewID, bool isNear)
    {
        if (isNear)
        {
            if (!playersNearDoor.Contains(viewID))
            {
                playersNearDoor.Add(viewID);
                UIDebugManager.instance?.Log(
                    $"[IkeaDoor] Player {viewID} added. Count: {playersNearDoor.Count}"
                );
            }
        }
        else
        {
            if (playersNearDoor.Contains(viewID))
            {
                playersNearDoor.Remove(viewID);
                UIDebugManager.instance?.Log(
                    $"[IkeaDoor] Player {viewID} removed. Count: {playersNearDoor.Count}"
                );
            }
        }

        CheckPlayersCount();
    }

    void CheckPlayersCount()
    {
        int totalPlayers =
            PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 1;
        bool allPlayersNear = playersNearDoor.Count >= totalPlayers;

        UIDebugManager.instance?.Log(
            $"[IkeaDoor] Check: {playersNearDoor.Count}/{totalPlayers} near. All? {allPlayersNear}"
        );

        if (isNear != allPlayersNear)
        {
            isNear = allPlayersNear;
            Debug.Log(
                $"[IkeaDoor] isNear updated to: {isNear} (Players: {playersNearDoor.Count}/{totalPlayers})"
            );
        }
    }
}
