using System;
using UnityEngine;
using UnityEngine.UI;

public class MapSelectorMenu : MenuManager
{
    [SerializeField] private GameObject singlePlayerOptions;
    [SerializeField] private Text opponentsText;
    [SerializeField] private Text difficultyText;

    private void Start()
    {
        singlePlayerOptions.SetActive(GameMode.IsSinglePlayer);
        ShowOptions();
    }

    public void HandleOpponentsButton()
    {
        GameMode.Opponents = GameMode.Opponents % GameMode.MaxOpponents + 1;
        ShowOptions();
    }

    public void HandleDifficultyButton()
    {
        GameMode.Difficulty = (AiDifficulty)(((int)GameMode.Difficulty + 1) % 3);
        ShowOptions();
    }

    private void ShowOptions()
    {
        opponentsText.text = "Opponents: " + GameMode.Opponents;
        difficultyText.text = "Difficulty: " + GameMode.Difficulty;
    }

    public void HandleBackButton()
    {
        MenuManager.SwitchToScene(GameMode.IsSinglePlayer ? MenuName.Car1ChooseMenu : MenuName.Car2ChooseMenu);
    }

    public void HandleMapLevelToggle(int levelIndex)
    {
        TextManager.SetZeroValues();
        MenuManager.SwitchToScene((MenuName)Enum.Parse(typeof(MenuName) , $"Level{levelIndex}"));
    }
}
