using UnityEngine;
using UnityEngine.UIElements;

public class UniqueItemsUI : MonoBehaviour
{
    [SerializeField]
    private UIDocument uniqueItemsUI;

    [SerializeField]
    private UIDocument walkieTalkieTimerUI;

    [SerializeField]
    private System.Collections.Generic.HashSet<string> collectedUniqueItems =
        new System.Collections.Generic.HashSet<string>();

    public void UpdateUniqueItems(System.Collections.Generic.HashSet<string> collectedUniqueItems)
    {
        this.collectedUniqueItems = collectedUniqueItems;
        LogItems();
        UpdateUI();
    }

    void LogItems()
    {
        Debug.Log(
            $"[UNIQUEITEMUI] Collected unique items: [{string.Join(", ", collectedUniqueItems)}]"
        );
    }

    private void Start()
    {
        Debug.Log("[UNIQUEITEMUI] Starting UniqueItemsUI");
        LogItems();
        UpdateUniqueItems(collectedUniqueItems);
        ToggleWalkieTimer(false);
    }

    private void OnEnable()
    {
        if (uniqueItemsUI == null)
            uniqueItemsUI = GetComponent<UIDocument>();

        if (walkieTalkieTimerUI == null)
            walkieTalkieTimerUI = GetComponent<UIDocument>();

        if (uniqueItemsUI == null)
        {
            Debug.LogError("[UniqueItemsUI] UIDocument is missing!");
            return;
        }

        var rootUI = uniqueItemsUI.rootVisualElement;
        if (rootUI == null)
            return;

        var flashlightContainer = rootUI.Q("UNI-Flashlight");
        var mallKeyContainer = rootUI.Q("UNI-MallKey");
        var screwdriverContainer = rootUI.Q("UNI-Screwdriver");
        var walkieTalkieContainer = rootUI.Q("UNI-WalkieTalkie");

        var rootWT = walkieTalkieTimerUI.rootVisualElement;
        if (rootWT == null)
            return;

        var walkieTalkieTimerText = rootWT.Q<Label>("WT-WalkieTalkieTimerText");

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (uniqueItemsUI == null || uniqueItemsUI.rootVisualElement == null)
            return;
        if (collectedUniqueItems == null)
            collectedUniqueItems = new System.Collections.Generic.HashSet<string>();

        var root = uniqueItemsUI.rootVisualElement;
        var flashlight = root.Q("UNI-Flashlight");
        var mallKey = root.Q("UNI-MallKey");
        var screwdriver = root.Q("UNI-Screwdriver");
        var walkieTalkie = root.Q("UNI-WalkieTalkie");

        if (flashlight != null)
            flashlight.style.display = DisplayStyle.None;
        if (mallKey != null)
            mallKey.style.display = DisplayStyle.None;
        if (screwdriver != null)
            screwdriver.style.display = DisplayStyle.None;
        if (walkieTalkie != null)
            walkieTalkie.style.display = DisplayStyle.None;
        if (collectedUniqueItems.Contains("Flashlight") && flashlight != null)
        {
            flashlight.style.display = DisplayStyle.Flex;
        }

        if (collectedUniqueItems.Contains("Key") && mallKey != null)
        {
            mallKey.style.display = DisplayStyle.Flex;
        }

        if (collectedUniqueItems.Contains("Screwdriver") && screwdriver != null)
        {
            screwdriver.style.display = DisplayStyle.Flex;
        }

        if (collectedUniqueItems.Contains("WalkieTalkie") && walkieTalkie != null)
        {
            walkieTalkie.style.display = DisplayStyle.Flex;
        }
    }

    public void ToggleWalkieTimer(bool on)
    {
        walkieTalkieTimerUI.rootVisualElement.Q("WT-Container").style.display = on
            ? DisplayStyle.Flex
            : DisplayStyle.None;
    }

    public void UpdateWalkieTalkieTimer(string timer)
    {
        walkieTalkieTimerUI.rootVisualElement.Q<Label>("WT-WalkieTalkieTimerText").text = timer;
    }
}
