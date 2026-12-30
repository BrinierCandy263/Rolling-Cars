using System.Collections;
using Mirror;
using UnityEngine;

/// <summary>
/// OnlineAuthenticator script // Decides who may join the host,
/// and tells the player the reason if it is not possible
/// </summary>
public sealed class OnlineAuthenticator : NetworkAuthenticator
{
    public override void OnStartServer() => NetworkServer.RegisterHandler<JoinRequestMessage>(OnJoinRequest, false);

    public override void OnStopServer() => NetworkServer.UnregisterHandler<JoinRequestMessage>();

    public override void OnStartClient() => NetworkClient.RegisterHandler<JoinReplyMessage>(OnJoinReply, false);

    public override void OnStopClient() => NetworkClient.UnregisterHandler<JoinReplyMessage>();

    public override void OnClientAuthenticate()
    {
        NetworkClient.Send(new JoinRequestMessage { version = Application.version, player = CustomNetworkManager.LocalPlayer });
    }

    private void OnJoinRequest(NetworkConnectionToClient conn, JoinRequestMessage request)
    {
        if (conn.isAuthenticated) return;

        string refusal = "";
        if (request.version != Application.version) refusal = "The host has another version of the game";
        else if (CustomNetworkManager.IsRacing) refusal = "A race is already running, try again when it is over";

        conn.Send(new JoinReplyMessage { refusal = refusal });
        if (refusal.Length > 0)
        {
            StartCoroutine(RejectLater(conn));
            return;
        }

        conn.authenticationData = request.player;
        ServerAccept(conn);
    }

    /// <summary>
    /// The reply needs a moment to arrive before the connection is closed
    /// </summary>
    private IEnumerator RejectLater(NetworkConnectionToClient conn)
    {
        yield return new WaitForSecondsRealtime(1f);
        ServerReject(conn);
    }

    private void OnJoinReply(JoinReplyMessage reply)
    {
        if (reply.refusal.Length == 0)
        {
            ClientAccept();
            return;
        }

        CustomNetworkManager.Notice = reply.refusal;
        ClientReject();
    }
}
