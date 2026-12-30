using System.Collections;
using Mirror;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// NetworkGameButtons script // The online menu: first the player hosts or joins a game,
/// then everybody waits in the lobby until the host picks a track
/// </summary>
public class NetworkGameButtons : MonoBehaviour
{
    [Header("Host or join")]
    [SerializeField] private GameObject connectPanel;
    [SerializeField] private InputField nameInput;
    [SerializeField] private InputField addressInput;
    [SerializeField] private Button hostSteamButton;
    [SerializeField] private Button joinSteamButton;
    [SerializeField] private Text steamHintText;

    [Header("Lobby")]
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private Text playersTitleText;
    [SerializeField] private Text[] playerTexts;
    [SerializeField] private Text howToJoinText;
    [SerializeField] private Image carImage;
    [SerializeField] private Text carNameText;
    [SerializeField] private string[] carNames;
    [SerializeField] private Button inviteButton;
    [SerializeField] private Button[] trackButtons;
    [SerializeField] private Text trackLabel;

    [Header("Both")]
    [SerializeField] private Text backButtonText;
    [SerializeField] private Text messageText;

    private Coroutine _message;
    private string _localAddress;

    private static CustomNetworkManager Manager => CustomNetworkManager.Instance;
    private static bool IsConnecting => NetworkClient.active && !CustomNetworkManager.IsInLobby;

    private void Start()
    {
        Cursor.visible = true;
        _localAddress = CustomNetworkManager.LocalAddress();

        bool hasSteam = SteamLobby.IsAvailable;
        hostSteamButton.interactable = hasSteam;
        joinSteamButton.interactable = hasSteam;
        steamHintText.text = hasSteam ? "Play with your Steam friends anywhere" : "Start Steam, then restart the game";

        nameInput.text = CustomNetworkManager.PlayerName.Length > 0 ? CustomNetworkManager.PlayerName : SteamLobby.SteamName;
        Update();
    }

    private void Update()
    {
        bool isInLobby = CustomNetworkManager.IsInLobby;
        connectPanel.SetActive(!isInLobby);
        lobbyPanel.SetActive(isInLobby);
        backButtonText.text = isInLobby ? "Leave" : IsConnecting || Manager.IsSearching ? "Cancel" : "Back";

        if (isInLobby) ShowLobby();

        if (CustomNetworkManager.Notice.Length > 0)
        {
            ShowMessage(CustomNetworkManager.Notice, 6f);
            CustomNetworkManager.Notice = "";
        }
        else if (_message == null)
        {
            messageText.text = Manager.IsSearching ? "Looking for a game..." : IsConnecting ? "Connecting..." : "";
        }
    }

    private void ShowLobby()
    {
        LobbyPlayer[] players = CustomNetworkManager.Players;
        playersTitleText.text = $"Players  {players.Length}/{Manager.maxConnections}";
        for (int i = 0; i < playerTexts.Length; i++) playerTexts[i].text = i < players.Length ? $"{i + 1}. {players[i].name}" : "";

        int car = CustomNetworkManager.ChosenCar;
        carImage.sprite = Manager.CarPrefabs[car].GetComponent<SpriteRenderer>().sprite;
        carNameText.text = carNames[car];

        bool isHost = NetworkServer.active;
        inviteButton.gameObject.SetActive(isHost && !Manager.IsLocalGame);
        howToJoinText.text = !isHost || !Manager.IsLocalGame ? ""
            : _localAddress.Length > 0 ? "Your address:  " + _localAddress : "You are not connected to a network";

        foreach (Button button in trackButtons) button.interactable = isHost;
        trackLabel.text = !isHost ? "Waiting for the host to pick a track"
            : players.Length < 2 ? "Waiting for other players to join" : "Pick a track to start the race";
    }

    #region Buttons

    public void HandleHostSteamButton()
    {
        if (!CanConnect()) return;
        ShowMessage("Creating a lobby...", 3f);
        SteamLobby.Instance.HostLobby();
    }

    public void HandleJoinSteamButton()
    {
        if (!CanConnect()) return;
        if (SteamLobby.Instance.JoinFriend()) ShowMessage("Joining...", 3f);
        else ShowMessage("None of your friends is hosting a game now", 4f);
    }

    public void HandleHostLocalButton()
    {
        if (CanConnect()) Manager.HostLocal();
    }

    public void HandleJoinLocalButton()
    {
        if (CanConnect()) Manager.JoinLocal(addressInput.text);
    }

    private bool CanConnect()
    {
        if (NetworkClient.active || NetworkServer.active || Manager.IsSearching) return false;

        CustomNetworkManager.PlayerName = nameInput.text;
        HideMessage();
        return true;
    }

    public void HandleCarButton() => Manager.ChooseCar((CustomNetworkManager.ChosenCar + 1) % Manager.CarPrefabs.Length);

    public void InviteFriend() => SteamLobby.Instance.InviteFriend();

    public void StartGame(int levelNumber)
    {
        if (!NetworkServer.active || NetworkServer.isLoadingScene) return;

        if (CustomNetworkManager.Players.Length < 2)
        {
            ShowMessage("You need at least one more player", 3f);
            return;
        }

        Manager.StartGame(levelNumber);
    }

    /// <summary>
    /// Leaves the lobby, stops connecting, or goes back to the main menu
    /// </summary>
    public void HandleBackButton()
    {
        if (NetworkClient.active || NetworkServer.active || Manager.IsSearching) Manager.Leave();
        else MenuManager.SwitchToScene(MenuName.MainMenu);
    }

    #endregion

    private void ShowMessage(string message, float duration)
    {
        HideMessage();
        messageText.text = message;
        _message = StartCoroutine(HideMessageLater(duration));
    }

    private void HideMessage()
    {
        if (_message != null) StopCoroutine(_message);
        _message = null;
    }

    private IEnumerator HideMessageLater(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        _message = null;
    }
}
