using UnityEngine;

/// <summary>
/// MainMenu script // The Main Menu which process
/// Quit Button, Play Button and Settings Button
/// </summary>
public sealed class MainMenu : MenuManager
{
    private TextManager _textManager;

    private void Awake()
    {
        _textManager = new TextManager();
    }

    /// <summary>
    /// Handles the on click event from the play button
    /// </summary>
    public void HandlePlayButtonOnClickEvent()
    {
        StartChoosing(false);
    }

    /// <summary>
    /// Handles the on click event from the race against AI button
    /// </summary>
    public void HandleSinglePlayerButtonOnClickEvent()
    {
        StartChoosing(true);
    }

    private static void StartChoosing(bool isSinglePlayer)
    {
        GameMode.IsSinglePlayer = isSinglePlayer;
        TextManager.SetZeroValues();
        MenuManager.SwitchToScene(MenuName.Car1ChooseMenu);
    }

    /// <summary>
    /// Handles the on click event from the play button
    /// </summary>
    public void HandlePlayOnlineButtonOnClickEvent()
    {
        MenuManager.SwitchToScene(MenuName.MultiPlayerOnlineMenu);
    }

    /// <summary>
    /// Handles the on click event from the settings button
    /// </summary>
    public void HandleSettingsButtonOnClickEvent()
    {
        MenuManager.SwitchToScene(MenuName.Settings);
    }

    /// <summary>
    /// Handles the on click event from the quit button
    /// </summary>
    public override void HandleQuitButtonOnClickEvent()
    {
        Application.Quit();
    }
}
