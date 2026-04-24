using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class LobbyManager : MonoBehaviourPunCallbacks
{
    public static LobbyManager instance;

    [Header("UI Toolkit Elements")]
    [Header("Loading Screen")]
    [SerializeField]
    private LoadingScreenPage _loadingScreenPage;
    private UnityEngine.UIElements.Button _retryLoadingConnectionButton;

    IEnumerator InitialLoadingScreenFade()
    {
        yield return null;
        _loadingScreenPage.Show();
    }

    private void OnRoomListStateChanged(RoomListState state)
    {
        switch (state)
        {
            case RoomListState.Connecting:
                _loadingScreenPage.UpdateText("Connecting to server...");
                break;
            case RoomListState.Lobby:
                _loadingScreenPage.UpdateText("Connecting to lobby...");
                break;
            case RoomListState.Connected:
                _loadingScreenPage.UpdateText("Connected!");
                StartCoroutine(HideLoadingScreenRoutine());
                break;
            case RoomListState.Error:
                _loadingScreenPage.UpdateText("Connection failed.");
                break;
        }
    }

    IEnumerator HideLoadingScreenRoutine()
    {
        _loadingScreenPage.UpdateText("");
        yield return new WaitForSeconds(1f);

        _loadingScreenPage.TransitionInto(_titleScreenPage, 0.5f);
    }

    [SerializeField]
    private TitleScreenPage _titleScreenPage;

    [SerializeField]
    private RoomsChoicePage _roomsChoicePage;

    [SerializeField]
    private CreateRoomPage _createRoomPage;

    [SerializeField]
    private CreatePublicRoomPage _createPublicRoomPage;

    [SerializeField]
    private ChooseRoomPage _chooseRoomPage;

    [SerializeField]
    private RoomPasswordPage _roomPasswordPage;

    [SerializeField]
    private CharacterSelectionPage _characterSelectionPage;

    [SerializeField]
    private ReadyPage _readyPage;

    void Start()
    {
        // Ensure only loading screen is active at start
        if (_titleScreenPage != null)
            _titleScreenPage.gameObject.SetActive(false);
        if (_roomsChoicePage != null)
            _roomsChoicePage.gameObject.SetActive(false);
        if (_createRoomPage != null)
            _createRoomPage.gameObject.SetActive(false);
        if (_createPublicRoomPage != null)
            _createPublicRoomPage.gameObject.SetActive(false);
        if (_chooseRoomPage != null)
            _chooseRoomPage.gameObject.SetActive(false);
        if (_roomPasswordPage != null)
            _roomPasswordPage.gameObject.SetActive(false);
        if (_characterSelectionPage != null)
            _characterSelectionPage.gameObject.SetActive(false);
        if (_readyPage != null)
            _readyPage.gameObject.SetActive(false);

        StartCoroutine(InitialLoadingScreenFade());
        if (RoomList.Instance != null)
        {
            RoomList.Instance.OnStateChanged += OnRoomListStateChanged;
        }
    }

    [Space(32)]
    [Header("UI Elements")]
    [SerializeField]
    UnityEngine.UI.Button createPublicButton;

    [SerializeField]
    UnityEngine.UI.Button createPrivateButton;

    [SerializeField]
    GameObject lobbyPasswordInput;

    [Space]
    [SerializeField]
    UnityEngine.UI.Button createRoomButton;

    [Space]
    [SerializeField]
    GameObject errorPrefab;

    [SerializeField]
    Transform errorParent;

    [Space]
    [SerializeField]
    GameObject roomListScreen;

    [SerializeField]
    GameObject passwordInputScreen;

    [SerializeField]
    TMP_InputField passwordInputField;

    [SerializeField]
    UnityEngine.UI.Button joinRoomButton;

    [Space]
    [SerializeField]
    GameObject characterSelectionScreen;

    [SerializeField]
    List<GameObject> beforeCharacterSelectionObjects;

    [SerializeField]
    TextMeshProUGUI playerNameText;

    [SerializeField]
    TextMeshProUGUI playerDescriptionText;

    [SerializeField]
    UnityEngine.UI.Button selectCharacterButton;
    String initialCharacterName,
        initialCharacterDescription;

    [Header("Lobby")]
    [SerializeField]
    GameObject lobbyCharacterUIPrefab;

    [SerializeField]
    Transform lobbyCharacterUIParent;

    [Space]
    [SerializeField]
    TMP_InputField roomNameText;

    [SerializeField]
    TMP_InputField roomPasswordText;

    bool debug_mode = true;

    public Dictionary<int, bool> playerReadyStatus = new Dictionary<int, bool>();

    [SerializeField]
    GameObject readyButton;

    [SerializeField]
    GameObject notReadyButton;

    [SerializeField]
    GameObject startGameButton;

    [Header("Connecting Text")]
    public TextMeshProUGUI connectingText;

    [Header("Current Room Info")]
    public string currentRoomName = "";
    public string currentRoomPassword = "";
    public string currentRoomToJoinName = "";
    public string currentInputPassword = "";

    public bool createPublicLobby = false;

    [Header("Character Selection")]
    public List<CharacterBoolPair> characterList = null;

    [SerializeField]
    GameObject characterButtonPrefab;

    [SerializeField]
    Transform characterButtonParent;
    public Dictionary<int, int> playerCharacterSelections = new Dictionary<int, int>();

    [SerializeField]
    List<GameObject> characterSelectionUIElements;

    private void OnDestroy()
    {
        if (RoomList.Instance != null)
        {
            RoomList.Instance.OnStateChanged -= OnRoomListStateChanged;
        }
    }

    void Awake()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.Awake - Start");
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);

        createPublicButton.onClick.AddListener(() =>
        {
            Debug.Log("Debugging Death Respawn: LobbyManager.createPublicButton - Clicked");
            ChangeRoomVisibility(true);
        });
        createPrivateButton.onClick.AddListener(() =>
        {
            Debug.Log("Debugging Death Respawn: LobbyManager.createPrivateButton - Clicked");
            ChangeRoomVisibility(false);
        });

        createRoomButton.onClick.AddListener(CreateRoom);

        roomNameText.onValueChanged.AddListener(ChangeRoomName);
        roomPasswordText.onValueChanged.AddListener(ChangeRoomPassword);

        passwordInputField.onValueChanged.AddListener(ChangeInputPassword);

        joinRoomButton.onClick.AddListener(JoinRoomButtonClicked);

        RoomManager.instance.onPlayerLeft += PlayerLeftRoom;
        RoomManager.instance.onPlayerEntered += PlayerEnteredRoom;
        RoomManager.instance.onPlayerPropertiesUpdated += PlayerPropertiesUpdated;
        RoomManager.instance.onMasterClientSwitched += OnMasterClientSwitched;

        readyButton
            .GetComponent<UnityEngine.UI.Button>()
            .onClick.AddListener(() =>
            {
                Debug.Log("Debugging Death Respawn: LobbyManager.readyButton - Clicked");
                GetComponent<PhotonView>()
                    .RPC(
                        "SetPlayerReadyStatus",
                        RpcTarget.AllBuffered,
                        PhotonNetwork.LocalPlayer.ActorNumber,
                        true
                    );
                UpdateReadyButtonState(true);
            });

        notReadyButton
            .GetComponent<UnityEngine.UI.Button>()
            .onClick.AddListener(() =>
            {
                Debug.Log("Debugging Death Respawn: LobbyManager.notReadyButton - Clicked");
                GetComponent<PhotonView>()
                    .RPC(
                        "SetPlayerReadyStatus",
                        RpcTarget.AllBuffered,
                        PhotonNetwork.LocalPlayer.ActorNumber,
                        false
                    );
                UpdateReadyButtonState(false);
            });

        startGameButton
            .GetComponent<UnityEngine.UI.Button>()
            .onClick.AddListener(() =>
            {
                Debug.Log("Debugging Death Respawn: LobbyManager.startGameButton - Clicked");
                if (!PhotonNetwork.IsMasterClient)
                {
                    Debug.Log(
                        "Debugging Death Respawn: LobbyManager.startGameButton - Not MasterClient, returning"
                    );
                    return;
                }

                if (
                    !playerReadyStatus.Values.All(status => status)
                    || (!debug_mode && PhotonNetwork.CurrentRoom.PlayerCount < 4)
                )
                {
                    Debug.Log(
                        "Debugging Death Respawn: LobbyManager.startGameButton - Not all ready or not enough players"
                    );
                    StartCoroutine(
                        ShowDisplayError(
                            $"<b>Error</b>:\nNot all players are ready or not enough players (need {(debug_mode ? 2 : 4)})."
                        )
                    );
                    return;
                }

                Debug.Log(
                    "Debugging Death Respawn: LobbyManager.startGameButton - Starting Game RPC"
                );
                GetComponent<PhotonView>().RPC("StartGame", RpcTarget.All);
            });

        selectCharacterButton.interactable = false;

        initialCharacterName = playerNameText.text;
        initialCharacterDescription = playerDescriptionText.text;

        for (int i = 0; i < characterList.Count; i++)
        {
            GameObject lobbyUIInstance = Instantiate(
                lobbyCharacterUIPrefab,
                lobbyCharacterUIParent
            );
            LobbyUIObject lobbyUIObject = lobbyUIInstance.GetComponent<LobbyUIObject>();

            lobbyUIObject.characterImageButton.GetComponent<UnityEngine.UI.Image>().sprite =
                characterList[i].character.icon;
            lobbyUIObject.characterImageButton.onClick.RemoveAllListeners();
            lobbyUIObject.characterImageButton.enabled = false;
            lobbyUIObject.characterNameText.GetComponent<TextMeshProUGUI>().text =
                characterList[i]
                    .character.characterName.Split(
                        new[] { ' ' },
                        StringSplitOptions.RemoveEmptyEntries
                    )
                    .FirstOrDefault()
                ?? "Unknown";
            lobbyUIObject
                .characterNameText.GetComponent<UnityEngine.UI.Button>()
                .onClick.RemoveAllListeners();
            lobbyUIObject.characterNicknameInputField.gameObject.SetActive(false);

            lobbyUIObject
                .characterNicknameInputField.GetComponent<TMP_InputField>()
                .onEndEdit.AddListener(
                    (newName) =>
                    {
                        if (
                            PhotonNetwork.NickName != newName
                            && !string.IsNullOrWhiteSpace(newName)
                        )
                        {
                            ChangeNickname(newName);
                            lobbyUIObject.characterNicknameInputField.gameObject.SetActive(false);
                        }
                        else
                        {
                            lobbyUIObject.characterNicknameInputField.gameObject.SetActive(false);
                        }
                    }
                );

            lobbyUIObject.characterNicknameInputField.GetComponent<TMP_InputField>().text = "";
        }

        ChangeNickname(
            PlayerPrefs.GetString("PlayerNickname", $"user{UnityEngine.Random.Range(1000, 9999)}")
        );
        Debug.Log("Debugging Death Respawn: LobbyManager.Awake - End");
    }

    private void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.OnMasterClientSwitched - Start. NewMaster: {newMasterClient.NickName}"
        );
        UpdateUI();
        Debug.Log("Debugging Death Respawn: LobbyManager.OnMasterClientSwitched - End");
    }

    public void ChangeRoomVisibility(bool isPublic)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.ChangeRoomVisibility - Start. Public: {isPublic}"
        );
        lobbyPasswordInput.SetActive(!isPublic);
        createPublicLobby = isPublic;
        Debug.Log("Debugging Death Respawn: LobbyManager.ChangeRoomVisibility - End");
    }

    public void ChangeRoomName(string newName)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.ChangeRoomName - Start. NewName: {newName}"
        );
        currentRoomName = newName;
        Debug.Log("Debugging Death Respawn: LobbyManager.ChangeRoomName - End");
    }

    public void ChangeRoomPassword(string newPassword)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.ChangeRoomPassword - Start. NewPassword: {newPassword}"
        );
        currentRoomPassword = newPassword;
        Debug.Log("Debugging Death Respawn: LobbyManager.ChangeRoomPassword - End");
    }

    public void ChangeInputPassword(string newPassword)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.ChangeInputPassword - Start. NewPassword: {newPassword}"
        );
        currentInputPassword = newPassword;
        Debug.Log("Debugging Death Respawn: LobbyManager.ChangeInputPassword - End");
    }

    public void CreateRoom()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.CreateRoom - Start");
        if (
            string.IsNullOrWhiteSpace(currentRoomName)
            || (!createPublicLobby && string.IsNullOrWhiteSpace(currentRoomPassword))
        )
        {
            Debug.Log("Debugging Death Respawn: LobbyManager.CreateRoom - Invalid input");
            StartCoroutine(ShowDisplayError("<b>Error</b>:\nPlease fill in the fields correctly."));
            return;
        }

        if (RoomList.Instance.cachedRoomList.Exists(r => r.Name == currentRoomName))
        {
            Debug.Log("Debugging Death Respawn: LobbyManager.CreateRoom - Room exists");
            StartCoroutine(
                ShowDisplayError("<b>Error</b>:\nA room with this name already exists.")
            );
            return;
        }

        Debug.Log(
            "Debugging Death Respawn: LobbyManager.CreateRoom - Calling RoomManager.CreateRoom"
        );
        RoomManager.instance.CreateRoom(
            currentRoomName,
            createPublicLobby,
            createPublicLobby ? null : currentRoomPassword
        );
        Debug.Log("Debugging Death Respawn: LobbyManager.CreateRoom - End");
    }

    public void JoinRoom(string roomName)
    {
        Debug.Log($"Debugging Death Respawn: LobbyManager.JoinRoom - Start. RoomName: {roomName}");
        currentRoomToJoinName = roomName;
        RoomInfo room = RoomList.Instance.cachedRoomList.Find(r => r.Name == currentRoomToJoinName);

        if (room == null)
        {
            Debug.Log("Debugging Death Respawn: LobbyManager.JoinRoom - Room not found");
            StartCoroutine(ShowDisplayError("<b>Error</b>:\nRoom not found."));
            return;
        }

        if (room.CustomProperties.ContainsKey("password"))
        {
            Debug.Log(
                "Debugging Death Respawn: LobbyManager.JoinRoom - Room has password, showing input"
            );
            ShowPasswordInputScreen();
        }
        else
        {
            Debug.Log("Debugging Death Respawn: LobbyManager.JoinRoom - Joining room directly");
            PhotonNetwork.JoinRoom(currentRoomToJoinName);
        }
        Debug.Log("Debugging Death Respawn: LobbyManager.JoinRoom - End");
    }

    public void JoinRoomButtonClicked()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.JoinRoomButtonClicked - Start");
        RoomInfo room = RoomList.Instance.cachedRoomList.Find(r => r.Name == currentRoomToJoinName);

        if (room == null)
        {
            Debug.Log(
                "Debugging Death Respawn: LobbyManager.JoinRoomButtonClicked - Room not found"
            );
            StartCoroutine(ShowDisplayError("<b>Error</b>:\nRoom not found."));
            return;
        }

        if (
            !room.CustomProperties.ContainsKey("password")
            || currentInputPassword == room.CustomProperties["password"].ToString()
        )
        {
            Debug.Log(
                "Debugging Death Respawn: LobbyManager.JoinRoomButtonClicked - Password correct or none, joining"
            );
            PhotonNetwork.JoinRoom(currentRoomToJoinName);
        }
        else
        {
            Debug.Log(
                "Debugging Death Respawn: LobbyManager.JoinRoomButtonClicked - Incorrect password"
            );
            StartCoroutine(ShowDisplayError("<b>Error</b>:\nIncorrect password."));
        }
        Debug.Log("Debugging Death Respawn: LobbyManager.JoinRoomButtonClicked - End");
    }

    private void ShowPasswordInputScreen()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.ShowPasswordInputScreen - Start");
        roomListScreen.SetActive(false);
        passwordInputScreen.SetActive(true);
        Debug.Log("Debugging Death Respawn: LobbyManager.ShowPasswordInputScreen - End");
    }

    IEnumerator ShowDisplayError(string message)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.ShowDisplayError - Start. Message: {message}"
        );
        GameObject errorInstance = Instantiate(errorPrefab, errorParent);
        TextMeshProUGUI errorText = errorInstance.GetComponentInChildren<TextMeshProUGUI>();
        errorText.text = message;

        yield return new WaitForSeconds(3f);
        Destroy(errorInstance);
        Debug.Log("Debugging Death Respawn: LobbyManager.ShowDisplayError - End");
    }

    public void StartCharacterSelection()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.StartCharacterSelection - Start");
        foreach (var obj in beforeCharacterSelectionObjects)
        {
            obj.SetActive(false);
        }
        // characterSelectionScreen.SetActive(true); // Old UI
        if (_characterSelectionPage != null)
        {
            _characterSelectionPage.Show();
        }

        // Ensure other pages are hidden
        if (_titleScreenPage != null)
            _titleScreenPage.gameObject.SetActive(false);
        if (_roomsChoicePage != null)
            _roomsChoicePage.gameObject.SetActive(false);
        if (_createRoomPage != null)
            _createRoomPage.gameObject.SetActive(false);
        if (_createPublicRoomPage != null)
            _createPublicRoomPage.gameObject.SetActive(false);
        if (_chooseRoomPage != null)
            _chooseRoomPage.gameObject.SetActive(false);
        if (_roomPasswordPage != null)
            _roomPasswordPage.gameObject.SetActive(false);
        UpdateUI();
        Debug.Log("Debugging Death Respawn: LobbyManager.StartCharacterSelection - End");
    }

    public void SelectCharacterPublic(int index)
    {
        if (PhotonNetwork.LocalPlayer != null)
        {
            GetComponent<PhotonView>()
                .RPC(
                    "SelectCharacter",
                    RpcTarget.AllBuffered,
                    index,
                    PhotonNetwork.LocalPlayer.ActorNumber
                );
        }
    }

    public void SetPlayerReady(bool isReady)
    {
        GetComponent<PhotonView>()
            .RPC(
                "SetPlayerReadyStatus",
                RpcTarget.AllBuffered,
                PhotonNetwork.LocalPlayer.ActorNumber,
                isReady
            );
        UpdateReadyButtonState(isReady);
    }

    public void TryStartGame()
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        if (
            !playerReadyStatus.Values.All(status => status)
            || (!debug_mode && PhotonNetwork.CurrentRoom.PlayerCount < 4)
        )
        {
            StartCoroutine(
                ShowDisplayError(
                    $"<b>Error</b>:\nNot all players are ready or not enough players (need {(debug_mode ? 2 : 4)})."
                )
            );
            return;
        }

        GetComponent<PhotonView>().RPC("StartGame", RpcTarget.All);
    }

    [PunRPC]
    private void SelectCharacter(int characterIndex, int playerActorNumber)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.SelectCharacter - Start. Index: {characterIndex}, Actor: {playerActorNumber}"
        );
        if (playerCharacterSelections.ContainsKey(playerActorNumber))
        {
            int previouslySelectedIndex = playerCharacterSelections[playerActorNumber];
            if (previouslySelectedIndex != characterIndex)
            {
                if (previouslySelectedIndex >= 0 && previouslySelectedIndex < characterList.Count)
                {
                    characterList[previouslySelectedIndex].selected = false;
                }
            }
        }

        if (characterIndex >= 0 && characterIndex < characterList.Count)
        {
            characterList[characterIndex].selected = true;
        }
        else
        {
            Debug.Log(
                "Debugging Death Respawn: LobbyManager.SelectCharacter - Invalid index, returning"
            );
            return;
        }

        playerCharacterSelections[playerActorNumber] = characterIndex;
        UpdateUI();

        if (playerActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
        {
            Debug.Log(
                $"[LOBBYMANAGER] Local player selected character: {characterList[characterIndex].character.characterName}"
            );
            GameManager.instance.selectedCharacter = characterList[characterIndex].character;

            string charName = characterList[characterIndex].character.characterName.ToLower();
            if (charName.Contains("yelena"))
                GameManager.instance.selectedCharacterType = CharacterType.Yelena;
            else if (charName.Contains("jole"))
                GameManager.instance.selectedCharacterType = CharacterType.Jole;
            else if (charName.Contains("jane"))
                GameManager.instance.selectedCharacterType = CharacterType.Jane;
            else if (charName.Contains("williams"))
                GameManager.instance.selectedCharacterType = CharacterType.Williams;

            Debug.Log(
                $"Debugging Death Respawn: LobbyManager.SelectCharacter - Local player set character type to {GameManager.instance.selectedCharacterType}"
            );

            // Activate character preview
            if (characterSelectionUIElements != null)
            {
                foreach (var uiElement in characterSelectionUIElements)
                {
                    if (uiElement != null)
                        uiElement.SetActive(false);
                }
                if (characterIndex >= 0 && characterIndex < characterSelectionUIElements.Count)
                {
                    if (characterSelectionUIElements[characterIndex] != null)
                        characterSelectionUIElements[characterIndex].SetActive(true);
                }
            }
        }
        Debug.Log("Debugging Death Respawn: LobbyManager.SelectCharacter - End");
    }

    public void UpdateUI()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.UpdateUI - Start");

        if (_characterSelectionPage != null && _characterSelectionPage.gameObject.activeSelf)
        {
            _characterSelectionPage.UpdateUI(characterList, playerCharacterSelections);
        }

        if (_readyPage != null && _readyPage.gameObject.activeSelf)
        {
            _readyPage.UpdateUI();
        }

        // Keep old UI update logic for now or comment it out if we are fully switching.
        // For safety, let's keep it but wrap it or just let it run if it doesn't error.
        // But since we are replacing the screens, the old GameObjects might be inactive or null.

        // ... (Old UI Logic below)
        for (int i = 0; i < characterList.Count; i++)
        {
            CharacterBoolPair characterPair = characterList[i];
            Transform buttonTransform = characterButtonParent.GetChild(i);
            UnityEngine.UI.Button characterButton =
                buttonTransform.GetComponent<UnityEngine.UI.Button>();
            UnityEngine.UI.Image characterImage =
                buttonTransform.GetComponent<UnityEngine.UI.Image>();

            characterButton.interactable = !characterPair.selected;

            if (characterImage != null)
            {
                characterImage.sprite = characterPair.character.icon;
            }

            characterButton.onClick.RemoveAllListeners();

            int index = i;
            characterButton.onClick.AddListener(() =>
            {
                Debug.Log(
                    $"Debugging Death Respawn: LobbyManager.UpdateUI.CharacterButton - Clicked index {index}"
                );
                if (PhotonNetwork.LocalPlayer != null)
                {
                    GetComponent<PhotonView>()
                        .RPC(
                            "SelectCharacter",
                            RpcTarget.AllBuffered,
                            index,
                            PhotonNetwork.LocalPlayer.ActorNumber
                        );

                    playerNameText.text = characterList[index].character.characterName;
                    playerDescriptionText.text = characterList[index].character.description;
                    playerDescriptionText.text +=
                        "\n\nPerks:\n" + string.Join("\n", characterList[index].character.perks);

                    foreach (var uiElement in characterSelectionUIElements)
                    {
                        uiElement.SetActive(false);
                    }
                    if (index < characterSelectionUIElements.Count)
                    {
                        characterSelectionUIElements[index].SetActive(true);
                    }
                }
                else { }
            });
        }

        selectCharacterButton.interactable = playerCharacterSelections.ContainsKey(
            PhotonNetwork.LocalPlayer.ActorNumber
        );

        for (int i = 0; i < lobbyCharacterUIParent.childCount; i++)
        {
            GameObject lobbyUIInstance = lobbyCharacterUIParent.GetChild(i).gameObject;
            LobbyUIObject lobbyUIObject = lobbyUIInstance.GetComponent<LobbyUIObject>();

            int? playerActorNumber = GetPlayerActorNumberForCharacter(i);

            if (playerActorNumber.HasValue)
            {
                Player player = PhotonNetwork.CurrentRoom.GetPlayer(playerActorNumber.Value);
                if (player != null)
                {
                    string characterFirstName =
                        characterList[i]
                            .character.characterName.Split(
                                new[] { ' ' },
                                StringSplitOptions.RemoveEmptyEntries
                            )
                            .FirstOrDefault()
                        ?? "Unknown";
                    lobbyUIObject.characterNameText.GetComponent<TextMeshProUGUI>().text =
                        $"{characterFirstName}{(string.IsNullOrEmpty(player.NickName) ? $" (user{player.ActorNumber})" : $" ({player.NickName})")}";

                    bool isLocalPlayer =
                        player.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber;

                    UnityEngine.UI.Button nameButton =
                        lobbyUIObject.characterNameText.GetComponent<UnityEngine.UI.Button>();
                    nameButton.onClick.RemoveAllListeners();
                    nameButton.enabled = isLocalPlayer;
                    if (isLocalPlayer)
                    {
                        nameButton.onClick.AddListener(() =>
                        {
                            lobbyUIObject.characterNicknameInputField.gameObject.SetActive(true);
                            lobbyUIObject
                                .characterNicknameInputField.GetComponent<TMP_InputField>()
                                .text = player.NickName;
                            lobbyUIObject
                                .characterNicknameInputField.GetComponent<TMP_InputField>()
                                .Select();
                        });
                    }

                    lobbyUIObject.characterImageButton.onClick.RemoveAllListeners();
                    lobbyUIObject.characterImageButton.enabled =
                        PhotonNetwork.IsMasterClient && !isLocalPlayer;
                    if (PhotonNetwork.IsMasterClient && !isLocalPlayer)
                    {
                        lobbyUIObject.characterImageButton.onClick.AddListener(() =>
                        {
                            PhotonNetwork.CloseConnection(player);

                            if (playerCharacterSelections.ContainsKey(player.ActorNumber))
                            {
                                int characterIndex = playerCharacterSelections[player.ActorNumber];
                                if (characterIndex >= 0 && characterIndex < characterList.Count)
                                {
                                    characterList[characterIndex].selected = false;
                                }
                                playerCharacterSelections.Remove(player.ActorNumber);
                            }
                            UpdateUI();
                        });
                    }

                    lobbyUIObject.characterNicknameInputField.gameObject.SetActive(false);
                }
            }
            else
            {
                string characterFirstName =
                    characterList[i]
                        .character.characterName.Split(
                            new[] { ' ' },
                            StringSplitOptions.RemoveEmptyEntries
                        )
                        .FirstOrDefault()
                    ?? "Unknown";
                lobbyUIObject.characterNameText.GetComponent<TextMeshProUGUI>().text =
                    characterFirstName;
                lobbyUIObject.characterNameText.GetComponent<UnityEngine.UI.Button>().enabled =
                    false;
                lobbyUIObject.characterNicknameInputField.gameObject.SetActive(false);
                lobbyUIObject.characterImageButton.enabled = false;
                lobbyUIObject.characterImageButton.onClick.RemoveAllListeners();
                lobbyUIObject
                    .characterNameText.GetComponent<UnityEngine.UI.Button>()
                    .onClick.RemoveAllListeners();
            }
        }

        UpdateStartGameButtonState();
        UpdateReadyButtonState(
            playerReadyStatus.ContainsKey(PhotonNetwork.LocalPlayer.ActorNumber)
                && playerReadyStatus[PhotonNetwork.LocalPlayer.ActorNumber]
        );
        Debug.Log("Debugging Death Respawn: LobbyManager.UpdateUI - End");
    }

    private void UpdateStartGameButtonState()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.UpdateStartGameButtonState - Start");
        if (PhotonNetwork.IsMasterClient)
        {
            startGameButton.SetActive(true);
            startGameButton.GetComponent<UnityEngine.UI.Button>().interactable =
                playerReadyStatus.Values.All(status => status)
                    && !debug_mode
                    && PhotonNetwork.CurrentRoom.PlayerCount >= 4
                || debug_mode;
            Debug.Log(
                $"Debugging Death Respawn: LobbyManager.UpdateStartGameButtonState - MasterClient. Interactable: {startGameButton.GetComponent<UnityEngine.UI.Button>().interactable}"
            );
        }
        else
        {
            startGameButton.SetActive(false);
            Debug.Log(
                "Debugging Death Respawn: LobbyManager.UpdateStartGameButtonState - Not MasterClient"
            );
        }
        Debug.Log("Debugging Death Respawn: LobbyManager.UpdateStartGameButtonState - End");
    }

    private void UpdateReadyButtonState(bool isLocalPlayerReady)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.UpdateReadyButtonState - Start. IsReady: {isLocalPlayerReady}"
        );
        readyButton.SetActive(!isLocalPlayerReady);
        notReadyButton.SetActive(isLocalPlayerReady);
        Debug.Log("Debugging Death Respawn: LobbyManager.UpdateReadyButtonState - End");
    }

    private int? GetPlayerActorNumberForCharacter(int characterIndex)
    {
        foreach (var entry in playerCharacterSelections)
        {
            if (entry.Value == characterIndex)
            {
                return entry.Key;
            }
        }
        return null;
    }

    void PlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.PlayerEnteredRoom - Start. Player: {newPlayer.NickName}"
        );
        if (!playerReadyStatus.ContainsKey(newPlayer.ActorNumber))
        {
            playerReadyStatus[newPlayer.ActorNumber] = false;
        }
        UpdateUI();
        Debug.Log("Debugging Death Respawn: LobbyManager.PlayerEnteredRoom - End");
    }

    void PlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.PlayerLeftRoom - Start. Player: {otherPlayer.NickName}, Actor: {otherPlayer.ActorNumber}"
        );

        Debug.Log(
            $"[LobbyManager] Current Selections: {string.Join(", ", playerCharacterSelections.Select(kv => $"{kv.Key}:{kv.Value}"))}"
        );

        if (playerCharacterSelections.ContainsKey(otherPlayer.ActorNumber))
        {
            int characterIndex = playerCharacterSelections[otherPlayer.ActorNumber];
            Debug.Log(
                $"[LobbyManager] Found selection for player {otherPlayer.ActorNumber}: Index {characterIndex}"
            );

            if (characterIndex >= 0 && characterIndex < characterList.Count)
            {
                characterList[characterIndex].selected = false;
                Debug.Log($"[LobbyManager] Deselected character at index {characterIndex}");
            }
            else
            {
                Debug.LogWarning(
                    $"[LobbyManager] Invalid character index {characterIndex} for player {otherPlayer.ActorNumber}"
                );
            }
            playerCharacterSelections.Remove(otherPlayer.ActorNumber);
            Debug.Log($"[LobbyManager] Removed selection for player {otherPlayer.ActorNumber}");
        }
        else
        {
            Debug.Log($"[LobbyManager] No selection found for player {otherPlayer.ActorNumber}");
        }

        if (playerReadyStatus.ContainsKey(otherPlayer.ActorNumber))
        {
            playerReadyStatus.Remove(otherPlayer.ActorNumber);
            Debug.Log($"[LobbyManager] Removed ready status for player {otherPlayer.ActorNumber}");
        }
        UpdateUI();
        Debug.Log("Debugging Death Respawn: LobbyManager.PlayerLeftRoom - End");
    }

    public void LeaveRoom()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.LeaveRoom - Start");
        // Cleanup is now handled in OnLeftRoom to ensure it happens regardless of how we leave (kick, disconnect, button)
        RoomManager.instance.LeaveRoom();
        Debug.Log("Debugging Death Respawn: LobbyManager.LeaveRoom - End");
    }

    private void ResetLobbyState()
    {
        Debug.Log("[LobbyManager] Resetting lobby state...");
        if (selectCharacterButton != null)
            selectCharacterButton.interactable = false;

        if (playerNameText != null)
            playerNameText.text = initialCharacterName;
        if (playerDescriptionText != null)
            playerDescriptionText.text = initialCharacterDescription;

        if (characterSelectionUIElements != null)
        {
            foreach (var character in characterSelectionUIElements)
            {
                if (character != null)
                    character.SetActive(false);
            }
        }

        playerCharacterSelections.Clear();
        if (characterList != null)
        {
            foreach (var characterPair in characterList)
            {
                characterPair.selected = false;
            }
        }

        if (lobbyCharacterUIParent != null)
        {
            for (int i = 0; i < lobbyCharacterUIParent.childCount; i++)
            {
                GameObject lobbyUIInstance = lobbyCharacterUIParent.GetChild(i).gameObject;
                LobbyUIObject lobbyUIObject = lobbyUIInstance.GetComponent<LobbyUIObject>();
                if (lobbyUIObject != null)
                {
                    string firstName =
                        characterList[i]
                            .character.characterName.Split(
                                new[] { ' ' },
                                StringSplitOptions.RemoveEmptyEntries
                            )
                            .FirstOrDefault()
                        ?? "Unknown";
                    if (lobbyUIObject.characterNameText != null)
                        lobbyUIObject.characterNameText.GetComponent<TextMeshProUGUI>().text =
                            firstName;

                    if (
                        lobbyUIObject.characterNameText != null
                        && lobbyUIObject.characterNameText.GetComponent<UnityEngine.UI.Button>()
                            != null
                    )
                        lobbyUIObject
                            .characterNameText.GetComponent<UnityEngine.UI.Button>()
                            .enabled = false;

                    if (lobbyUIObject.characterNicknameInputField != null)
                        lobbyUIObject.characterNicknameInputField.gameObject.SetActive(false);

                    if (lobbyUIObject.characterImageButton != null)
                    {
                        lobbyUIObject.characterImageButton.enabled = false;
                        lobbyUIObject.characterImageButton.onClick.RemoveAllListeners();
                    }

                    if (
                        lobbyUIObject.characterNameText != null
                        && lobbyUIObject.characterNameText.GetComponent<UnityEngine.UI.Button>()
                            != null
                    )
                        lobbyUIObject
                            .characterNameText.GetComponent<UnityEngine.UI.Button>()
                            .onClick.RemoveAllListeners();
                }
            }
        }

        playerReadyStatus.Clear();
        Debug.Log("[LobbyManager] Lobby state reset complete.");
    }

    public void ChangeNickname(string newNickname)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.ChangeNickname - Start. NewNickname: {newNickname}"
        );
        if (PhotonNetwork.LocalPlayer != null && PhotonNetwork.LocalPlayer.NickName != newNickname)
        {
            PhotonNetwork.LocalPlayer.NickName = newNickname;
        }
        Debug.Log("Debugging Death Respawn: LobbyManager.ChangeNickname - End");
    }

    void PlayerPropertiesUpdated(
        Player targetPlayer,
        ExitGames.Client.Photon.Hashtable changedProps
    )
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.PlayerPropertiesUpdated - Start. Player: {targetPlayer.NickName}"
        );
        UpdateUI();
        Debug.Log("Debugging Death Respawn: LobbyManager.PlayerPropertiesUpdated - End");
    }

    [PunRPC]
    void SetPlayerReadyStatus(int playerActorNumber, bool isReady)
    {
        Debug.Log(
            $"Debugging Death Respawn: LobbyManager.SetPlayerReadyStatus - Start. Actor: {playerActorNumber}, Ready: {isReady}"
        );
        playerReadyStatus[playerActorNumber] = isReady;
        UpdateUI();
        Debug.Log("Debugging Death Respawn: LobbyManager.SetPlayerReadyStatus - End");
    }

    [PunRPC]
    void StartGame()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.StartGame - Start");
        RoomManager.instance.LoadGameScene();
        Debug.Log("Debugging Death Respawn: LobbyManager.StartGame - End");
    }

    public override void OnLeftRoom()
    {
        Debug.Log("Debugging Death Respawn: LobbyManager.OnLeftRoom - Start");
        base.OnLeftRoom();

        // Reset internal state
        ResetLobbyState();

        // Reset UI to Title Screen or Rooms Choice
        if (_characterSelectionPage != null)
            _characterSelectionPage.gameObject.SetActive(false);
        if (_readyPage != null)
            _readyPage.gameObject.SetActive(false);

        // We rely on RoomList to reconnect to lobby, which triggers OnRoomListStateChanged
        // But we should ensure we transition to a safe state.
        if (_roomsChoicePage != null)
        {
            // If we have a transition system, use it. But we might be in a disconnected state briefly.
            // Let's just enable the rooms choice page or title screen.
            // _roomsChoicePage.Show(); // Or TransitionInto if we knew the current page.
            // Since we disabled others, we can just Show.
            _roomsChoicePage.Show();
        }
        else if (_titleScreenPage != null)
        {
            _titleScreenPage.Show();
        }
        Debug.Log("Debugging Death Respawn: LobbyManager.OnLeftRoom - End");
    }
}
