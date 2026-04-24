using System.Collections;
using AfterHours;
using Photon.Pun;
using Photon.Voice;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class UiManager : MonoBehaviour
{
    public static UiManager instance;

    [Header("Ui Camera")]
    [SerializeField]
    GameObject uiCamera;

    [Header("UI Toolkit")]
    [SerializeField]
    private PauseScreen _pauseScreen;

    [SerializeField]
    private OptionsScreen _optionsScreen;

    [Header("Screens")]
    [SerializeField]
    GameObject inventoryScreen;

    [SerializeField]
    GameObject hotbar;

    [Space]
    [SerializeField]
    GameObject inventoryGO;

    [Space]
    [Header("Voice Chat Settings")]
    public TextMeshProUGUI batteryDisplay;

    [Space]
    [Header("Inventory")]
    [SerializeField]
    TextMeshProUGUI itemTitle;

    [SerializeField]
    TextMeshProUGUI itemDescription;

    [SerializeField]
    GameObject displayParent;
    private GameObject currentDisplayed;
    private string startingTitle,
        startingDescription;

    [HideInInspector]
    public Vector2 mousePosition;

    [Header("Death Screen")]
    public TextMeshProUGUI spectatingText;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);

        if (itemTitle != null)
            startingTitle = itemTitle.text;
        if (itemDescription != null)
            startingDescription = itemDescription.text;
    }

    void Start()
    {
        // Subscribe to events
        if (_pauseScreen != null)
        {
            _pauseScreen.OnResume += () => TogglePause();
            _pauseScreen.OnOptions += () => ShowOptions();
            _pauseScreen.OnTitle += () => GameManager.instance.TitleScreen();
        }

        if (_optionsScreen != null)
        {
            _optionsScreen.OnBack += () => HideOptions();
        }

        // Voice Chat Init (Logic only - UI bound on open)
        if (InputHandler.instance != null && InputHandler.instance.playerController != null)
        {
            var vc = InputHandler.instance.playerController.GetComponent<VoiceChatController>();
            if (vc != null)
            {
                string savedMic = PlayerPrefs.GetString("MicrophoneDevice", "");
                if (!string.IsNullOrEmpty(savedMic))
                {
                    vc.SetMicrophone(savedMic);
                }

                bool savedPtt = PlayerPrefs.GetInt("PushToTalk", 0) == 1;
                vc.SetPushToTalk(savedPtt);
            }
        }
    }

    private bool _isInventoryVisible = false;
    public bool IsInventoryOpen => _isInventoryVisible;
    public bool IsPauseOpen =>
        (_pauseScreen != null && _pauseScreen.gameObject.activeSelf)
        || (_optionsScreen != null && _optionsScreen.gameObject.activeSelf);

    public void ShowInventory()
    {
        ToggleInventory();
    }

    public void ToggleInventory()
    {
        if (ComputerInteract.IsTyping)
            return;

        if (IsPauseOpen)
            return;

        bool opening = !IsInventoryOpen;

        Debug.Log($"[UiManager] ToggleInventory called. Opening: {opening}");

        if (InventoryUI.instance != null)
        {
            Debug.Log("[UiManager] InventoryUI instance found. Setting visibility.");
            InventoryUI.instance.SetInventoryVisible(opening);
        }
        else
        {
            Debug.LogWarning("[UiManager] InventoryUI instance is NULL!");
            // Fallback if InventoryUI is missing or not set up
            if (inventoryScreen != null)
                inventoryScreen.SetActive(opening);
        }

        _isInventoryVisible = opening;

        if (opening)
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            GameManager.instance.SetPaused(true);
        }
        else
        {
            UnityEngine.Cursor.lockState = CursorLockMode.Locked;
            UnityEngine.Cursor.visible = false;
            GameManager.instance.SetPaused(false);
        }
    }

    public void Pause()
    {
        TogglePause();
    }

    public void TogglePause()
    {
        if (ComputerInteract.IsTyping)
            return;

        if (IsInventoryOpen)
        {
            if (InventoryUI.instance != null)
                InventoryUI.instance.SetInventoryVisible(false);
            else if (inventoryScreen != null)
                inventoryScreen.SetActive(false);

            _isInventoryVisible = false;

            if (hotbar != null)
            {
                Debug.Log("[UiManager] Hiding hotbar from TogglePause (Inventory Open)");
                Debug.Log("[UiManager] Hiding hotbar from TogglePause (Inventory Open)");
                // hotbar.SetActive(false);
            }
            else
            {
                Debug.LogWarning("[UiManager] Hotbar is null in TogglePause!");
            }

            if (InventoryUI.instance != null)
                InventoryUI.instance.SetHotbarVisible(false);

            OpenPauseScreen();
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            GameManager.instance.SetPaused(true);
            return;
        }

        bool opening = !IsPauseOpen;

        if (opening)
        {
            OpenPauseScreen();
        }
        else
        {
            ClosePauseScreen();
            CloseOptionsScreen();
        }

        if (hotbar != null)
        {
            // hotbar.SetActive(!opening);
        }

        if (InventoryUI.instance != null)
            InventoryUI.instance.SetHotbarVisible(!opening);

        UnityEngine.Cursor.lockState = opening ? CursorLockMode.None : CursorLockMode.Locked;
        UnityEngine.Cursor.visible = opening;

        GameManager.instance.SetPaused(opening);
    }

    private void OpenPauseScreen()
    {
        if (_pauseScreen != null)
            _pauseScreen.Show();
    }

    private void ClosePauseScreen()
    {
        if (_pauseScreen != null)
            _pauseScreen.Hide();
    }

    private void OpenOptionsScreen()
    {
        if (_optionsScreen != null)
            _optionsScreen.Show();
    }

    private void CloseOptionsScreen()
    {
        if (_optionsScreen != null)
            _optionsScreen.Hide();
    }

    public void ClosePause()
    {
        if (!IsPauseOpen)
            return;

        ClosePauseScreen();
        CloseOptionsScreen();

        if (hotbar != null)
        {
            // hotbar.SetActive(true);
        }

        if (InventoryUI.instance != null)
            InventoryUI.instance.SetHotbarVisible(true);
        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;
        GameManager.instance.SetPaused(false);
    }

    public void ShowOptions()
    {
        ClosePauseScreen();
        OpenOptionsScreen();
    }

    public void HideOptions()
    {
        CloseOptionsScreen();
        OpenPauseScreen();
    }

    void OnPoint(InputValue value)
    {
        mousePosition = value.Get<Vector2>();
    }

    public void ChangeSelectedItem(Item item)
    {
        if (item == null)
        {
            if (itemTitle != null)
                itemTitle.text = startingTitle;
            if (itemDescription != null)
                itemDescription.text = startingDescription;

            Destroy(currentDisplayed);
            return;
        }

        if (itemTitle != null)
            itemTitle.text = item.displayName;
        if (itemDescription != null)
            itemDescription.text = item.description;

        Destroy(currentDisplayed);

        currentDisplayed = Instantiate(item.prefab, displayParent.transform);
        currentDisplayed.transform.SetParent(displayParent.transform);
        currentDisplayed.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

        var rb = currentDisplayed.GetComponent<Rigidbody>();
        if (rb != null)
            rb.isKinematic = true;
    }

    public void ActivateDeathUI()
    {
        if (hotbar != null)
        {
            // hotbar.SetActive(false);
        }

        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        spectatingText.gameObject.SetActive(true);
    }

    public void DeactivateDeathUI()
    {
        if (hotbar != null)
        {
            // hotbar.SetActive(true);
        }

        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;

        spectatingText.gameObject.SetActive(false);
    }

    public void ChangeSpectatingText(string text)
    {
        spectatingText.text = $"Spectating {text}";
    }
}
