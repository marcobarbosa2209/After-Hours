using UnityEngine;
using UnityEngine.UI;

public class RoomItemButton : MonoBehaviour
{
    public string RoomName;

    public void OnButtonPressed()
    {
        LobbyManager.instance.JoinRoom(RoomName);
    }
}
