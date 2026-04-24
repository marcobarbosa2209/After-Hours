using UnityEngine;
using UnityEngine.UIElements;

public class CreateRoomPage : LobbyPage
{
    [SerializeField]
    private LobbyPage _roomsChoicePage;

    protected override void Awake()
    {
        _containerName = "CR-Container";
        base.Awake();
    }

    private string _roomName;
    private string _roomPassword;

    protected override void BindElements()
    {
        var root = _document.rootVisualElement;
        var backBtn = root.Q<Button>("CR-BackButton");
        var createBtn = root.Q<Button>("CR-CreateButton");
        var roomNameInput = root.Q<TextField>("CR-RoomNameTextField");
        var roomPasswordInput = root.Q<TextField>("CR-RoomPasswordTextField");

        if (backBtn != null)
        {
            backBtn.clicked += () => TransitionInto(_roomsChoicePage);
        }

        if (createBtn != null)
        {
            createBtn.clicked += () =>
            {
                Debug.Log(
                    $"Create Private Room Clicked. Name: {_roomName}, Password: {_roomPassword}"
                );
                if (!string.IsNullOrEmpty(_roomName) && !string.IsNullOrEmpty(_roomPassword))
                {
                    RoomManager.instance.CreateRoom(_roomName, false, _roomPassword);
                }
                else
                {
                    Debug.LogWarning("Room name or password cannot be empty.");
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

        if (roomPasswordInput != null)
        {
            roomPasswordInput.RegisterValueChangedCallback(
                (e) =>
                {
                    _roomPassword = e.newValue;
                }
            );
        }
    }
}
