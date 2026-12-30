using System.Collections.Generic;
using System.Linq;
using Mirror;
using UnityEngine;

/// <summary>
/// OnlineRace script // Runs an online race: waits until everybody has loaded the track,
/// starts all players at the same moment and counts laps along the route
/// </summary>
[RequireComponent(typeof(RacePath))]
public sealed class OnlineRace : NetworkBehaviour
{
    private const double CountdownSeconds = 3; // length of the traffic light
    private const double SettleSeconds = 1.5;
    private const float MaxWaitSeconds = 30f;  // a player with problems does not stop the others
    private const float LaneOffset = 4f;

    [SerializeField] private GameObject trafficLight;
    [SerializeField] private OnlineHud hud;
    [SerializeField] private OnlineRaceMenu menu;
    [SerializeField] private SinglePlayerHud placeHudPrefab;
    [SerializeField] private GameObject navigationPrefab;
    [SerializeField] private KeyCode resetKey = KeyCode.R;

    [Tooltip("Off for tracks with only one road, then only problems are shown")]
    [SerializeField] private bool announceTurns = true;

    [SyncVar] private double _startTime; // on the clock of the host, 0 while waiting for players
    [SyncVar] private int _laps;

    private RacePath _path;
    private OnlineRacer _player;
    private SinglePlayerHud _placeHud;
    private TurnPanel _navigation;
    private float _waited;
    private int _finished;

    /// <summary>
    /// Seconds since the start, negative during the countdown
    /// </summary>
    public float RaceTime => _startTime == 0 ? (float)-CountdownSeconds - 1f : (float)(NetworkTime.predictedTime - _startTime);
    public bool HasStarted => _startTime != 0 && RaceTime >= 0f;
    public float RaceLength => _path.Length * _laps;

    private void Awake()
    {
        _path = GetComponent<RacePath>();
        _path.Prepare();
    }

    public override void OnStartServer() => _laps = TextManager.MaxCountOfLaps;

    public override void OnStartClient()
    {
        Cursor.visible = false;
        _placeHud = Instantiate(placeHudPrefab);
        TurnPanel[] panels = Instantiate(navigationPrefab).GetComponentsInChildren<TurnPanel>(true);
        _navigation = panels[0];
        _navigation.Place(false);
        foreach (TurnPanel panel in panels) panel.gameObject.SetActive(false);
    }

    private void FixedUpdate()
    {
        if (!HasStarted) return;

        // The host follows everyone, the other players only themselves
        foreach (OnlineRacer racer in OnlineRacer.All)
        {
            if (!isServer && !racer.isLocalPlayer) continue;
            if (racer.Progress == null) racer.StartProgress(_path);
            racer.Track(Time.fixedDeltaTime);
            if (isServer && !racer.HasFinished && racer.Progress.Distance >= RaceLength) racer.SetFinished(++_finished, RaceTime);
        }

        if (isServer) UpdateStandings();
    }

    private void Update()
    {
        if (isServer && _startTime == 0) WaitForPlayers();
        if (isClient) UpdatePlayer();
    }

    #region Host

    private void WaitForPlayers()
    {
        _waited += Time.unscaledDeltaTime;
        bool isEveryoneHere = NetworkServer.connections.Values.All(conn => !conn.isAuthenticated || conn.isReady && conn.identity != null);
        if (isEveryoneHere || _waited > MaxWaitSeconds) _startTime = NetworkTime.time + SettleSeconds + CountdownSeconds;
    }

    private void UpdateStandings()
    {
        List<OnlineRacer> order = Standings(OnlineRacer.All.Where(racer => racer.Progress != null), racer => -racer.Progress.Distance);
        for (int i = 0; i < order.Count; i++) order[i].SetStanding(Mathf.Min(order[i].Progress.Lap, _laps), i + 1);
    }

    private static List<OnlineRacer> Standings(IEnumerable<OnlineRacer> racers, System.Func<OnlineRacer, float> orderOnTrack)
    {
        return racers.OrderBy(racer => racer.HasFinished ? racer.FinishPlace : int.MaxValue).ThenBy(orderOnTrack).ToList();
    }

    #endregion

    #region Player

    private void UpdatePlayer()
    {
        if (_player == null)
        {
            if (NetworkClient.localPlayer == null) return;
            _player = NetworkClient.localPlayer.GetComponent<OnlineRacer>();
            hud.Follow(_player);
        }

        if (_startTime == 0) _placeHud.ShowMessage("Waiting for other players...");
        else if (!HasStarted) _placeHud.ShowMessage("");

        // The traffic light shows the hud when it is over
        if (RaceTime >= -CountdownSeconds && !trafficLight.activeSelf && !HasStarted) trafficLight.SetActive(true);

        _player.Car.HasControl = HasStarted && !_player.HasFinished && !menu.IsPaused;
        _placeHud.ShowPlace(_player.Place, OnlineRacer.All.Count);

        if (_player.HasFinished)
        {
            _navigation.gameObject.SetActive(false);
            menu.ShowResults(Standings(OnlineRacer.All, racer => racer.Place), _player);
        }
        else if (HasStarted)
        {
            hud.Show(RaceTime, _player.Lap, _laps);
            if (_player.Progress != null) HelpPlayer(_player.Progress);
        }
    }

    /// <summary>
    /// Shows the way, and lets a lost player return to the road
    /// </summary>
    private void HelpPlayer(RaceProgress progress)
    {
        bool isLost = progress.IsOffRoute || progress.IsWrongWay;
        _navigation.gameObject.SetActive(isLost || announceTurns);
        if (isLost)
        {
            _navigation.ShowProblem(progress.IsOffRoute ? "Off route" : "Wrong way!", resetKey, progress.SecondsUntilReturn);
        }
        else if (announceTurns)
        {
            RacePath.Turn turn = _path.NextTurn(progress.Distance, out float distance, out RacePath.Turn next);
            _navigation.Show(turn, distance, next);
        }

        if (Input.GetKeyDown(resetKey) || progress.MustReturn) ResetCar();
    }

    public void ResetCar()
    {
        if (_player.Car.HasControl || _player.Progress.MustReturn) _player.PutBackOnRoute(_path, _player.StartSlot % 2 == 0 ? -LaneOffset : LaneOffset);
    }

    #endregion
}
