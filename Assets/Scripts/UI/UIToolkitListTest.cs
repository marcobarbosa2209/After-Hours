using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UIToolkitListTest : MonoBehaviour
{
    [SerializeField]
    private VisualTreeAsset _roomListItemTemplate;

    private UIDocument _document;
    private ListView _listView;

    private List<RoomListData> _roomListData = new List<RoomListData>();

    private void Awake()
    {
        _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError("UIDocument not found on this GameObject");
        }
    }

    private void OnEnable()
    {
        var root = _document.rootVisualElement;

        _listView = root.Q<ListView>("CR-RoomListView");

        if (_listView == null)
        {
            Debug.LogError("ListView not found on this GameObject");
        }

        _roomListData.Clear();
        _roomListData.Add(
            new RoomListData
            {
                name = "Room 1",
                playerCount = 2,
                isPrivate = false,
            }
        );
        _roomListData.Add(
            new RoomListData
            {
                name = "Room 2",
                playerCount = 4,
                isPrivate = true,
            }
        );
        _roomListData.Add(
            new RoomListData
            {
                name = "Room 3",
                playerCount = 1,
                isPrivate = false,
            }
        );

        _listView.itemsSource = _roomListData;

        _listView.makeItem = () =>
        {
            var _newListEntry = _roomListItemTemplate.Instantiate();

            var label = _newListEntry.Q<Label>("RLI-RoomName");
            var itemCount = _newListEntry.Q<Label>("RLI-PlayerCount");

            return _newListEntry;
        };

        _listView.bindItem = (itemElement, itemIndex) =>
        {
            var data = _roomListData[itemIndex];
            var label = itemElement.Q<Label>("RLI-RoomName");
            var itemCount = itemElement.Q<Label>("RLI-PlayerCount");
            label.text = data.name;
            itemCount.text = $"{data.playerCount}/4";

            if (data.isPrivate)
            {
                itemElement.Q("RLI-RoomLocked").style.display = DisplayStyle.Flex;
                itemElement.Q("RLI-RoomUnlocked").style.display = DisplayStyle.None;
            }
            else
            {
                itemElement.Q("RLI-RoomLocked").style.display = DisplayStyle.None;
                itemElement.Q("RLI-RoomUnlocked").style.display = DisplayStyle.Flex;
            }

            itemElement.Q<Button>("RLI-JoinButton").clicked += () => JoinRoom(data.name);
        };
    }

    private void JoinRoom(string roomName)
    {
        Debug.Log($"Joining room: {roomName}");
    }
}

public class RoomListData
{
    public string name;
    public int playerCount;
    public bool isPrivate;
}
