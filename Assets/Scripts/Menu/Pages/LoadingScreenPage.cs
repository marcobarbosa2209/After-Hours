using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class LoadingScreenPage : LobbyPage
{
    private Label _loadingText;

    protected override void Awake()
    {
        _containerName = "LS-Container";
        base.Awake();
    }

    public void UpdateText(string text)
    {
        if (_document == null)
            return;

        if (_loadingText == null)
        {
            _loadingText = _document.rootVisualElement.Q<Label>("LS-LoadingText");
        }

        if (_loadingText != null)
        {
            _loadingText.text = text;
        }
    }
}
