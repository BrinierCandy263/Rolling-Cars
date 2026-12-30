using System.Collections.Generic;
using Mirror;
using UnityEngine;

/// <summary>
/// OnlineRacer script // One player of an online race: name, lap, place and result.
/// Only the host changes them, so everybody sees the same
/// </summary>
public sealed class OnlineRacer : NetworkBehaviour
{
    private const float NameTagHeight = 9f;

    [SerializeField] private TextMesh nameTag;

    [SyncVar] private string _playerName;
    [SyncVar] private int _startSlot;
    [SyncVar] private int _lap = 1;
    [SyncVar] private int _place;
    [SyncVar] private int _finishPlace;
    [SyncVar] private float _finishTime;

    /// <summary>
    /// All cars in the race
    /// </summary>
    public static readonly List<OnlineRacer> All = new List<OnlineRacer>();

    public string PlayerName => _playerName;
    public int StartSlot => _startSlot;
    public int Lap => _lap;
    public int Place => _place;
    public int FinishPlace => _finishPlace;
    public float FinishTime => _finishTime;
    public bool HasFinished => _finishPlace != 0;

    public TopDownCarController_Multiplayer Car { get; private set; }

    /// <summary>
    /// How far the car got. The host uses it for laps and places, the player for navigation
    /// </summary>
    public RaceProgress Progress { get; private set; }

    // Set while the car is on its way back to the road, seen from the host
    private Vector2? _returningTo;
    private float _returnDeadline;

    private void Awake() => Car = GetComponent<TopDownCarController_Multiplayer>();

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    /// <summary>
    /// Called by the host before the car appears
    /// </summary>
    public void Init(string playerName, int startSlot)
    {
        _playerName = playerName;
        _startSlot = startSlot;
        _place = startSlot + 1;
    }

    public override void OnStartClient()
    {
        nameTag.gameObject.SetActive(!isLocalPlayer);
        nameTag.text = _playerName;
    }

    private void LateUpdate()
    {
        // Always above the car and readable, no matter where the car is facing
        nameTag.transform.SetPositionAndRotation(transform.position + Vector3.up * NameTagHeight, Quaternion.identity);
    }

    public void StartProgress(RacePath path)
    {
        Vector2 position = transform.position;
        Progress = new RaceProgress(path, position, Vector2.Dot(position - path[0], path.DirectionAt(0f)));
    }

    public void Track(float deltaTime)
    {
        Vector2 position = transform.position;

        if (_returningTo != null)
        {
            // The new position arrives a bit later than the message about it
            bool hasReturned = (position - _returningTo.Value).sqrMagnitude < 25f;
            if (!hasReturned && Time.time < _returnDeadline) return;
            _returningTo = null;
            Progress.Returned(position);
        }

        Progress.Track(position, deltaTime);
    }

    /// <summary>
    /// Puts the own car back on the road where it left it, facing the right way
    /// </summary>
    public void PutBackOnRoute(RacePath path, float lane)
    {
        Vector2 direction = path.DirectionAt(Progress.Distance);
        Vector2 position = path.PointAt(Progress.Distance) + new Vector2(direction.y, -direction.x) * lane;
        Car.PlaceAt(position, Vector2.SignedAngle(Vector2.up, direction));
        Progress.Returned(position);
        if (!isServer) CmdReturned(position);
    }

    [Command]
    private void CmdReturned(Vector2 position)
    {
        _returningTo = position;
        _returnDeadline = Time.time + 1f;
    }

    [Server]
    public void SetStanding(int lap, int place)
    {
        _lap = lap;
        _place = place;
    }

    [Server]
    public void SetFinished(int place, float time)
    {
        _finishPlace = place;
        _finishTime = time;
    }
}
