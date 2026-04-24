using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class RoomList : MonoBehaviourPunCallbacks
{
    public static RoomList Instance;

    public GameObject noRoomsText;

    public Action<RoomListState> OnStateChanged;
    public Action<List<RoomInfo>> OnRoomsUpdated;
    private RoomListState _currentState;
    public RoomListState CurrentState
    {
        get => _currentState;
        private set
        {
            _currentState = value;
            OnStateChanged?.Invoke(_currentState);
        }
    }

    private void Awake()
    {
        Debug.Log("Debugging Death Respawn: RoomList.Awake - Start");
        if (Instance == null)
        {
            Debug.Log(
                "Debugging Death Respawn: RoomList.Awake - Instance is null, setting Instance"
            );
            Instance = this;
        }
        else
        {
            Debug.Log(
                "Debugging Death Respawn: RoomList.Awake - Instance exists, destroying gameObject"
            );
            Destroy(gameObject);
        }
        Debug.Log("Debugging Death Respawn: RoomList.Awake - End");
    }

    [Header("UI")]
    [SerializeField]
    Transform roomListParent;

    [SerializeField]
    GameObject roomListItemPrefab;

    public List<RoomInfo> cachedRoomList = new List<RoomInfo>();

    [SerializeField]
    private List<SerializableRoomInfo> _debugRoomList = new List<SerializableRoomInfo>();

    [System.Serializable]
    public struct SerializableRoomInfo
    {
        public string Name;
        public int PlayerCount;
        public int MaxPlayers;
        public bool IsOpen;
        public bool IsVisible;
        public bool HasPassword;

        public SerializableRoomInfo(RoomInfo info)
        {
            Name = info.Name;
            PlayerCount = info.PlayerCount;
            MaxPlayers = info.MaxPlayers;
            IsOpen = info.IsOpen;
            IsVisible = info.IsVisible;
            HasPassword = info.CustomProperties.ContainsKey("password");
        }
    }

    IEnumerator Start()
    {
        Debug.Log("Debugging Death Respawn: RoomList.Start - Start");
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.Log("[RoomList] Connecting to Photon...");
            Debug.Log("Debugging Death Respawn: RoomList.Start - Connecting to Photon");
            PhotonNetwork.ConnectUsingSettings();

            LobbyManager.instance.connectingText.text = "Connecting to server...";
            CurrentState = RoomListState.Connecting;
            Debug.Log("Debugging Death Respawn: RoomList.Start - Set connecting text");

            float timeout = 15f;
            float t0 = Time.time;
            Debug.Log(
                $"Debugging Death Respawn: RoomList.Start - Waiting for connection. Timeout: {timeout}, StartTime: {t0}"
            );
            while (!PhotonNetwork.IsConnectedAndReady && Time.time - t0 < timeout)
            {
                if (CurrentState == RoomListState.Error)
                {
                    Debug.Log(
                        "Debugging Death Respawn: RoomList.Start - Error state detected during wait, breaking."
                    );
                    yield break;
                }
                yield return null;
            }

            if (!PhotonNetwork.IsConnectedAndReady)
            {
                Debug.LogError(
                    "[RoomList] Connection to Photon timed out or failed. Check PhotonServerSettings AppIdRealtime and your internet."
                );
                Debug.Log("Debugging Death Respawn: RoomList.Start - Connection timed out");
                LobbyManager.instance.connectingText.text = "Connection Timed Out";
                CurrentState = RoomListState.Error;
                yield break;
            }
        }

        if (CurrentState == RoomListState.Error)
        {
            Debug.Log(
                "Debugging Death Respawn: RoomList.Start - Error state detected after wait, aborting."
            );
            yield break;
        }

        Debug.Log(
            $"[RoomList] Connected to Photon and ready — joining lobby. State: {PhotonNetwork.NetworkClientState}"
        );
        Debug.Log("Debugging Death Respawn: RoomList.Start - Connected, joining lobby");
        LobbyManager.instance.connectingText.text = "Connecting to lobby...";
        PhotonNetwork.JoinLobby();
        CurrentState = RoomListState.Lobby;
        Debug.Log("Debugging Death Respawn: RoomList.Start - End");
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log("Debugging Death Respawn: RoomList.OnConnectedToMaster - Start");
        base.OnConnectedToMaster();
        Debug.Log("[RoomList] OnConnectedToMaster -> JoinLobby()");
        Debug.Log("Debugging Death Respawn: RoomList.OnConnectedToMaster - Joining Lobby");
        PhotonNetwork.JoinLobby();
        StartCoroutine(HideConnectingText());
        CurrentState = RoomListState.Lobby;
        Debug.Log("Debugging Death Respawn: RoomList.OnConnectedToMaster - End");
    }

    IEnumerator HideConnectingText()
    {
        Debug.Log("Debugging Death Respawn: RoomList.HideConnectingText - Start");
        LobbyManager.instance.connectingText.text = "Connected to server!";
        yield return new WaitForSeconds(1);
        LobbyManager.instance.connectingText.text = "";
        Debug.Log("Debugging Death Respawn: RoomList.HideConnectingText - End");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.Log($"Debugging Death Respawn: RoomList.OnDisconnected - Start. Cause: {cause}");
        base.OnDisconnected(cause);
        Debug.LogError($"[RoomList] OnDisconnected: {cause}");
        LobbyManager.instance.connectingText.text = $"Connection Failed: {cause}";
        CurrentState = RoomListState.Error;
        Debug.Log("Debugging Death Respawn: RoomList.OnDisconnected - End");
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        Debug.Log(
            $"Debugging Death Respawn: RoomList.OnRoomListUpdate - Start. Count: {roomList.Count}"
        );
        cachedRoomList.Clear();
        foreach (var r in roomList)
        {
            if (!r.RemovedFromList)
            {
                cachedRoomList.Add(r);
            }
        }
        Debug.Log(
            $"Debugging Death Respawn: RoomList.OnRoomListUpdate - CachedRoomList count: {cachedRoomList.Count}"
        );

        _debugRoomList.Clear();
        foreach (var r in cachedRoomList)
        {
            _debugRoomList.Add(new SerializableRoomInfo(r));
        }

        UpdateUI();
        OnRoomsUpdated?.Invoke(cachedRoomList);
        CurrentState = RoomListState.Connected;
        Debug.Log("Debugging Death Respawn: RoomList.OnRoomListUpdate - End");
    }

    void UpdateUI()
    {
        Debug.Log("Debugging Death Respawn: RoomList.UpdateUI - Start");
        if (roomListParent == null)
        {
            Debug.LogWarning("[RoomList] roomListParent is null. Skipping old UI update.");
            return;
        }

        foreach (Transform t in roomListParent)
        {
            Destroy(t.gameObject);
        }

        foreach (var room in cachedRoomList)
        {
            Debug.Log(
                $"Debugging Death Respawn: RoomList.UpdateUI - Creating item for room: {room.Name}"
            );
            GameObject roomItem = Instantiate(roomListItemPrefab, roomListParent);
            roomItem.transform.GetChild(0).GetComponent<TMPro.TextMeshProUGUI>().text = room.Name;
            roomItem.transform.GetChild(1).GetComponent<TMPro.TextMeshProUGUI>().text =
                room.PlayerCount + "/4";
            roomItem
                .transform.GetChild(2)
                .gameObject.SetActive(room.CustomProperties.ContainsKey("password"));
            roomItem
                .transform.GetChild(3)
                .gameObject.SetActive(!room.CustomProperties.ContainsKey("password"));
            roomItem.GetComponent<RoomItemButton>().RoomName = room.Name;
            roomItem.gameObject.SetActive(true);
        }

        noRoomsText.SetActive(cachedRoomList.Count == 0);
        Debug.Log(
            $"Debugging Death Respawn: RoomList.UpdateUI - noRoomsText active: {noRoomsText.activeSelf}"
        );
        Debug.Log("Debugging Death Respawn: RoomList.UpdateUI - End");
    }

    public void JoinRoomByName(string name)
    {
        Debug.Log($"Debugging Death Respawn: RoomList.JoinRoomByName - Start. Name: {name}");
        RoomManager.instance.roomNameToJoin = name;
        OnJoinRoom();
        Debug.Log("Debugging Death Respawn: RoomList.JoinRoomByName - End");
    }

    public void OnJoinRoom()
    {
        Debug.Log("Debugging Death Respawn: RoomList.OnJoinRoom - Start");
        RoomManager.instance.GetComponent<RoomManager>().JoinRoomButtonPressed();
        Debug.Log("Debugging Death Respawn: RoomList.OnJoinRoom - End");
    }
}

[Serializable]
public enum RoomListState
{
    Connecting,
    Lobby,
    Connected,
    Error,
}
