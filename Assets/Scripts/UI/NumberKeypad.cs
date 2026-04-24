using System;
using System.Collections;
using AfterHours;
using UnityEngine;
using UnityEngine.UIElements;

public class NumberKeypad : MonoBehaviour
{
    [SerializeField]
    private UIDocument _document;

    [Header("Settings")]
    [SerializeField]
    private Color defaultTextColor = Color.white;

    [SerializeField]
    private Color successColor = Color.green;

    [SerializeField]
    private Color failureColor = Color.red;

    [SerializeField]
    private float feedbackDuration = 1.0f;

    [SerializeField]
    private int maxCodeLength = 6;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip successSound;

    [SerializeField]
    private AudioClip errorSound;

    public event Action<string> OnCodeSubmitted;

    private Label _displayLabel;
    private VisualElement _keypadContainer;

    private string _currentCode = "";

    private void OnEnable()
    {
        if (_document == null)
            _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError("[NumberKeypad] UIDocument is missing!");
            return;
        }

        var root = _document.rootVisualElement;
        if (root == null)
            return;

        _displayLabel = root.Q<Label>("NUMK-Title");
        _keypadContainer = root.Q<VisualElement>("NUMK_KeypadContainer");

        if (_displayLabel != null)
        {
            UpdateDisplay();
        }

        // Bind Number Buttons
        for (int i = 0; i <= 9; i++)
        {
            int number = i; // Capture for closure
            var btn = root.Q<Button>($"NUMK-Button-{number}");
            if (btn != null)
            {
                btn.clicked -= () => HandleNumberInput(number);
                btn.clicked += () => HandleNumberInput(number);
            }
        }

        // Bind Clear Button
        var clearBtn = root.Q<Button>("NUMK-Button-Clear");
        if (clearBtn != null)
        {
            clearBtn.clicked -= HandleClear;
            clearBtn.clicked += HandleClear;
        }

        // Bind OK Button
        var okBtn = root.Q<Button>("NUMK-Button-OK");
        if (okBtn != null)
        {
            okBtn.clicked -= HandleSubmit;
            okBtn.clicked += HandleSubmit;
        }
    }

    private void HandleNumberInput(int number)
    {
        if (_currentCode.Length >= maxCodeLength)
            return;
        _currentCode += number.ToString();
        UpdateDisplay();
    }

    private void HandleClear()
    {
        _currentCode = "";
        UpdateDisplay();
    }

    private void HandleSubmit()
    {
        OnCodeSubmitted?.Invoke(_currentCode);
    }

    private void UpdateDisplay()
    {
        if (_displayLabel != null)
        {
            _displayLabel.text = _currentCode;
            _displayLabel.style.color = defaultTextColor;
        }
    }

    public void Clear()
    {
        _currentCode = "";
        UpdateDisplay();
    }

    public void ShowFeedback(bool success)
    {
        StartCoroutine(FeedbackRoutine(success));

        if (InputHandler.instance != null && InputHandler.instance.playerController != null)
        {
            var audioSource =
                InputHandler.instance.playerController.GetComponentInChildren<AudioSource>();
            if (audioSource != null)
            {
                if (success && successSound != null)
                    audioSource.PlayOneShot(successSound);
                else if (!success && errorSound != null)
                    audioSource.PlayOneShot(errorSound);
            }
        }
    }

    private IEnumerator FeedbackRoutine(bool success)
    {
        if (_displayLabel != null)
        {
            _displayLabel.style.color = success ? successColor : failureColor;
        }

        yield return new WaitForSeconds(feedbackDuration);

        if (_displayLabel != null)
        {
            _displayLabel.style.color = defaultTextColor;
        }

        if (!success)
        {
            Clear();
        }
    }

    public void Show()
    {
        if (_document != null)
        {
            _document.sortingOrder = 999; // Ensure it's on top
        }
        gameObject.SetActive(true);
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        Clear(); // Reset state when showing

        ComputerInteract.IsTyping = true;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;

        ComputerInteract.IsTyping = false;
    }
}
