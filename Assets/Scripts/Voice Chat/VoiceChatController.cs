using System;
using Photon.Pun;
using Photon.Voice;
using Photon.Voice.PUN;
using Photon.Voice.Unity;
using Photon.Voice.Unity.UtilityScripts;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class VoiceChatController : MonoBehaviour
{
    private void Awake()
    {
        recorder = GetComponent<Recorder>();
        if (recorder == null)
        {
            Debug.LogError("[VoiceChatController] Recorder component not found on GameObject.");
        }

        if (walkieTalkieItem == null)
        {
            walkieTalkieItem = GameObject.Find("WalkieTalkie")?.GetComponent<ItemPickupable>();
            if (walkieTalkieItem == null)
            {
                Debug.LogError(
                    "[VoiceChatController] WalkieTalkie_DroppedItem not found in the scene."
                );
            }
        }

        walkieTalkieItem.onPickUp += () =>
        {
            GetComponent<PhotonView>().RPC("SetWalkieTalkieEnabled", RpcTarget.AllBuffered, true);
        };

        currentMicrophone = new DeviceInfo(PlayerPrefs.GetString("MicrophoneDevice", ""));
        MicrophoneChanged();

        pushToTalkEnabled = PlayerPrefs.GetInt("PushToTalk", 0) == 1;
    }

    [Header("Proximity Trigger")]
    public SphereCollider triggerCollider;

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        AudioSource audioSource = other.transform.parent.GetComponentInChildren<AudioSource>();

        if (audioSource == null)
        {
            Debug.LogWarning("[ProximityVoiceController] AudioSource not found on player.");
            return;
        }

        double distance = Vector3.Distance(other.transform.position, transform.position);

        float maxRadius = 15f;
        if (triggerCollider is SphereCollider)
        {
            maxRadius = triggerCollider.radius * transform.localScale.x;
        }

        float volume;

        float minDistance = 1f;
        if (distance <= minDistance)
        {
            volume = 1f;
        }
        else if (distance >= maxRadius)
        {
            volume = 0f;
        }
        else
        {
            float normalizedDistance = (float)(distance - minDistance) / (maxRadius - minDistance);

            volume = 1f - (normalizedDistance * normalizedDistance);
        }

        audioSource.volume = Mathf.Clamp01(volume);
    }

    [Header("Microphone Settings")]
    public DeviceInfo currentMicrophone;
    public int microphoneVolume = 100;
    Recorder recorder;

    public void PopulateDevices(TMP_Dropdown input)
    {
        input.ClearOptions();

        var photonMicrophones = Platform.CreateAudioInEnumerator(null);
        System.Collections.Generic.List<string> deviceNames =
            new System.Collections.Generic.List<string>();

        foreach (var device in photonMicrophones)
        {
            deviceNames.Add(device.Name);
        }

        if (deviceNames.Count == 0)
        {
            deviceNames.Add("Nenhum Microfone Encontrado");
            input.options.Add(new TMP_Dropdown.OptionData("Nenhum Microfone Encontrado"));
            input.interactable = false;
            Debug.LogWarning("[VoiceChatController] Nenhum dispositivo de microfone encontrado.");
            return;
        }

        input.AddOptions(deviceNames);
        input.value = 0;
        input.interactable = true;
    }

    public void SetMicrophone(string deviceName)
    {
        Debug.Log($"[VoiceChatController] Selected microphone device: {deviceName}");

        var photonMicrophones = Platform.CreateAudioInEnumerator(null);
        DeviceInfo selectedDevice = new DeviceInfo();
        bool found = false;
        foreach (var device in photonMicrophones)
        {
            if (device.Name == deviceName)
            {
                selectedDevice = device;
                found = true;
                break;
            }
        }

        if (!found)
        {
            Debug.LogError(
                $"[VoiceChatController] Dispositivo '{deviceName}' não encontrado na lista do Photon Voice. Usando o microfone padrão.",
                this
            );
            return;
        }

        currentMicrophone = selectedDevice;
        PlayerPrefs.SetString("MicrophoneDevice", currentMicrophone.Name);
        PlayerPrefs.Save();
        MicrophoneChanged();
    }

    public void MicrophoneChanged()
    {
        Debug.Log("[VoiceChatController] Microphone device changed.");

        if (recorder == null)
        {
            Debug.LogError(
                "[VoiceChatController] Referência ao Recorder é nula. Não é possível alterar o microfone.",
                this
            );
            return;
        }

        recorder.MicrophoneDevice = currentMicrophone;
        recorder.RestartRecording();

        Debug.Log(
            $"[VoiceChatController] Microfone do Recorder definido para: {recorder.MicrophoneDevice.Name}"
        );
    }

    [Header("Push-to-Talk Settings")]
    public bool pushToTalkEnabled;
    public bool pushToTalkKeyPressed = false;

    public void SetPushToTalk(bool pressed)
    {
        Debug.Log($"[VoiceChatController] SetPushToTalk called with pressed: {pressed}");

        pushToTalkEnabled = pressed;
        recorder.TransmitEnabled = !pushToTalkEnabled;

        PlayerPrefs.SetInt("PushToTalk", pushToTalkEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    void OnTalk(InputValue value)
    {
        if (!pushToTalkEnabled)
            return;

        TogglePushToTalk(value.isPressed);
    }

    void TogglePushToTalk(bool pressed)
    {
        if (!pushToTalkEnabled)
        {
            recorder.TransmitEnabled = true;
            return;
        }

        pushToTalkKeyPressed = pressed;
        recorder.TransmitEnabled = pressed;

        Debug.Log(
            $"[VoiceChatController] Push-to-Talk key {(pressed ? "pressed" : "released")}. TransmitEnabled set to {recorder.TransmitEnabled}."
        );
    }

    [Header("Walkie-Talkie Settings")]
    [SerializeField]
    ItemPickupable walkieTalkieItem;

    [SerializeField]
    GameObject playerWalkieTalkie;
    public bool walkieTalkieEnabled = false,
        walkieTalkiePressed = false;

    [PunRPC]
    public void SetWalkieTalkieEnabled(bool enabled)
    {
        walkieTalkieEnabled = enabled;
        Debug.Log($"[VoiceChatController] Walkie-Talkie enabled set to: {walkieTalkieEnabled}");
        playerWalkieTalkie.SetActive(true);
    }

    public void SetWTPressed(bool pressed)
    {
        if (!walkieTalkieEnabled)
        {
            Debug.LogWarning(
                "[VoiceChatController] Tentativa de usar Walkie-Talkie sem habilidade ativada."
            );
            return;
        }

        GetComponent<PhotonView>().RPC("SetWalkieTalkiePressed", RpcTarget.All, pressed);
    }

    [PunRPC]
    public void SetWalkieTalkiePressed(bool pressed)
    {
        walkieTalkiePressed = pressed;
        recorder.TransmitEnabled = walkieTalkiePressed;

        Debug.Log(
            $"[VoiceChatController] Walkie-Talkie button {(walkieTalkiePressed ? "pressed" : "released")}. TransmitEnabled set to {recorder.TransmitEnabled}."
        );

        transform.parent.GetComponentInChildren<AudioSource>().volume = walkieTalkiePressed
            ? 1f
            : 0f;
    }
}
