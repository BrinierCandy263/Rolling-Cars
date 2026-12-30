using Mirror;

/// <summary>
/// Player who is waiting in the lobby
/// </summary>
public struct LobbyPlayer
{
    public string name;
    public int car;
}

/// <summary>
/// Host to everyone: who is in the lobby now
/// </summary>
public struct LobbyStateMessage : NetworkMessage
{
    public LobbyPlayer[] players;
}

/// <summary>
/// Player to host: I want to drive this car
/// </summary>
public struct ChooseCarMessage : NetworkMessage
{
    public int car;
}

/// <summary>
/// Player to host: may I join?
/// </summary>
public struct JoinRequestMessage : NetworkMessage
{
    public string version;
    public LobbyPlayer player;
}

/// <summary>
/// Host to player: empty refusal means welcome
/// </summary>
public struct JoinReplyMessage : NetworkMessage
{
    public string refusal;
}
