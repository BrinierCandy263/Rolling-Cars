using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// OnlineRaceMenu script // Escape menu and results of an online race.
/// The race does not stop while the menu is open, because others are still driving
/// </summary>
public sealed class OnlineRaceMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private Text resultTitleText;
    [SerializeField] private Text[] resultNameTexts;
    [SerializeField] private Text[] resultTimeTexts;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button raceAgainButton;

    [Tooltip("Buttons that only the host may use")]
    [SerializeField] private GameObject[] hostButtons;
    [SerializeField] private GameObject waitForHostText;

    public bool IsPaused => pausePanel.activeSelf;

    private void Start()
    {
        foreach (GameObject button in hostButtons) button.SetActive(NetworkServer.active);
        waitForHostText.SetActive(!NetworkServer.active);
    }

    private void Update()
    {
        if (resultsPanel.activeSelf) return;
        if (Input.GetButtonDown("Cancel") || Input.GetKeyDown(KeyCode.Joystick1Button9)) SetPaused(!IsPaused);
    }

    private void SetPaused(bool isPaused)
    {
        pausePanel.SetActive(isPaused);
        Cursor.visible = isPaused;
        Select(isPaused ? resumeButton : null);
    }

    private static void Select(Button button)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button != null ? button.gameObject : null);
    }

    public void ShowResults(List<OnlineRacer> standings, OnlineRacer player)
    {
        if (!resultsPanel.activeSelf)
        {
            SetPaused(false);
            resultsPanel.SetActive(true);
            Cursor.visible = true;
            if (NetworkServer.active) Select(raceAgainButton);
        }

        resultTitleText.text = player.FinishPlace == 1 ? "You win!" : $"You came {GameMode.Ordinal(player.FinishPlace)}";
        for (int i = 0; i < resultNameTexts.Length; i++)
        {
            bool isUsed = i < standings.Count;
            resultNameTexts[i].text = isUsed ? $"{i + 1}. {standings[i].PlayerName}" : "";
            resultTimeTexts[i].text = !isUsed ? "" : standings[i].HasFinished ? TextManager.FormatTime(standings[i].FinishTime) : "Racing...";
        }
    }

    public void HandleResumeButton() => SetPaused(false);

    public void HandleRaceAgainButton() => CustomNetworkManager.Instance.RestartRace();

    public void HandleLobbyButton() => CustomNetworkManager.Instance.ReturnToLobby();

    public void HandleLeaveButton() => CustomNetworkManager.Instance.Leave();
}
