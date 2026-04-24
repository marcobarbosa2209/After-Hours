using System;
using System.Collections;
using AfterHours;
using UnityEngine;
using UnityEngine.UIElements;

public class TextKeypad : MonoBehaviour
{
    [SerializeField]
    private UIDocument _document;

    [Header("Settings")]
    [SerializeField]
    private Color defaultTextColor = Color.black;

    [SerializeField]
    private Color successColor = Color.green;

    [SerializeField]
    private Color failureColor = Color.red;

    [SerializeField]
    private float feedbackDuration = 1.0f;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip successSound;

    [SerializeField]
    private AudioClip errorSound;

    public event Action<string> OnCodeSubmitted;

    private TextField _textField;
    private VisualElement _keypadContainer;

    private void OnEnable()
    {
        if (_document == null)
            _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError("[TextKeypad] UIDocument is missing!");
            return;
        }

        var root = _document.rootVisualElement;
        if (root == null)
            return;

        _textField = root.Q<TextField>("TXTK-TextField");
        _keypadContainer = root.Q<VisualElement>("TXTK_KeypadContainer");

        if (_textField != null)
        {
            _textField.style.color = defaultTextColor;
            // Ensure we can focus it
            _textField.RegisterCallback<AttachToPanelEvent>(evt => _textField.Focus());
        }

        if (InputHandler.instance != null)
        {
            InputHandler.instance.onSubmit += HandleSubmitInput;
        }
    }

    private void OnDisable()
    {
        if (InputHandler.instance != null)
        {
            InputHandler.instance.onSubmit -= HandleSubmitInput;
        }
    }

    private void HandleSubmitInput(UnityEngine.InputSystem.InputValue value)
    {
        if (!value.isPressed)
            return;
        if (!gameObject.activeInHierarchy)
            return;

        Submit();
    }

    public void Submit()
    {
        if (_textField != null)
        {
            OnCodeSubmitted?.Invoke(_textField.value);
        }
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
        if (_textField != null)
        {
            _textField.RemoveFromClassList("text-keypad-success");
            _textField.RemoveFromClassList("text-keypad-failure");
            _textField.AddToClassList(success ? "text-keypad-success" : "text-keypad-failure");
        }

        yield return new WaitForSeconds(feedbackDuration);

        if (_textField != null)
        {
            _textField.RemoveFromClassList("text-keypad-success");
            _textField.RemoveFromClassList("text-keypad-failure");

            if (!success)
            {
                _textField.value = "";
                _textField.Focus();
            }
        }
    }

    public void Show()
    {
        if (_document != null)
        {
            _document.sortingOrder = 999;
        }
        gameObject.SetActive(true);
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        if (_textField != null)
        {
            _textField.value = "";
            // Delay focus slightly to ensure UI is ready
            StartCoroutine(FocusRoutine());
        }

        ComputerInteract.IsTyping = true;
    }

    private IEnumerator FocusRoutine()
    {
        yield return null;
        if (_textField != null)
        {
            _textField.Focus();
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;

        ComputerInteract.IsTyping = false;
    }
}
