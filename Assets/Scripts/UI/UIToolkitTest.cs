using UnityEngine;
using UnityEngine.UIElements;

public class UIToolkitTest : MonoBehaviour
{
    private UIDocument _uiDocument;

    private Button _createButton;
    private Button _backButton;

    private TextField _roomNameTextField;

    private void Awake()
    {
        _uiDocument = GetComponent<UIDocument>();

        if (_uiDocument == null)
        {
            Debug.LogError("UIDocument not found on this GameObject");
        }
    }

    private void OnEnable()
    {
        VisualElement root = _uiDocument.rootVisualElement;

        _createButton = root.Q<Button>("CPR-CreateRoomButton");
        _backButton = root.Q<Button>("CPR-BackButton");

        _roomNameTextField = root.Q<TextField>("CPR-RoomNameTextField");

        if (_createButton != null)
        {
            _createButton.clicked += CreateRoomButtonPressed;
        }

        if (_backButton != null)
        {
            _backButton.clicked += BackButtonPressed;
        }

        if (_roomNameTextField != null)
        {
            _roomNameTextField.RegisterCallback<ChangeEvent<string>>(OnNameChanged);
        }
    }

    private void OnDisable()
    {
        if (_createButton != null)
        {
            _createButton.clicked -= CreateRoomButtonPressed;
        }

        if (_backButton != null)
        {
            _backButton.clicked -= BackButtonPressed;
        }

        if (_roomNameTextField != null)
        {
            _roomNameTextField.UnregisterCallback<ChangeEvent<string>>(OnNameChanged);
        }
    }

    private void CreateRoomButtonPressed()
    {
        Debug.Log("Create Room Button Pressed");
        _uiDocument.rootVisualElement.style.opacity = 0;
    }

    private void BackButtonPressed()
    {
        Debug.Log("Back Button Pressed");
        _uiDocument.rootVisualElement.style.opacity = 1;
    }

    private void OnNameChanged(ChangeEvent<string> e)
    {
        Debug.Log("Name Changed: " + e.newValue);
    }
}
