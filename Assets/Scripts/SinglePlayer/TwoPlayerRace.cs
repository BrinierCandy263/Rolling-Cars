using UnityEngine;

/// <summary>
/// TwoPlayerRace script // Race of two players on one screen: counts laps along the route,
/// and puts a car back on the road when its player presses the reset key
/// </summary>
[RequireComponent(typeof(RacePath))]
public sealed class TwoPlayerRace : MonoBehaviour
{
    private const float LaneOffset = 4f; // player 1 returns to the left lane, player 2 to the right

    [SerializeField] private KeyCode player1Key = KeyCode.G;
    [SerializeField] private KeyCode player2Key = KeyCode.H;

    private RacePath _path;
    private TopDownCarController[] _cars;
    private RaceProgress[] _progress;
    private TextManager _textManager;
    private bool _isFinished;

    private void Start() => Prepare();

    /// <summary>
    /// How far a player got, 0 is player 1
    /// </summary>
    public RaceProgress ProgressOf(int player)
    {
        Prepare();
        return _progress[player];
    }

    public KeyCode KeyOf(int player) => player == 0 ? player1Key : player2Key;

    private void Prepare()
    {
        if (GameMode.IsSinglePlayer || _cars != null) return;

        _path = GetComponent<RacePath>();
        _path.Prepare();
        _cars = new[] { FindCar("Car1"), FindCar("Car2") };
        _textManager = FindAnyObjectByType<TextManager>(FindObjectsInactive.Include);
        _progress = new RaceProgress[_cars.Length];
        for (int i = 0; i < _cars.Length; i++)
        {
            Vector2 position = _cars[i].transform.position;
            _progress[i] = new RaceProgress(_path, position, Vector2.Dot(position - _path[0], _path.DirectionAt(0f)));
        }
    }

    private static TopDownCarController FindCar(string carTag) => GameObject.FindWithTag(carTag).GetComponent<TopDownCarController>();

    private void FixedUpdate()
    {
        if (_cars == null) return;

        for (int i = 0; i < _cars.Length; i++) _progress[i].Track(_cars[i].transform.position, Time.fixedDeltaTime);
    }

    private void Update()
    {
        if (_cars == null || _isFinished || Time.timeScale == 0f) return;

        CountLaps();

        for (int i = 0; i < _cars.Length; i++)
        {
            if (Input.GetKeyDown(KeyOf(i)) || _progress[i].MustReturn) ResetCar(i);
        }
    }

    private void CountLaps()
    {
        TextManager.CountOfLapsCar1 = Mathf.Min(_progress[0].Lap, TextManager.MaxCountOfLaps);
        TextManager.CountOfLapsCar2 = Mathf.Min(_progress[1].Lap, TextManager.MaxCountOfLaps);
        _textManager.car1LapsText.text = TextManager.CountOfLapsCar1 + "/" + TextManager.MaxCountOfLaps;
        _textManager.car2LapsText.text = TextManager.CountOfLapsCar2 + "/" + TextManager.MaxCountOfLaps;

        int leader = _progress[1].Distance > _progress[0].Distance ? 1 : 0;
        if (_progress[leader].Distance < _path.Length * TextManager.MaxCountOfLaps) return;

        _isFinished = true;
        TextManager.Winner = leader + 1;
        _textManager.StopGame();
    }

    public void ResetCar(int player)
    {
        if (!_cars[player].enabled) return; // waiting for the start

        SinglePlayerRace.PutBackOnRoute(_cars[player], _path, _progress[player], player == 0 ? -LaneOffset : LaneOffset);
    }
}
