using System;
using UnityEngine;
using UnityEngine.UIElements;

public class PauseScreen : MonoBehaviour
{
    [SerializeField]
    private UIDocument _document;

    public event Action OnResume;
    public event Action OnOptions;
    public event Action OnTitle;

    private void OnEnable()
    {
        if (_document == null)
            _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError("[PauseScreen] UIDocument is missing!");
            return;
        }

        var root = _document.rootVisualElement;
        if (root == null)
            return;

        var resumeBtn = root.Q<Button>("PS-ResumeButton");
        var optionsBtn = root.Q<Button>("PS-OptionsButton");
        var titleBtn = root.Q<Button>("PS-TitleScreenButton");

        if (resumeBtn != null)
        {
            resumeBtn.clicked -= HandleResume;
            resumeBtn.clicked += HandleResume;
        }

        if (optionsBtn != null)
        {
            optionsBtn.clicked -= HandleOptions;
            optionsBtn.clicked += HandleOptions;
        }

        if (titleBtn != null)
        {
            titleBtn.clicked -= HandleTitle;
            titleBtn.clicked += HandleTitle;
        }
    }

    private void HandleResume()
    {
        Debug.Log("[PauseScreen] Resuming");
        OnResume?.Invoke();
    }

    private void HandleOptions()
    {
        Debug.Log("[PauseScreen] Opening Options");
        OnOptions?.Invoke();
    }

    private void HandleTitle()
    {
        Debug.Log("[PauseScreen] Opening Title");
        OnTitle?.Invoke();
    }

    public void Show()
    {
        if (_document != null)
            _document.sortingOrder = 999;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (_document != null)
            _document.sortingOrder = -1;
        gameObject.SetActive(false);
    }
}
