using System;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoomManager : MonoBehaviourPunCallbacks
{
    public static RoomManager instance;

    [SerializeField]
    GameObject player;

    [Space(height: 15)]
    [SerializeField]
    Transform spawnPosition;

    public event Action<Player> onPlayerLeft,
        onPlayerEntered,
        onMasterClientSwitched;
    public event Action<Player, Hashtable> onPlayerPropertiesUpdated;

    void Awake()
    {
        Debug.Log("Debugging Death Respawn: RoomManager.Awake - Start");
        if (instance == null)
        {
            Debug.Log(
                "Debugging Death Respawn: RoomManager.Awake - instance is null, setting instance"
            );
            instance = this;
            Debug.Log("Debugging Death Respawn: RoomManager.Awake - DontDestroyOnLoad");
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Debug.Log(
                "Debugging Death Respawn: RoomManager.Awake - instance exists, destroying gameObject"
            );
            Destroy(gameObject);
        }
        Debug.Log("Debugging Death Respawn: RoomManager.Awake - End");
    }

    public void CreateRoom(string roomName, bool isPublic, string password = null)
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.CreateRoom - Start. Name: {roomName}, Public: {isPublic}, Password: {password}"
        );
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("[RoomManager] Not connected to Photon yet. Please wait.");
            Debug.Log(
                "Debugging Death Respawn: RoomManager.CreateRoom - Not connected to Photon, returning"
            );
            return;
        }

        if (RoomList.Instance.cachedRoomList.Exists(r => r.Name == roomName))
        {
            Debug.LogWarning(
                "[RoomManager] Room with this name already exists. Choose a different name."
            );
            Debug.Log("Debugging Death Respawn: RoomManager.CreateRoom - Room exists, returning");
            return;
        }

        if (isPublic)
        {
            Debug.Log("Debugging Death Respawn: RoomManager.CreateRoom - Creating public room");
            RoomOptions options = new RoomOptions
            {
                MaxPlayers = 4,
                IsVisible = true,
                IsOpen = true,
            };

            PhotonNetwork.CreateRoom(roomName, options);
            Debug.Log(
                "Debugging Death Respawn: RoomManager.CreateRoom - Called PhotonNetwork.CreateRoom (public)"
            );
        }
        else if (!isPublic && password != null)
        {
            Debug.Log("Debugging Death Respawn: RoomManager.CreateRoom - Creating private room");
            Hashtable customRoomProperties = new Hashtable { { "password", password } };

            RoomOptions privateRoomOptions = new RoomOptions
            {
                MaxPlayers = 4,
                IsVisible = true,
                IsOpen = true,
                CustomRoomProperties = customRoomProperties,
                CustomRoomPropertiesForLobby = new string[] { "password" },
            };

            PhotonNetwork.CreateRoom(roomName, privateRoomOptions);
            Debug.Log(
                "Debugging Death Respawn: RoomManager.CreateRoom - Called PhotonNetwork.CreateRoom (private)"
            );
        }
        Debug.Log("Debugging Death Respawn: RoomManager.CreateRoom - End");
    }

    public string roomNameToJoin = "";

    public void ChangeRoomNameToJoin(string newName)
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.ChangeRoomNameToJoin - Start. NewName: {newName}"
        );
        roomNameToJoin = newName;
        Debug.Log("Debugging Death Respawn: RoomManager.ChangeRoomNameToJoin - End");
    }

    public void JoinRoomButtonPressed()
    {
        Debug.Log("Debugging Death Respawn: RoomManager.JoinRoomButtonPressed - Start");
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("[RoomManager] Not connected to Photon yet. Please wait.");
            Debug.Log(
                "Debugging Death Respawn: RoomManager.JoinRoomButtonPressed - Not connected, returning"
            );
            return;
        }

        Debug.Log(
            $"Debugging Death Respawn: RoomManager.JoinRoomButtonPressed - Joining room: {roomNameToJoin}"
        );
        PhotonNetwork.JoinRoom(roomNameToJoin);
        Debug.Log("Debugging Death Respawn: RoomManager.JoinRoomButtonPressed - End");
    }

    public override void OnJoinedRoom()
    {
        Debug.Log("Debugging Death Respawn: RoomManager.OnJoinedRoom - Start");
        base.OnJoinedRoom();
        Debug.Log("[RoomManager] OnJoinedRoom -> joined room: " + PhotonNetwork.CurrentRoom.Name);
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.OnJoinedRoom - Joined room: {PhotonNetwork.CurrentRoom.Name}"
        );

        PhotonNetwork.NickName = PlayerPrefs.GetString(
            "playerNickname",
            "user" + UnityEngine.Random.Range(1000, 9999)
        );
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.OnJoinedRoom - Set NickName to: {PhotonNetwork.NickName}"
        );

        Debug.Log(
            "Debugging Death Respawn: RoomManager.OnJoinedRoom - Calling LobbyManager.StartCharacterSelection"
        );
        LobbyManager.instance.StartCharacterSelection();
        Debug.Log("Debugging Death Respawn: RoomManager.OnJoinedRoom - End");
    }

    public void LoadGameScene()
    {
        Debug.Log("Debugging Death Respawn: RoomManager.LoadGameScene - Start");
        PhotonNetwork.AutomaticallySyncScene = true;
        Debug.Log(
            "Debugging Death Respawn: RoomManager.LoadGameScene - AutomaticallySyncScene set to true"
        );

        Debug.Log("[RoomManager] Going to load level.");
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.LoadGameScene - Loading level: {GameManager.instance.mainSceneName}"
        );
        PhotonNetwork.LoadLevel(GameManager.instance.mainSceneName);
        Debug.Log("Debugging Death Respawn: RoomManager.LoadGameScene - End");
    }

    public void LeaveRoom()
    {
        Debug.Log("Debugging Death Respawn: RoomManager.LeaveRoom - Start");
        if (PhotonNetwork.InRoom)
        {
            Debug.Log("Debugging Death Respawn: RoomManager.LeaveRoom - InRoom is true, leaving");
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            Debug.Log("Debugging Death Respawn: RoomManager.LeaveRoom - InRoom is false");
        }
        Debug.Log("Debugging Death Respawn: RoomManager.LeaveRoom - End");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.OnJoinRoomFailed - Start. Code: {returnCode}, Msg: {message}"
        );
        base.OnJoinRoomFailed(returnCode, message);
        Debug.LogError($"[RoomManager] Join failed: {returnCode} - {message}");
        Debug.Log("Debugging Death Respawn: RoomManager.OnJoinRoomFailed - End");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.Log($"Debugging Death Respawn: RoomManager.OnDisconnected - Start. Cause: {cause}");
        base.OnDisconnected(cause);
        Debug.LogError("[RoomManager] Disconnected: " + cause);
        Debug.Log("Debugging Death Respawn: RoomManager.OnDisconnected - End");
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.OnPlayerLeftRoom - Start. Player: {otherPlayer.NickName}"
        );
        base.OnPlayerLeftRoom(otherPlayer);
        onPlayerLeft?.Invoke(otherPlayer);
        Debug.Log("Debugging Death Respawn: RoomManager.OnPlayerLeftRoom - Invoked onPlayerLeft");
        Debug.Log("Debugging Death Respawn: RoomManager.OnPlayerLeftRoom - End");
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.OnPlayerEnteredRoom - Start. Player: {newPlayer.NickName}"
        );
        base.OnPlayerEnteredRoom(newPlayer);
        onPlayerEntered?.Invoke(newPlayer);
        Debug.Log(
            "Debugging Death Respawn: RoomManager.OnPlayerEnteredRoom - Invoked onPlayerEntered"
        );
        Debug.Log("Debugging Death Respawn: RoomManager.OnPlayerEnteredRoom - End");
    }

    public override void OnPlayerPropertiesUpdate(
        Player targetPlayer,
        ExitGames.Client.Photon.Hashtable changedProps
    )
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.OnPlayerPropertiesUpdate - Start. Player: {targetPlayer.NickName}"
        );
        base.OnPlayerPropertiesUpdate(targetPlayer, changedProps);
        onPlayerPropertiesUpdated?.Invoke(targetPlayer, changedProps);
        Debug.Log(
            "Debugging Death Respawn: RoomManager.OnPlayerPropertiesUpdate - Invoked onPlayerPropertiesUpdated"
        );
        Debug.Log("Debugging Death Respawn: RoomManager.OnPlayerPropertiesUpdate - End");
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomManager.OnMasterClientSwitched - Start. NewMaster: {newMasterClient.NickName}"
        );
        base.OnMasterClientSwitched(newMasterClient);
        onMasterClientSwitched?.Invoke(newMasterClient);
        Debug.Log(
            "Debugging Death Respawn: RoomManager.OnMasterClientSwitched - Invoked onMasterClientSwitched"
        );
        Debug.Log("Debugging Death Respawn: RoomManager.OnMasterClientSwitched - End");
    }

    public void DestroyItem(GameObject itemGo)
    {
        Debug.Log($"Debugging Death Respawn: RoomManager.DestroyItem - Start. Item: {itemGo.name}");
        PhotonNetwork.Destroy(itemGo);
        Debug.Log("Debugging Death Respawn: RoomManager.DestroyItem - End");
    }
}
