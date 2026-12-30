using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TurnPanel script // One navigation panel: arrow, distance and the turn after that
/// </summary>
public sealed class TurnPanel : MonoBehaviour
{
    private const float TurnNowDistance = 25f;

    [SerializeField] private RectTransform arrow;
    [SerializeField] private Text turnText;
    [SerializeField] private Text nextTurnText;

    public string TurnMessage => turnText.text;

    /// <summary>
    /// Puts the panel in an upper corner of the screen, with the same gap to both edges
    /// </summary>
    public void Place(bool isLeft)
    {
        RectTransform panel = (RectTransform)transform;
        float side = isLeft ? 0f : 1f;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(side, 1f);
        panel.anchoredPosition = new Vector2(isLeft ? 40f : -40f, -36f);
    }

    public void Show(RacePath.Turn turn, float distance, RacePath.Turn next)
    {
        string side = turn.IsRight ? "right" : "left";
        int metres = Mathf.CeilToInt(distance / 10f) * 10;

        arrow.gameObject.SetActive(true);
        // The picture shows a right turn
        arrow.localScale = new Vector3(turn.IsRight ? 1f : -1f, 1f, 1f);
        turnText.text = distance < TurnNowDistance ? $"Turn {side}!" : $"{metres} m {side}";
        nextTurnText.text = "then " + (next.IsRight ? "right" : "left");
    }

    public void ShowProblem(string problem, KeyCode resetKey, float secondsLeft)
    {
        arrow.gameObject.SetActive(false);
        turnText.text = problem;
        nextTurnText.text = $"press {resetKey} to go back ({Mathf.CeilToInt(secondsLeft)})";
    }
}
