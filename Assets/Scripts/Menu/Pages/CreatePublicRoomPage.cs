using UnityEngine;
using UnityEngine.UIElements;

public class CreatePublicRoomPage : LobbyPage
{
    [SerializeField]
    private LobbyPage _roomsChoicePage;

    protected override void Awake()
    {
        _containerName = "CPR-Container";
        base.Awake();
    }

    private string _roomName;

    protected override void BindElements()
    {
        var root = _document.rootVisualElement;
        var backBtn = root.Q<Button>("CPR-BackButton");
        var createBtn = root.Q<Button>("CPR-CreateButton");
        var roomNameInput = root.Q<TextField>("CPR-RoomNameTextField");

        if (backBtn != null)
        {
            backBtn.clicked += () => TransitionInto(_roomsChoicePage);
        }

        if (createBtn != null)
        {
            createBtn.clicked += () =>
            {
                Debug.Log($"Create Public Room Clicked. Name: {_roomName}");
                if (!string.IsNullOrEmpty(_roomName))
                {
                    RoomManager.instance.CreateRoom(_roomName, true, null);
                }
                else
                {
                    Debug.LogWarning("Room name cannot be empty.");
                }
            };
        }

        if (roomNameInput != null)
        {
            roomNameInput.RegisterValueChangedCallback(
                (e) =>
                {
                    _roomName = e.newValue;
                }
            );
        }
    }
}
