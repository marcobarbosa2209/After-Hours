using UnityEngine;
using UnityEngine.UIElements;

public class TitleScreenPage : LobbyPage
{
    [SerializeField]
    private LobbyPage _roomsChoicePage;

    protected override void Awake()
    {
        _containerName = "TS-Container";
        base.Awake();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (_document != null)
        {
            _document.rootVisualElement.RegisterCallback<ClickEvent>(evt =>
            {
                Debug.Log(
                    $"[TitleScreenPage] Click detected on: {evt.target.GetType().Name} (Name: {(evt.target as VisualElement)?.name})"
                );
            });
        }
    }

    protected override void BindElements()
    {
        Debug.Log($"[TitleScreenPage] BindButtons called on {gameObject.name}");
        var root = _document.rootVisualElement;
        var startBtn = root.Q<Button>("TS-StartButton");
        var exitBtn = root.Q<Button>("TS-ExitButton");

        if (startBtn != null)
        {
            Debug.Log("[TitleScreenPage] Start button found, binding click.");
            startBtn.clicked += () =>
            {
                Debug.Log("[TitleScreenPage] Start button clicked!");
                TransitionInto(_roomsChoicePage);
            };
        }
        else
        {
            Debug.LogError("[TitleScreenPage] Start button NOT found!");
        }

        if (exitBtn != null)
        {
            exitBtn.clicked += () => Application.Quit();
        }
    }
}
