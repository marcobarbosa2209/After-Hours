using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.UIElements;

public class CharacterSelectionPage : LobbyPage
{
    [SerializeField]
    private ReadyPage _readyPage;

    private Button _selectCharacterButton;
    private Button _backButton;
    private Label _characterNameLabel;
    private ScrollView _scrollView;
    private List<Button> _characterButtons = new List<Button>();

    private int _selectedCharacterIndex = -1;

    protected override void Awake()
    {
        _containerName = "CSS-Container";
        base.Awake();
    }

    protected override void BindElements()
    {
        var root = _document.rootVisualElement;
        _selectCharacterButton = root.Q<Button>("CSS-SelectCharacterButton");
        _backButton = root.Q<Button>("CSS-BackButton");
        _characterNameLabel = root.Q<Label>("CSS-CharacterName");
        _scrollView = root.Q<ScrollView>("CSS-Scrollview");

        _characterButtons.Clear();
        _characterButtons.Clear();

        // Map buttons to match characterList order:
        // Index 0: Yelena -> CSS-CharBtn-0
        // Index 1: Williams -> CSS-CharBtn-3 (User reported this button has Williams icon)
        // Index 2: Jole -> CSS-CharBtn-2
        // Index 3: Jane -> CSS-CharBtn-1 (User reported this button has Jane icon)

        string[] buttonNames = new string[]
        {
            "CSS-CharBtn-0",
            "CSS-CharBtn-3",
            "CSS-CharBtn-2",
            "CSS-CharBtn-1",
        };

        for (int i = 0; i < buttonNames.Length; i++)
        {
            var btn = root.Q<Button>(buttonNames[i]);
            if (btn != null)
            {
                int index = i;
                // Remove existing listeners if any (though usually fresh in BindElements)
                btn.clicked -= null;
                // We can't easily remove anonymous delegates from previous bindings if this is called multiple times without full re-init.
                // But BindElements is usually called once per OnEnable/Awake lifecycle or we assume it's fresh.
                // To be safe, let's just add.
                btn.clicked += () => OnCharacterButtonClicked(index);
                _characterButtons.Add(btn);
            }
            else
            {
                Debug.LogError($"[CharacterSelectionPage] Could not find button: {buttonNames[i]}");
            }
        }

        if (_selectCharacterButton != null)
        {
            _selectCharacterButton.clicked += OnSelectCharacterClicked;
        }

        if (_backButton != null)
        {
            // Back button logic - maybe leave room or go back to lobby?
            // For now, let's assume it goes back to previous screen or leaves room
            _backButton.clicked += OnBackClicked;
        }
    }

    private void OnCharacterButtonClicked(int index)
    {
        Debug.Log($"[CharacterSelectionPage] Character button {index} clicked.");
        if (LobbyManager.instance != null)
        {
            // Call LobbyManager to handle selection logic (RPCs etc)
            // We can reuse the existing logic by calling a method on LobbyManager
            // But SelectCharacter is private [PunRPC]. We might need to expose a public method in LobbyManager
            // or use PhotonView directly if we know the method name.
            // LobbyManager.instance.GetComponent<PhotonView>().RPC("SelectCharacter", RpcTarget.AllBuffered, index, PhotonNetwork.LocalPlayer.ActorNumber);

            // Better to have a public method in LobbyManager that does this.
            LobbyManager.instance.SelectCharacterPublic(index);
        }
    }

    private void OnSelectCharacterClicked()
    {
        Debug.Log("[CharacterSelectionPage] Select Character clicked.");
        if (_selectedCharacterIndex != -1)
        {
            if (_readyPage != null)
            {
                TransitionInto(_readyPage);
            }
            else
            {
                Debug.LogError("[CharacterSelectionPage] ReadyPage reference is missing!");
            }
        }
    }

    private void OnBackClicked()
    {
        // Implement back logic, e.g. leave room
        PhotonNetwork.LeaveRoom();
    }

    public void UpdateUI(
        List<CharacterBoolPair> characterList,
        Dictionary<int, int> playerSelections
    )
    {
        if (_characterButtons.Count == 0)
            return;

        int localActorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
        _selectedCharacterIndex = -1;

        if (playerSelections.ContainsKey(localActorNumber))
        {
            _selectedCharacterIndex = playerSelections[localActorNumber];
        }

        for (int i = 0; i < _characterButtons.Count && i < characterList.Count; i++)
        {
            var btn = _characterButtons[i];
            var charInfo = characterList[i];

            // If selected by someone else, disable
            bool isSelectedByOther = charInfo.selected && (_selectedCharacterIndex != i);
            btn.SetEnabled(!isSelectedByOther);

            // Visual feedback for selection could be added here (e.g. border)
            // For now, we rely on the fact that if I selected it, it's enabled for me (but maybe we want to highlight it)
        }

        if (_selectedCharacterIndex != -1 && _selectedCharacterIndex < characterList.Count)
        {
            var character = characterList[_selectedCharacterIndex].character;
            if (_characterNameLabel != null)
                _characterNameLabel.text = character.characterName;

            if (_scrollView != null)
            {
                _scrollView.Clear();
                string key =
                    "LoreItemDiscovered_"
                    + GetCharacterTypeFromName(character.characterName).ToString();
                bool isDiscovered = PlayerPrefs.GetInt(key, 0) == 1;

                string descriptionText = isDiscovered
                    ? character.description
                    : EncryptDescription(character.description);
                Label descriptionLabel = new Label(descriptionText);

                descriptionLabel.style.whiteSpace = WhiteSpace.Normal;
                descriptionLabel.style.fontSize = 40;
                descriptionLabel.style.color = new StyleColor(Color.white);
                _scrollView.Add(descriptionLabel);
            }
        }
        else
        {
            if (_scrollView != null)
            {
                _scrollView.Clear();
            }
        }

        if (_selectCharacterButton != null)
        {
            _selectCharacterButton.SetEnabled(_selectedCharacterIndex != -1);
        }
    }

    private CharacterType GetCharacterTypeFromName(string name)
    {
        // Helper to map name string to enum, assuming names contain the enum string
        string lowerName = name.ToLower();
        if (lowerName.Contains("yelena"))
            return CharacterType.Yelena;
        if (lowerName.Contains("jole"))
            return CharacterType.Jole;
        if (lowerName.Contains("jane"))
            return CharacterType.Jane;
        if (lowerName.Contains("williams"))
            return CharacterType.Williams;
        return CharacterType.Yelena; // Default or handle error
    }

    private string EncryptDescription(string original)
    {
        char[] encrypted = new char[original.Length];
        string symbols = "*****";
        System.Random rand = new System.Random(original.GetHashCode()); // Consistent "random" for same text

        for (int i = 0; i < original.Length; i++)
        {
            if (char.IsWhiteSpace(original[i]))
            {
                encrypted[i] = original[i];
            }
            else
            {
                encrypted[i] = symbols[rand.Next(symbols.Length)];
            }
        }
        return new string(encrypted);
    }
}
