using System.Collections.Generic;
using System.Linq;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UIElements;

public class ChooseRoomPage : LobbyPage
{
    [SerializeField]
    private LobbyPage _roomsChoicePage;

    [SerializeField]
    private RoomPasswordPage _roomPasswordPage;

    [SerializeField]
    private VisualTreeAsset _roomListItemTemplate;

    private ListView _roomListView;
    private Label _noRoomsLabel;
    private List<RoomInfo> _allRooms = new List<RoomInfo>();
    private List<RoomInfo> _displayedRooms = new List<RoomInfo>();
    private string _currentSearchText = "";

    protected override void Awake()
    {
        _containerName = "CHR-Container";
        base.Awake();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (RoomList.Instance != null)
        {
            RoomList.Instance.OnRoomsUpdated += UpdateRoomList;
            UpdateRoomList(RoomList.Instance.cachedRoomList);
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (RoomList.Instance != null)
        {
            RoomList.Instance.OnRoomsUpdated -= UpdateRoomList;
        }
    }

    protected override void BindElements()
    {
        var root = _document.rootVisualElement;
        var backBtn = root.Q<Button>("CHR-BackButton");
        var searchInput = root.Q<TextField>("CHR-SearchTextField");
        _roomListView = root.Q<ListView>("CHR-RoomListView");
        _noRoomsLabel = root.Q<Label>("CHR-NoRoomsLabel");

        InitializeListView();

        if (backBtn != null)
        {
            backBtn.clicked += () => TransitionInto(_roomsChoicePage);
        }

        if (searchInput != null)
        {
            searchInput.RegisterValueChangedCallback(evt =>
            {
                _currentSearchText = evt.newValue;
                FilterRooms();
            });
        }
    }

    private void InitializeListView()
    {
        if (_roomListView == null)
        {
            Debug.LogError("[ChooseRoomPage] _roomListView is null!");
            return;
        }
        if (_roomListItemTemplate == null)
        {
            Debug.LogError(
                "[ChooseRoomPage] _roomListItemTemplate is null! Please assign it in the Inspector."
            );
            return;
        }

        Debug.Log("[ChooseRoomPage] Initializing ListView...");

        _roomListView.itemsSource = _displayedRooms;
        _roomListView.makeItem = () => _roomListItemTemplate.Instantiate();

        _roomListView.bindItem = (element, index) =>
        {
            if (index < 0 || index >= _displayedRooms.Count)
                return;

            var room = _displayedRooms[index];
            var roomNameLabel = element.Q<Label>("RLI-RoomName");
            var playerCountLabel = element.Q<Label>("RLI-PlayerCount");
            var joinBtn = element.Q<Button>("RLI-JoinButton");
            var lockedIcon = element.Q("RLI-RoomLocked");
            var unlockedIcon = element.Q("RLI-RoomUnlocked");

            if (roomNameLabel != null)
                roomNameLabel.text = room.Name;
            if (playerCountLabel != null)
                playerCountLabel.text = $"{room.PlayerCount}/{room.MaxPlayers}";

            bool isPrivate = room.CustomProperties.ContainsKey("password");
            if (lockedIcon != null)
                lockedIcon.style.display = isPrivate ? DisplayStyle.Flex : DisplayStyle.None;
            if (unlockedIcon != null)
                unlockedIcon.style.display = isPrivate ? DisplayStyle.None : DisplayStyle.Flex;

            if (joinBtn != null)
            {
                // Remove previous listener if any
                if (joinBtn.userData is System.Action previousAction)
                {
                    joinBtn.clicked -= previousAction;
                }

                // Create new listener
                System.Action newAction = () => JoinRoom(room);
                joinBtn.userData = newAction;
                joinBtn.clicked += newAction;
            }
        };
    }

    private void UpdateRoomList(List<RoomInfo> rooms)
    {
        Debug.Log($"[ChooseRoomPage] Received {rooms.Count} rooms.");
        _allRooms.Clear();
        foreach (var room in rooms)
        {
            if (!room.RemovedFromList)
            {
                _allRooms.Add(room);
            }
        }
        FilterRooms();
    }

    private void FilterRooms()
    {
        _displayedRooms.Clear();
        if (string.IsNullOrEmpty(_currentSearchText))
        {
            _displayedRooms.AddRange(_allRooms);
        }
        else
        {
            _displayedRooms.AddRange(
                _allRooms.Where(r =>
                    r.Name.IndexOf(_currentSearchText, System.StringComparison.OrdinalIgnoreCase)
                    >= 0
                )
            );
        }

        if (_roomListView != null)
        {
            Debug.Log(
                $"[ChooseRoomPage] Refreshing ListView items. Displaying {_displayedRooms.Count} rooms."
            );
            _roomListView.RefreshItems();

            bool hasRooms = _displayedRooms.Count > 0;
            _roomListView.style.visibility = hasRooms ? Visibility.Visible : Visibility.Hidden;

            if (_noRoomsLabel != null)
            {
                _noRoomsLabel.style.display = hasRooms ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }
    }

    private void JoinRoom(RoomInfo room)
    {
        Debug.Log($"[ChooseRoomPage] Attempting to join room: {room.Name}");
        if (room.CustomProperties.ContainsKey("password"))
        {
            if (_roomPasswordPage != null)
            {
                _roomPasswordPage.Setup(room.Name);
                TransitionInto(_roomPasswordPage);
            }
            else
            {
                Debug.LogError("[ChooseRoomPage] RoomPasswordPage reference is missing!");
            }
        }
        else
        {
            RoomList.Instance.JoinRoomByName(room.Name);
        }
    }
}
