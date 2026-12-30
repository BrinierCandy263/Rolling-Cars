using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// OnlineHud script // Time, laps and nitro of the player in an online race
/// </summary>
public sealed class OnlineHud : MonoBehaviour
{
    [SerializeField] private Text timeText;
    [SerializeField] private Text nameText;
    [SerializeField] private Text lapsText;
    [SerializeField] private NitroBar nitroBar;

    public void Follow(OnlineRacer player)
    {
        nameText.text = player.PlayerName;
        nitroBar.Follow(player.GetComponent<NitroSystemController_Multiplayer>());
    }

    public void Show(float raceTime, int lap, int laps)
    {
        timeText.text = TextManager.FormatTime(raceTime);
        lapsText.text = lap + "/" + laps;
    }
}
