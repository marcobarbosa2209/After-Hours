// PlayerAbilityManager.cs
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAbilityManager : MonoBehaviourPunCallbacks
{
    [SerializeField]
    private FlashlightController flashlightController;

    [SerializeField]
    private ScrewdriverAbility screwdriverAbility;

    [SerializeField]
    private WalkieTalkieAbility walkieTalkieAbility;

    [SerializeField]
    private VoiceChatController voiceChatController;

    private Dictionary<string, bool> unlockedAbilities = new();

    [SerializeField]
    private InputActionAsset inputActionAsset;
    private InputAction flashlightAction;
    private InputAction screwdriverAction;
    private InputAction walkieTalkieAction;

    void Awake()
    {
        if (flashlightController == null)
            flashlightController = GetComponentInChildren<FlashlightController>();
        if (screwdriverAbility == null)
            screwdriverAbility = GetComponentInChildren<ScrewdriverAbility>();
        if (walkieTalkieAbility == null)
            walkieTalkieAbility = GetComponentInChildren<WalkieTalkieAbility>();
        if (voiceChatController == null)
            voiceChatController = GetComponentInChildren<VoiceChatController>();

        flashlightController?.DisableFlashlight();
        screwdriverAbility?.DisableScrewdriver();
        walkieTalkieAbility?.DisableWalkieTalkie();

        flashlightAction = inputActionAsset.FindActionMap("Player").FindAction("Flashlight");
        screwdriverAction = inputActionAsset.FindActionMap("Player").FindAction("Screwdriver");
        walkieTalkieAction = inputActionAsset.FindActionMap("Player").FindAction("WalkieTalkie");
    }

    void Start()
    {
        // handle player death
        HashSet<string> uniqueItems = UniqueItemManager.instance.collectedUniqueItems;
        foreach (var item in uniqueItems)
        {
            HandleUniqueItemCollected(item);
        }
    }

    public static PlayerAbilityManager LocalInstance;

    public override void OnEnable()
    {
        base.OnEnable();

        if (photonView.IsMine)
        {
            LocalInstance = this;
            flashlightAction.Enable();
            flashlightAction.performed += OnFlashlightAction;

            // screwdriverAction.Enable();
            // screwdriverAction.performed += OnScrewdriverAction;

            walkieTalkieAction.Enable();
            walkieTalkieAction.performed += OnWalkieTalkieAction;

            UniqueItemManager.OnUniqueItemCollected += HandleUniqueItemCollected;

            // Sync with existing unique items state
            if (UniqueItemManager.instance != null)
            {
                Debug.Log(
                    $"[PLAYERABILITYMANAGER] Syncing abilities. Collected items: {string.Join(", ", UniqueItemManager.instance.collectedUniqueItems)}"
                );
                string[] uniqueItems = { "Flashlight", "Screwdriver", "WalkieTalkie" };
                foreach (var item in uniqueItems)
                {
                    if (UniqueItemManager.instance.IsUniqueItemCollected(item))
                    {
                        Debug.Log(
                            $"[PLAYERABILITYMANAGER] Found collected item '{item}', unlocking ability."
                        );
                        HandleUniqueItemCollected(item);
                    }
                }
            }
            else
            {
                Debug.LogError("[PLAYERABILITYMANAGER] UniqueItemManager instance is null!");
            }
        }
    }

    public override void OnDisable()
    {
        base.OnDisable();

        if (photonView.IsMine)
        {
            flashlightAction.performed -= OnFlashlightAction;
            flashlightAction.Disable();

            // screwdriverAction.performed -= OnScrewdriverAction;
            // screwdriverAction.Disable();

            walkieTalkieAction.performed -= OnWalkieTalkieAction;
            walkieTalkieAction.Disable();

            UniqueItemManager.OnUniqueItemCollected -= HandleUniqueItemCollected;
        }
    }

    private void HandleUniqueItemCollected(string itemName)
    {
        if (!unlockedAbilities.ContainsKey(itemName))
        {
            unlockedAbilities[itemName] = true;
            Debug.Log(
                $"[PlayerAbilityManager] Habilidade '{itemName}' desbloqueada para o jogador local {photonView.Owner.NickName}."
            );

            Item collectedItem = Item.FindItem(itemName);
            if (collectedItem == null)
                return;

            switch (collectedItem.usageType)
            {
                case ItemUsageType.ToggleableAbility:
                    break;
                case ItemUsageType.WalkieTalkie:
                    if (walkieTalkieAbility != null)
                    {
                        walkieTalkieAbility.InitializeBattery(collectedItem.initialBatteryTime);
                        walkieTalkieAbility.EnableWalkieTalkie();
                    }
                    if (voiceChatController != null)
                    {
                        voiceChatController.SetWalkieTalkieEnabled(true);
                    }
                    break;
            }
        }
    }

    public bool HasAbility(string itemName)
    {
        return unlockedAbilities.ContainsKey(itemName) && unlockedAbilities[itemName];
    }

    private void OnFlashlightAction(InputAction.CallbackContext context)
    {
        if (
            GameManager.instance.gamePaused
            || UiManager.instance.IsInventoryOpen
            || !photonView.IsMine
        )
            return;

        if (context.performed && HasAbility("Flashlight"))
        {
            flashlightController?.ToggleFlashlight();
        }
    }

    private void OnScrewdriverAction(InputAction.CallbackContext context)
    {
        // Deprecated: Screwdriver now uses OnInteract
    }

    private void OnInteract(InputValue value)
    {
        if (
            GameManager.instance.gamePaused
            || UiManager.instance.IsInventoryOpen
            || !photonView.IsMine
        )
            return;
        if (!value.isPressed)
            return;

        if (HasAbility("Screwdriver"))
        {
            screwdriverAbility?.UseScrewdriver();
        }
    }

    private void OnWalkieTalkieAction(InputAction.CallbackContext context)
    {
        Debug.Log("[PlayerAbilityManager] OnWalkieTalkieAction chamado.");
        if (
            GameManager.instance.gamePaused
            || UiManager.instance.IsInventoryOpen
            || !photonView.IsMine
        )
            return;

        if (context.performed && HasAbility("WalkieTalkie"))
        {
            walkieTalkieAbility?.ToggleWalkieTalkie();
        }
        else
        {
            Debug.Log(
                "[PlayerAbilityManager] Tentativa de usar Walkie-Talkie sem habilidade desbloqueada."
            );
        }
    }
}
