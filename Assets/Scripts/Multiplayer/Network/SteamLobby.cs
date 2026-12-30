using Mirror;
using Steamworks;
using UnityEngine;

/// <summary>
/// SteamLobby script // Lets Steam friends find each other: creates a lobby for the host,
/// sends invitations and joins the lobby of a friend
/// </summary>
public class SteamLobby : MonoBehaviour
{
    public static SteamLobby Instance;

    private const string HostAddressKey = "HostAdress";
    private const string GameKey = "game";
    private const string GameName = "Rolling Cars"; // other games in development share the same Steam test id

    private static CSteamID _lobby = CSteamID.Nil;

    private Callback<LobbyCreated_t> _lobbyCreated;
    private Callback<GameLobbyJoinRequested_t> _joinRequest;
    private Callback<LobbyEnter_t> _lobbyEnter;

    public static bool IsAvailable => SteamManager.Initialized;
    public static string SteamName => IsAvailable ? SteamFriends.GetPersonaName() : "";

    private void Start()
    {
        Instance = this;
        _lobby = CSteamID.Nil;
        if (!IsAvailable) return;

        _lobbyCreated = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
        _joinRequest = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequest);
        _lobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEntered);
    }

    public void HostLobby()
    {
        SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, CustomNetworkManager.Instance.maxConnections);
    }

    public void InviteFriend() => SteamFriends.ActivateGameOverlayInviteDialog(_lobby);

    /// <summary>
    /// Joins the first friend who is in a lobby of this game, works without the Steam overlay
    /// </summary>
    public bool JoinFriend()
    {
        int count = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
        for (int i = 0; i < count; i++)
        {
            CSteamID friend = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
            if (!SteamFriends.GetFriendGamePlayed(friend, out FriendGameInfo_t game)) continue;
            if (game.m_gameID.AppID() != SteamUtils.GetAppID() || !game.m_steamIDLobby.IsValid()) continue;

            SteamMatchmaking.JoinLobby(game.m_steamIDLobby);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Nobody can join while a race is running
    /// </summary>
    public static void SetJoinable(bool isJoinable)
    {
        if (_lobby != CSteamID.Nil) SteamMatchmaking.SetLobbyJoinable(_lobby, isJoinable);
    }

    public static void LeaveLobby()
    {
        if (_lobby != CSteamID.Nil) SteamMatchmaking.LeaveLobby(_lobby);
        _lobby = CSteamID.Nil;
    }

    private void OnLobbyCreated(LobbyCreated_t callback)
    {
        if (callback.m_eResult != EResult.k_EResultOK)
        {
            CustomNetworkManager.Notice = "Steam could not create a lobby, try again";
            return;
        }

        _lobby = new CSteamID(callback.m_ulSteamIDLobby);
        SteamMatchmaking.SetLobbyData(_lobby, GameKey, GameName);
        SteamMatchmaking.SetLobbyData(_lobby, HostAddressKey, SteamUser.GetSteamID().ToString());
        CustomNetworkManager.Instance.HostSteam();
    }

    private void OnJoinRequest(GameLobbyJoinRequested_t callback)
    {
        if (NetworkClient.active || NetworkServer.active) CustomNetworkManager.Instance.Leave();
        SteamMatchmaking.JoinLobby(callback.m_steamIDLobby);
    }

    private void OnLobbyEntered(LobbyEnter_t callback)
    {
        CSteamID lobby = new CSteamID(callback.m_ulSteamIDLobby);

        // The host enters its own lobby too
        if (SteamMatchmaking.GetLobbyOwner(lobby) == SteamUser.GetSteamID()) return;

        bool hasEntered = callback.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess;
        if (!hasEntered || SteamMatchmaking.GetLobbyData(lobby, GameKey) != GameName)
        {
            if (hasEntered) SteamMatchmaking.LeaveLobby(lobby);
            CustomNetworkManager.Notice = "Could not join the lobby of your friend";
            return;
        }

        _lobby = lobby;
        CustomNetworkManager.Instance.JoinSteam(SteamMatchmaking.GetLobbyData(lobby, HostAddressKey));
    }
}
