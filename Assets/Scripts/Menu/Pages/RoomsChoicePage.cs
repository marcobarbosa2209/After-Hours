using UnityEngine;
using UnityEngine.UIElements;

public class RoomsChoicePage : LobbyPage
{
    [SerializeField]
    private LobbyPage _titleScreenPage;

    [SerializeField]
    private LobbyPage _createPublicRoomPage;

    [SerializeField]
    private LobbyPage _createRoomPage;

    [SerializeField]
    private LobbyPage _chooseRoomPage;

    protected override void Awake()
    {
        _containerName = "CS-Container";
        base.Awake();
    }

    protected override void BindElements()
    {
        var root = _document.rootVisualElement;
        var publicBtn = root.Q<Button>("CS-PublicButton");
        var privateBtn = root.Q<Button>("CS-PrivateButton");
        var findBtn = root.Q<Button>("CS-FindButton");
        var backBtn = root.Q<Button>("CS-BackButton");

        if (publicBtn != null)
        {
            publicBtn.clicked += () => TransitionInto(_createPublicRoomPage);
        }

        if (privateBtn != null)
        {
            privateBtn.clicked += () => TransitionInto(_createRoomPage);
        }

        if (findBtn != null)
        {
            findBtn.clicked += () => TransitionInto(_chooseRoomPage);
        }

        if (backBtn != null)
        {
            backBtn.clicked += () => TransitionInto(_titleScreenPage);
        }
    }
}
