using System;
using UnityEngine;
using UnityEngine.UIElements;

public class DeathScreen : MonoBehaviour
{
    [SerializeField]
    private UIDocument _document;

    public event Action OnGiveUp;
    public event Action OnCancelGiveUp;

    private Button _giveUpButton;
    private Label _giveUpButtonText;
    private Label _giveUpCountText;

    private bool _hasGivenUp = false;

    private void OnEnable()
    {
        if (_document == null)
            _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError("[DeathScreen] UIDocument is missing!");
            return;
        }

        var root = _document.rootVisualElement;
        if (root == null)
            return;

        _giveUpButton = root.Q<Button>("DS-GiveUpButton");
        _giveUpButtonText = root.Q<Label>("DS-GiveUpButtonText");
        _giveUpCountText = root.Q<Label>("DS-GiveUpCountText");

        if (_giveUpButton != null)
        {
            _giveUpButton.clicked -= HandleGiveUpToggle;
            _giveUpButton.clicked += HandleGiveUpToggle;
        }

        // Initialize state
        UpdateUIState();
    }

    private void HandleGiveUpToggle()
    {
        if (_hasGivenUp)
        {
            // Currently given up, so action is to Cancel
            OnCancelGiveUp?.Invoke();
            _hasGivenUp = false;
        }
        else
        {
            // Currently not given up, so action is to Give Up
            OnGiveUp?.Invoke();
            _hasGivenUp = true;
        }
        UpdateUIState();
    }

    private void UpdateUIState()
    {
        if (_giveUpButtonText != null)
        {
            _giveUpButtonText.text = _hasGivenUp ? "CANCEL" : "GIVE UP";
            _giveUpButtonText.style.color = _hasGivenUp
                ? new StyleColor(new Color(1f, 0.3f, 0.3f, 1f)) // Reddish for Cancel
                : new StyleColor(new Color(1f, 1f, 1f, 0.71f)); // Original whiteish
        }
    }

    public void SetGiveUpState(bool givenUp)
    {
        _hasGivenUp = givenUp;
        UpdateUIState();
    }

    public void UpdateGiveUpCount(int count, int total)
    {
        if (_giveUpCountText != null)
        {
            _giveUpCountText.text = $"GIVE UP : {count}/{total}";
        }
    }

    public void Show()
    {
        if (_document != null)
            _document.sortingOrder = 999; // Ensure it's on top
        gameObject.SetActive(true);

        // Reset state when showing fresh?
        // Logic in DeathManager might handle persistence, but usually we want to sync with actual state.
        // DeathManager should call SetGiveUpState based on its internal state.
    }

    public void Hide()
    {
        if (_document != null)
            _document.sortingOrder = -1;
        gameObject.SetActive(false);
    }
}
