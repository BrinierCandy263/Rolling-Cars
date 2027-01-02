using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Mirror;
using Mirror.Discovery;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// CustomNetworkManager script // Hosts and joins online games, over Steam or in the local network,
/// keeps the list of players and gives everyone a car when the race starts
/// </summary>
public class CustomNetworkManager : NetworkManager
{
    private const string LobbyScene = "MultiplayerMainMenu";
    private const string PlayerNameKey = "OnlinePlayerName";
    private const int MaxNameLength = 16;
    private const float SearchSeconds = 4f;

    [Header("Rolling Cars")]
    [SerializeField] private GameObject[] carPrefabs;
    [SerializeField] private Transport steamTransport;
    [SerializeField] private Transport localTransport;
    [SerializeField] private NetworkDiscovery discovery;

    // Only the host knows the connections, everybody else gets the list of players from it
    private readonly List<NetworkConnectionToClient> _joined = new List<NetworkConnectionToClient>();
    private int _nextSpawnPoint;
    private bool _isLeaving;
    private bool _wasConnected;
    private Coroutine _search;

    public static CustomNetworkManager Instance => singleton as CustomNetworkManager;

    /// <summary>
    /// Everyone in the lobby, the host is the first one
    /// </summary>
    public static LobbyPlayer[] Players { get; private set; } = new LobbyPlayer[0];

    /// <summary>
    /// Message for the player, shown in the online menu
    /// </summary>
    public static string Notice { get; set; } = "";

    public static int ChosenCar { get; private set; }

    public static string PlayerName
    {
        get => PlayerPrefs.GetString(PlayerNameKey, "");
        set => PlayerPrefs.SetString(PlayerNameKey, value.Trim());
    }

    public static LobbyPlayer LocalPlayer => new LobbyPlayer { name = PlayerName, car = ChosenCar };

    public static bool IsRacing => NetworkServer.active && networkSceneName.StartsWith("Level");
    public static bool IsInLobby => NetworkClient.isConnected && Players.Length > 0;

    public GameObject[] CarPrefabs => carPrefabs;
    public bool IsSearching => _search != null;
    public bool IsLocalGame => transport == localTransport;

    public override void Awake()
    {
        // This object survives scene changes, so the copy in a newly loaded menu is not needed
        if (singleton != null && singleton != this)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        base.Awake();
        discovery.OnServerFound.AddListener(OnLocalGameFound);
    }

    public override void Start()
    {
        base.Start();

        // Without Steam this transport would only report errors
        steamTransport.enabled = SteamLobby.IsAvailable;
    }

    #region Host and join

    public void HostSteam() => Host(steamTransport);

    public void HostLocal()
    {
        if (Host(localTransport)) Advertise();
    }

    /// <summary>
    /// Lets other computers in the local network find this game
    /// </summary>
    private void Advertise()
    {
        try
        {
            discovery.AdvertiseServer();
        }
        catch (SocketException)
        {
            Debug.LogWarning("Other players can not find this game by themselves, they have to type the address");
        }
    }

    private bool Host(Transport newTransport)
    {
        CancelSearch();
        UseTransport(newTransport);

        try
        {
            StartHost();
            return true;
        }
        catch (SocketException)
        {
            NetworkServer.Shutdown();
            Notice = "A game is already hosted on this computer";
            return false;
        }
    }

    public void JoinSteam(string hostSteamId) => Join(steamTransport, hostSteamId);

    /// <summary>
    /// Joins a game in the local network, looks for one if there is no address
    /// </summary>
    public void JoinLocal(string address)
    {
        address = address.Trim();
        if (address.Length > 0)
        {
            Join(localTransport, address);
            return;
        }

        CancelSearch();
        _search = StartCoroutine(SearchLocalGame());
    }

    private void Join(Transport newTransport, string address)
    {
        CancelSearch();
        UseTransport(newTransport);
        networkAddress = address;
        StartClient();
    }

    private void UseTransport(Transport newTransport)
    {
        Notice = "";
        _wasConnected = false;
        transport = newTransport;
        Transport.active = newTransport;
    }

    private IEnumerator SearchLocalGame()
    {
        Notice = "";
        discovery.BroadcastAddress = BroadcastAddress();
        discovery.StartDiscovery();
        yield return new WaitForSecondsRealtime(SearchSeconds);

        CancelSearch();
        Notice = "No game found. Type the address that the host sees";
    }

    private void OnLocalGameFound(ServerResponse game)
    {
        if (IsSearching) Join(localTransport, game.EndPoint.Address.ToString());
    }

    private void CancelSearch()
    {
        if (_search != null) StopCoroutine(_search);
        _search = null;
        discovery.StopDiscovery();
    }

    /// <summary>
    /// Address of this computer in the local network, empty if there is none
    /// </summary>
    public static string LocalAddress()
    {
        try
        {
            // Nothing is sent, this only asks the system which network it would use
            using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                socket.Connect("10.255.255.255", 1);
                return ((IPEndPoint)socket.LocalEndPoint).Address.ToString();
            }
        }
        catch (SocketException)
        {
            return "";
        }
    }

    /// <summary>
    /// Address that reaches every computer in the local network.
    /// Some networks, like phone hotspots, do not accept the general one
    /// </summary>
    private static string BroadcastAddress()
    {
        string own = LocalAddress();
        if (own.Length == 0) return IPAddress.Loopback.ToString();

        foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
        {
            foreach (UnicastIPAddressInformation info in network.GetIPProperties().UnicastAddresses)
            {
                if (info.Address.ToString() != own || info.IPv4Mask == null) continue;

                byte[] address = info.Address.GetAddressBytes();
                byte[] mask = info.IPv4Mask.GetAddressBytes();
                for (int i = 0; i < address.Length; i++) address[i] |= (byte)~mask[i];
                return new IPAddress(address).ToString();
            }
        }
        return "";
    }

    /// <summary>
    /// Leaves the online game and goes to the online menu. If the host leaves, the game ends for everyone
    /// </summary>
    public void Leave()
    {
        _isLeaving = true;
        CancelSearch();
        if (NetworkServer.active) StopHost();
        else StopClient();
        _isLeaving = false;

        ShowMenu();
    }

    private void ShowMenu()
    {
        Players = new LobbyPlayer[0];
        SteamLobby.LeaveLobby();
        if (SceneManager.GetActiveScene().name != LobbyScene) MenuManager.SwitchToScene(MenuName.MultiPlayerOnlineMenu);
    }

    #endregion

    #region Lobby

    public void ChooseCar(int car)
    {
        ChosenCar = car;
        if (NetworkClient.isConnected) NetworkClient.Send(new ChooseCarMessage { car = car });
    }

    [Server]
    public void StartGame(int levelNumber)
    {
        _nextSpawnPoint = 0;
        discovery.StopDiscovery();
        SteamLobby.SetJoinable(false);
        ServerChangeScene($"Level{levelNumber}_Multiplayer");
    }

    [Server]
    public void RestartRace()
    {
        if (NetworkServer.isLoadingScene) return;

        _nextSpawnPoint = 0;
        ServerChangeScene(networkSceneName);
    }

    /// <summary>
    /// Brings all players back to the lobby, where the host can pick another track
    /// </summary>
    [Server]
    public void ReturnToLobby()
    {
        if (NetworkServer.isLoadingScene) return;

        ServerChangeScene(LobbyScene);
        SteamLobby.SetJoinable(true);
        if (IsLocalGame) Advertise();
    }

    private void OnChooseCar(NetworkConnectionToClient conn, ChooseCarMessage message)
    {
        if (!_joined.Contains(conn)) return;

        LobbyPlayer player = PlayerOf(conn);
        player.car = ValidCar(message.car);
        conn.authenticationData = player;
        SendPlayers();
    }

    private void SendPlayers()
    {
        LobbyStateMessage message = new LobbyStateMessage { players = _joined.Select(PlayerOf).ToArray() };
        foreach (NetworkConnectionToClient conn in _joined) conn.Send(message);
    }

    private int ValidCar(int car) => Mathf.Clamp(car, 0, carPrefabs.Length - 1);

    private static LobbyPlayer PlayerOf(NetworkConnectionToClient conn) => (LobbyPlayer)conn.authenticationData;

    /// <summary>
    /// Two players with the same name could not be told apart, so the second one gets a number
    /// </summary>
    private string UniqueName(string wanted)
    {
        string name = new string((wanted ?? "").Where(c => c != '<' && c != '>' && !char.IsControl(c)).ToArray()).Trim();
        if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
        if (name.Length == 0) name = "Player";

        string unique = name;
        for (int number = 2; _joined.Any(conn => PlayerOf(conn).name == unique); number++) unique = $"{name} {number}";
        return unique;
    }

    #endregion

    #region Host events

    public override void OnStartServer()
    {
        _joined.Clear();
        NetworkServer.RegisterHandler<ChooseCarMessage>(OnChooseCar);
    }

    public override void OnServerConnect(NetworkConnectionToClient conn)
    {
        LobbyPlayer player = PlayerOf(conn);
        player.name = UniqueName(player.name);
        player.car = ValidCar(player.car);
        conn.authenticationData = player;

        _joined.Add(conn);
        SendPlayers();
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        if (conn == null) return; // hosting has failed before anyone was connected

        base.OnServerDisconnect(conn);
        if (_joined.Remove(conn) && !_isLeaving) SendPlayers();
    }

    /// <summary>
    /// Called when a player has loaded the scene, so the car never appears before its track
    /// </summary>
    public override void OnServerReady(NetworkConnectionToClient conn)
    {
        base.OnServerReady(conn);
        if (IsRacing && conn.identity == null) SpawnCar(conn);
    }

    private void SpawnCar(NetworkConnectionToClient conn)
    {
        GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("SpawnPoint").OrderBy(x => x.name).ToArray();
        Transform spawnPoint = spawnPoints[_nextSpawnPoint % spawnPoints.Length].transform;
        LobbyPlayer player = PlayerOf(conn);

        GameObject car = Instantiate(carPrefabs[player.car], spawnPoint.position, spawnPoint.rotation);
        car.GetComponent<OnlineRacer>().Init(player.name, _nextSpawnPoint);
        _nextSpawnPoint++;
        NetworkServer.AddPlayerForConnection(conn, car);
    }

    #endregion

    #region Player events

    public override void OnStartClient()
    {
        NetworkClient.RegisterHandler<LobbyStateMessage>(message => Players = message.players);
    }

    public override void OnClientConnect()
    {
        base.OnClientConnect();
        _wasConnected = true;
    }

    public override void OnStopClient()
    {
        if (_isLeaving) return;

        if (Notice.Length == 0)
        {
            Notice = _wasConnected ? "Connection lost, the host has left the game" : "Could not connect to the game, or it is full";
        }
        ShowMenu();
    }

    public override void OnApplicationQuit()
    {
        _isLeaving = true;
        base.OnApplicationQuit();
    }

    #endregion
}
