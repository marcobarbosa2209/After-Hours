using System.Collections;
using TMPro;
using UnityEngine;

public class WalkieTalkieAbility : MonoBehaviour
{
    [Header("Battery Settings")]
    [SerializeField]
    private float batteryDrainRate = 1f;

    [SerializeField]
    private float maxBatteryTime = 300f;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip activateSound;

    private AudioSource audioSource;

    private float currentBatteryTime;
    private bool isTalking = false;
    private bool abilityEnabled = false;

    private VoiceChatController voiceChatController;

    void Awake()
    {
        if (voiceChatController == null)
            voiceChatController = GetComponentInParent<AfterHours.FPController>()
                ?.GetComponent<VoiceChatController>();

        currentBatteryTime = 300;
        abilityEnabled = false;
        UpdateBatteryDisplay();

        audioSource = GetComponentInParent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    void Update()
    {
        if (!abilityEnabled || !isTalking)
            return;

        currentBatteryTime -= batteryDrainRate * Time.deltaTime;
        currentBatteryTime = Mathf.Max(0, currentBatteryTime);

        UpdateBatteryDisplay();

        if (currentBatteryTime <= 0)
        {
            Debug.Log("[WalkieTalkieAbility] Bateria do Walkie-Talkie esgotada!");
            StopTalking();
        }
    }

    public void InitializeBattery(float initialTime)
    {
        currentBatteryTime = initialTime;
        abilityEnabled = true;
        currentBatteryTime = Mathf.Min(currentBatteryTime, maxBatteryTime);
        UpdateBatteryDisplay();
        Debug.Log(
            $"[WalkieTalkieAbility] Walkie-Talkie inicializado com {currentBatteryTime:F1}s de bateria."
        );
    }

    public void EnableWalkieTalkie()
    {
        abilityEnabled = true;
        Debug.Log("[WalkieTalkieAbility] Habilidade do Walkie-Talkie ativada.");
    }

    public void DisableWalkieTalkie()
    {
        abilityEnabled = false;
        StopTalking();
        if (voiceChatController != null)
        {
            voiceChatController.SetWalkieTalkieEnabled(false);
            voiceChatController.SetWTPressed(false);
        }
        Debug.Log("[WalkieTalkieAbility] Habilidade do Walkie-Talkie desativada.");
    }

    public void ToggleWalkieTalkie()
    {
        if (!abilityEnabled)
        {
            Debug.LogWarning(
                "[WalkieTalkieAbility] Tentativa de usar Walkie-Talkie sem habilidade ativada."
            );
            return;
        }

        if (isTalking)
        {
            StopTalking();
        }
        else
        {
            StartTalking();
        }
    }

    public void StartTalking()
    {
        if (!abilityEnabled)
        {
            Debug.Log("[WalkieTalkieAbility] Não é possível falar: Walkie-Talkie desativado.");
            return;
        }

        if (currentBatteryTime <= 0)
        {
            Debug.Log("[WalkieTalkieAbility] Não é possível falar: sem bateria.");
            return;
        }

        isTalking = true;
        if (voiceChatController != null)
        {
            voiceChatController.SetWTPressed(true);
        }
        Debug.Log("[WalkieTalkieAbility] Começou a falar no Walkie-Talkie.");

        if (audioSource != null && activateSound != null)
        {
            audioSource.PlayOneShot(activateSound);
        }

        UniqueItemManager.instance.ToggleWalkieTimer(true);
    }

    public void StopTalking()
    {
        if (!isTalking)
            return;

        isTalking = false;
        if (voiceChatController != null)
        {
            voiceChatController.SetWTPressed(false);
        }
        Debug.Log("[WalkieTalkieAbility] Parou de falar no Walkie-Talkie.");

        UniqueItemManager.instance.ToggleWalkieTimer(false);
    }

    public void AddBatteryTime(float timeToAdd)
    {
        currentBatteryTime += timeToAdd;
        currentBatteryTime = Mathf.Min(currentBatteryTime, maxBatteryTime);
        UpdateBatteryDisplay();
        Debug.Log(
            $"[WalkieTalkieAbility] {timeToAdd:F1}s de bateria adicionados. Total: {currentBatteryTime:F1}s."
        );
    }

    private void UpdateBatteryDisplay()
    {
        int minutes = Mathf.FloorToInt(currentBatteryTime / 60);
        int seconds = Mathf.FloorToInt(currentBatteryTime % 60);
        UniqueItemManager.instance.UpdateWalkieTalkieTimer($"{minutes:00}:{seconds:00}");
    }

    public float GetRemainingBatteryTime()
    {
        return currentBatteryTime;
    }
}
