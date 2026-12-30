using UnityEngine;

/// <summary>
/// TurnNavigator script // Tells each player where the next turn is.
/// Works against the computer and with two players on one screen
/// </summary>
[RequireComponent(typeof(RacePath))]
public sealed class TurnNavigator : MonoBehaviour
{
    private sealed class Guide
    {
        public RaceProgress Progress;
        public TurnPanel Panel;
        public KeyCode ResetKey;
    }

    [SerializeField] private GameObject hudPrefab;

    [Tooltip("Off for tracks with only one road, then only problems are shown")]
    [SerializeField] private bool announceTurns = true;

    private RacePath _path;
    private Guide[] _guides;

    private void Start()
    {
        _path = GetComponent<RacePath>();
        _path.Prepare();

        TurnPanel[] panels = Instantiate(hudPrefab).GetComponentsInChildren<TurnPanel>(true);
        if (GameMode.IsSinglePlayer)
        {
            panels[0].Place(false);
            panels[1].gameObject.SetActive(false);
            _guides = new[] { new Guide { Progress = GetComponent<SinglePlayerRace>().PlayerProgress, Panel = panels[0] } };
        }
        else
        {
            TwoPlayerRace players = GetComponent<TwoPlayerRace>();
            _guides = new Guide[2];
            for (int i = 0; i < _guides.Length; i++)
            {
                panels[i].Place(i == 0);
                _guides[i] = new Guide { Progress = players.ProgressOf(i), Panel = panels[i], ResetKey = players.KeyOf(i) };
            }
        }
    }

    private void Update()
    {
        foreach (Guide guide in _guides)
        {
            bool isLost = guide.Progress.IsOffRoute || guide.Progress.IsWrongWay;

            // Against the computer the race shows its own message
            guide.Panel.gameObject.SetActive(isLost ? !GameMode.IsSinglePlayer : announceTurns);
            if (isLost)
            {
                guide.Panel.ShowProblem(guide.Progress.IsOffRoute ? "Off route" : "Wrong way!", guide.ResetKey, guide.Progress.SecondsUntilReturn);
            }
            else if (announceTurns)
            {
                RacePath.Turn turn = _path.NextTurn(guide.Progress.Distance, out float distance, out RacePath.Turn next);
                guide.Panel.Show(turn, distance, next);
            }
        }
    }
}
