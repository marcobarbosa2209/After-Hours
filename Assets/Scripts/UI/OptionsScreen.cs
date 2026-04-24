using System;
using AfterHours;
using UnityEngine;
using UnityEngine.UIElements;

public class OptionsScreen : MonoBehaviour
{
    [SerializeField]
    private UIDocument _document;

    public event Action OnBack;

    private void OnEnable()
    {
        if (_document == null)
            _document = GetComponent<UIDocument>();

        if (_document == null)
        {
            Debug.LogError("[OptionsScreen] UIDocument is missing!");
            return;
        }

        var root = _document.rootVisualElement;
        if (root == null)
            return;

        var backBtn = root.Q<Button>("OS-BackButton");
        var volumeSlider = root.Q<Slider>("OS-VolumeSlider");
        var microphoneSelect = root.Q<DropdownField>("OS-MicrophoneSelect");
        var pttEnum = root.Q<EnumField>("OS-PTT");

        if (backBtn != null)
        {
            backBtn.clicked -= HandleBack;
            backBtn.clicked += HandleBack;
        }

        if (volumeSlider != null)
        {
            volumeSlider.value = AudioListener.volume;
            volumeSlider.RegisterValueChangedCallback(evt => AudioListener.volume = evt.newValue);
        }

        // Initialize Microphone Dropdown
        if (microphoneSelect != null)
        {
            microphoneSelect.choices.Clear();
            foreach (var device in Microphone.devices)
            {
                microphoneSelect.choices.Add(device);
            }

            string savedMic = PlayerPrefs.GetString(
                "MicrophoneDevice",
                Microphone.devices.Length > 0 ? Microphone.devices[0] : ""
            );

            if (microphoneSelect.choices.Contains(savedMic))
                microphoneSelect.value = savedMic;
            else if (microphoneSelect.choices.Count > 0)
                microphoneSelect.index = 0;

            microphoneSelect.RegisterValueChangedCallback(evt =>
            {
                var vc = GetVoiceChatController();
                if (vc != null)
                {
                    vc.SetMicrophone(evt.newValue);
                    PlayerPrefs.SetString("MicrophoneDevice", evt.newValue);
                }
            });
        }

        if (pttEnum != null)
        {
            pttEnum.RegisterValueChangedCallback(evt =>
            {
                bool enabled = evt.newValue.ToString() == "Enabled";
                var vc = GetVoiceChatController();
                if (vc != null)
                {
                    vc.SetPushToTalk(enabled);
                    PlayerPrefs.SetInt("PushToTalk", enabled ? 1 : 0);
                }
            });
        }
    }

    private VoiceChatController GetVoiceChatController()
    {
        if (InputHandler.instance != null && InputHandler.instance.playerController != null)
        {
            return InputHandler.instance.playerController.GetComponent<VoiceChatController>();
        }
        return null;
    }

    private void HandleBack()
    {
        Debug.Log("[OptionsScreen] Back to Pause");
        OnBack?.Invoke();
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
