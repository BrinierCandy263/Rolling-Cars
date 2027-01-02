using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SinglePlayerRace script // Race of one player against computer drivers:
/// puts the cars on the grid, shows one full screen and counts laps and places
/// </summary>
[RequireComponent(typeof(RacePath))]
public sealed class SinglePlayerRace : MonoBehaviour
{
    private sealed class Racer
    {
        public TopDownCarController Car;
        public RaceProgress Progress;
        public int FinishPlace;
    }

    private const float RowLength = 13f;
    private const float ColumnOffset = 6.3f;

    [SerializeField] private GameObject[] opponentCars;
    [SerializeField] private SinglePlayerHud hudPrefab;

    private readonly List<Racer> _racers = new List<Racer>();
    private RacePath _path;
    private Racer _player;
    private SinglePlayerHud _hud;
    private TextManager _textManager;
    private int _finished;

    public int PlayerPlace { get; private set; }
    public int RacerCount => _racers.Count;
    public RaceProgress PlayerProgress => _player.Progress;

    /// <summary>
    /// Creates all cars, the player starts from the last place
    /// </summary>
    public void Begin(GameObject playerCar, Vector2 frontRow)
    {
        _path = GetComponent<RacePath>();
        _path.Prepare();
        ShowOneScreen();

        float frontRowDistance = Vector2.Dot(frontRow - _path[0], _path.DirectionAt(0f));
        int opponents = Mathf.Clamp(GameMode.Opponents, 1, GameMode.MaxOpponents);

        _player = AddRacer(playerCar, opponents, frontRowDistance);
        List<TopDownCarController> cars = new List<TopDownCarController> { _player.Car };

        // The first opponent has a car as fast as the player's, so there is always somebody to fight with
        List<GameObject> choice = opponentCars.OrderBy(car => Random.value).ToList();
        int rival = choice.FindIndex(car => Mathf.Approximately(car.GetComponent<TopDownCarController>().MaxSpeed, _player.Car.MaxSpeed));
        if (rival > 0) (choice[0], choice[rival]) = (choice[rival], choice[0]);

        RacingLine line = new RacingLine(_path);
        for (int i = 0; i < opponents; i++)
        {
            Racer racer = AddRacer(choice[i % choice.Count], i, frontRowDistance);
            racer.Car.gameObject.tag = "Untagged";
            racer.Car.gameObject.name = "Opponent " + (i + 1);
            cars.Add(racer.Car);

            float lane = (i % 2 == 0 ? -1f : 1f) * Random.Range(0f, 1f);
            racer.Car.gameObject.AddComponent<AiDriver>().Init(line, racer.Progress, _player.Progress, _player.Car, cars, GameMode.Difficulty, lane);
        }

        PlayerPlace = _racers.Count;
        GameMode.PlayerPlace = 0;
        _hud = Instantiate(hudPrefab);
        _hud.ShowPlace(PlayerPlace, _racers.Count);
        _textManager = FindAnyObjectByType<TextManager>(FindObjectsInactive.Include);
    }

    /// <summary>
    /// Puts a car back on the road where it left it, facing the right way
    /// </summary>
    public static void PutBackOnRoute(TopDownCarController car, RacePath path, RaceProgress progress, float lane)
    {
        Vector2 direction = path.DirectionAt(progress.Distance);
        Vector2 position = path.PointAt(progress.Distance) + new Vector2(direction.y, -direction.x) * lane;
        car.PlaceAt(position, Vector2.SignedAngle(Vector2.up, direction));
        progress.Returned(position);
    }

    private Racer AddRacer(GameObject prefab, int slot, float frontRowDistance)
    {
        float distance = frontRowDistance - slot / 2 * RowLength;
        Vector2 direction = _path.DirectionAt(distance);
        Vector2 position = _path.PointAt(distance) + new Vector2(direction.y, -direction.x) * (slot % 2 == 0 ? -ColumnOffset : ColumnOffset);

        GameObject car = Instantiate(prefab, position, Quaternion.identity);
        Racer racer = new Racer
        {
            Car = car.GetComponent<TopDownCarController>(),
            Progress = new RaceProgress(_path, position, distance)
        };
        _racers.Add(racer);
        return racer;
    }

    private void ShowOneScreen()
    {
        SetActive("Camera 2", false);
        SetActive("Car2 Camera", false);
        SetActive("Player2Panel", false);
        GameObject.Find("Camera 1").GetComponent<Camera>().rect = new Rect(0f, 0f, 1f, 1f);

        // Only hidden, because the pause menu looks for this object
        GameObject divider = GameObject.FindWithTag("DividerLine");
        if (divider != null) divider.GetComponent<Image>().enabled = false;
    }

    private static void SetActive(string objectName, bool isActive)
    {
        GameObject found = GameObject.Find(objectName);
        if (found != null) found.SetActive(isActive);
    }

    private void FixedUpdate()
    {
        if (_player == null || !_player.Car.enabled) return; // two player mode, or waiting for the start

        foreach (Racer racer in _racers)
        {
            racer.Progress.Track(racer.Car.transform.position, Time.fixedDeltaTime);
            if (racer.FinishPlace == 0 && racer.Progress.Distance >= _path.Length * TextManager.MaxCountOfLaps) racer.FinishPlace = ++_finished;
        }
    }

    private void Update()
    {
        if (_player == null || Time.timeScale == 0f || GameMode.PlayerPlace != 0) return;

        PlayerPlace = _player.FinishPlace != 0
            ? _player.FinishPlace
            : 1 + _racers.Count(racer => racer != _player && (racer.FinishPlace != 0 || racer.Progress.Distance >= _player.Progress.Distance));

        _hud.ShowPlace(PlayerPlace, _racers.Count);
        _textManager.car1LapsText.text = Mathf.Min(_player.Progress.Lap, TextManager.MaxCountOfLaps) + "/" + TextManager.MaxCountOfLaps;

        if (_player.FinishPlace != 0)
        {
            GameMode.PlayerPlace = PlayerPlace;
            _hud.gameObject.SetActive(false);
            _textManager.StopGame();
            return;
        }

        HelpPlayer();
    }

    /// <summary>
    /// Warns when the player goes the wrong way, R puts the car back on the road
    /// </summary>
    private void HelpPlayer()
    {
        if (!_player.Car.enabled) return;

        int secondsLeft = Mathf.CeilToInt(_player.Progress.SecondsUntilReturn);
        if (_player.Progress.IsOffRoute) _hud.ShowMessage($"Off the route - press R to go back ({secondsLeft})");
        else if (_player.Progress.IsWrongWay) _hud.ShowMessage($"Wrong way - press R to go back ({secondsLeft})");
        else _hud.ShowMessage("");

        if (Input.GetKeyDown(KeyCode.R) || _player.Progress.MustReturn) PutBackOnRoute(_player.Car, _path, _player.Progress, 0f);
    }
}
