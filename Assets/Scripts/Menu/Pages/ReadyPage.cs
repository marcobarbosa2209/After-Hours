using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UIElements;

public class ReadyPage : LobbyPage
{
    private Button _readyButton;
    private Button _notReadyButton;
    private Button _startGameButton;
    private Button _leaveButton;

    private Button _yelenaBtn;
    private Button _williamsBtn;
    private Button _joleBtn;
    private Button _janeBtn;

    protected override void Awake()
    {
        _containerName = "RS-Container";
        base.Awake();
    }

    protected override void BindElements()
    {
        var root = _document.rootVisualElement;
        _readyButton = root.Q<Button>("RS-ReadyButton");
        _notReadyButton = root.Q<Button>("RS-NotReadyButton");
        _startGameButton = root.Q<Button>("RS-StartGameButton");
        _leaveButton = root.Q<Button>("RS-LeaveButton");

        _yelenaBtn = root.Q<Button>("RS-CharacterYelenaButton");
        _williamsBtn = root.Q<Button>("RS-CharacterWilliamsButton");
        _joleBtn = root.Q<Button>("RS-CharacterJoleButton");
        _janeBtn = root.Q<Button>("RS-CharacterJaneButton");

        if (_readyButton != null)
        {
            _readyButton.clicked += () => OnReadyClicked(true);
        }

        if (_notReadyButton != null)
        {
            _notReadyButton.clicked += () => OnReadyClicked(false);
        }

        if (_startGameButton != null)
        {
            _startGameButton.clicked += OnStartGameClicked;
        }

        if (_leaveButton != null)
        {
            _leaveButton.clicked += OnLeaveClicked;
        }

        BindCharacterButton(_yelenaBtn, "Yelena");
        BindCharacterButton(_williamsBtn, "Williams");
        BindCharacterButton(_joleBtn, "Jole");
        BindCharacterButton(_janeBtn, "Jane");
    }

    private void BindCharacterButton(Button btn, string charNamePart)
    {
        if (btn != null)
        {
            btn.clicked += () => OnCharacterClicked(charNamePart);
        }
    }

    private void OnReadyClicked(bool ready)
    {
        Debug.Log($"[ReadyPage] Ready clicked: {ready}");
        LobbyManager.instance.SetPlayerReady(ready);
    }

    private void OnStartGameClicked()
    {
        Debug.Log("[ReadyPage] Start Game clicked.");
        LobbyManager.instance.TryStartGame();
    }

    private void OnLeaveClicked()
    {
        Debug.Log("[ReadyPage] Leave clicked.");
        LobbyManager.instance.LeaveRoom();
    }

    private void OnCharacterClicked(string charNamePart)
    {
        if (!PhotonNetwork.IsMasterClient)
            return;

        Debug.Log($"[ReadyPage] Master clicked on character: {charNamePart}");

        // Find the player who selected this character
        int targetActorNumber = -1;

        foreach (var kvp in LobbyManager.instance.playerCharacterSelections)
        {
            int charIndex = kvp.Value;
            if (charIndex >= 0 && charIndex < LobbyManager.instance.characterList.Count)
            {
                string charName = LobbyManager
                    .instance
                    .characterList[charIndex]
                    .character
                    .characterName;
                if (charName.IndexOf(charNamePart, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    targetActorNumber = kvp.Key;
                    break;
                }
            }
        }

        if (targetActorNumber != -1)
        {
            Player targetPlayer = PhotonNetwork.CurrentRoom.GetPlayer(targetActorNumber);
            if (targetPlayer != null && !targetPlayer.IsLocal)
            {
                Debug.Log($"[ReadyPage] Kicking player: {targetPlayer.NickName}");
                PhotonNetwork.CloseConnection(targetPlayer);
            }
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        UpdateUI();
    }

    public override void Show()
    {
        base.Show();
        UpdateUI();
    }

    public void UpdateUI()
    {
        if (LobbyManager.instance == null)
            return;

        bool isReady = false;
        if (
            LobbyManager.instance.playerReadyStatus.ContainsKey(
                PhotonNetwork.LocalPlayer.ActorNumber
            )
        )
        {
            isReady = LobbyManager.instance.playerReadyStatus[
                PhotonNetwork.LocalPlayer.ActorNumber
            ];
        }

        if (_readyButton != null)
            _readyButton.style.display = isReady ? DisplayStyle.None : DisplayStyle.Flex;
        if (_notReadyButton != null)
            _notReadyButton.style.display = isReady ? DisplayStyle.Flex : DisplayStyle.None;

        if (_startGameButton != null)
        {
            bool isMaster = PhotonNetwork.IsMasterClient;
            _startGameButton.style.display = isMaster ? DisplayStyle.Flex : DisplayStyle.None;

            if (isMaster)
            {
                // Check if all players are ready
                bool allReady =
                    LobbyManager.instance.playerReadyStatus.Count
                        == PhotonNetwork.CurrentRoom.PlayerCount
                    && LobbyManager.instance.playerReadyStatus.Values.All(x => x);

                // Also check min players if needed, but user said "only clickable when all other players are ready"
                _startGameButton.SetEnabled(allReady);
                _startGameButton.style.opacity = allReady ? 1f : 0.5f;
            }
        }

        // Update character buttons visual state (optional: show who selected what?)
        // The user didn't explicitly ask to show WHO selected what on the button,
        // but implied the buttons are for kicking.
        // We might want to disable buttons for characters that are not selected?
        // Or maybe the buttons are always there.
        // For now, let's leave them as is, but maybe we should only enable them if someone selected them?
        // The user said "when the master server clicks on someone's character", implying it's occupied.
        // If we want to be fancy, we could disable interaction if no one has selected it.

        UpdateCharacterButtonState(_yelenaBtn, "Yelena");
        UpdateCharacterButtonState(_williamsBtn, "Williams");
        UpdateCharacterButtonState(_joleBtn, "Jole");
        UpdateCharacterButtonState(_janeBtn, "Jane");
    }

    private void UpdateCharacterButtonState(Button btn, string charNamePart)
    {
        if (btn == null)
            return;

        bool isSelected = false;
        bool isMyCharacter = false;

        foreach (var kvp in LobbyManager.instance.playerCharacterSelections)
        {
            int charIndex = kvp.Value;
            if (charIndex >= 0 && charIndex < LobbyManager.instance.characterList.Count)
            {
                string charName = LobbyManager
                    .instance
                    .characterList[charIndex]
                    .character
                    .characterName;
                if (charName.IndexOf(charNamePart, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    isSelected = true;
                    if (kvp.Key == PhotonNetwork.LocalPlayer.ActorNumber)
                    {
                        isMyCharacter = true;
                    }
                    break;
                }
            }
        }

        // Only Master Client can kick, and can't kick themselves
        bool canKick = PhotonNetwork.IsMasterClient && isSelected && !isMyCharacter;
        btn.SetEnabled(canKick);
    }
}
