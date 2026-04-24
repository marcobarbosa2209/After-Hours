using System.Linq;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UIElements;

public class RoomPasswordPage : LobbyPage
{
    [SerializeField]
    private LobbyPage _chooseRoomPage;

    private string _targetRoomName;
    private string _enteredPassword;

    public void Setup(string roomName)
    {
        _targetRoomName = roomName;
    }

    protected override void Awake()
    {
        _containerName = "RP-Container";
        base.Awake();
    }

    protected override void BindElements()
    {
        var root = _document.rootVisualElement;
        var backBtn = root.Q<Button>("RP-BackButton");
        var joinBtn = root.Q<Button>("RP-JoinButton");
        var passwordInput = root.Q<TextField>("RP-PasswordTextField");

        if (backBtn != null)
        {
            backBtn.clicked += () => TransitionInto(_chooseRoomPage);
        }

        if (joinBtn != null)
        {
            joinBtn.clicked += () =>
            {
                Debug.Log(
                    $"Attempting to join room: {_targetRoomName} with password: {_enteredPassword}"
                );

                if (RoomList.Instance != null)
                {
                    var room = RoomList.Instance.cachedRoomList.FirstOrDefault(r =>
                        r.Name == _targetRoomName
                    );
                    if (room != null)
                    {
                        if (room.CustomProperties.ContainsKey("password"))
                        {
                            string roomPassword = room.CustomProperties["password"].ToString();
                            if (_enteredPassword == roomPassword)
                            {
                                Debug.Log("Password correct. Joining room.");
                                RoomList.Instance.JoinRoomByName(_targetRoomName);
                            }
                            else
                            {
                                Debug.LogWarning("Incorrect password.");
                                // TODO: Show error message to user
                            }
                        }
                        else
                        {
                            Debug.LogWarning(
                                "Room does not have a password, but we are in password page. Joining anyway."
                            );
                            RoomList.Instance.JoinRoomByName(_targetRoomName);
                        }
                    }
                    else
                    {
                        Debug.LogError("Room not found in cached list.");
                    }
                }
            };
        }

        if (passwordInput != null)
        {
            passwordInput.RegisterValueChangedCallback(
                (e) =>
                {
                    _enteredPassword = e.newValue;
                }
            );
        }
    }
}
