using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SinglePlayerHud script // Place of the player and messages
/// </summary>
public sealed class SinglePlayerHud : MonoBehaviour
{
    [SerializeField] private Text placeText;
    [SerializeField] private Text racersText;
    [SerializeField] private Text messageText;
    [SerializeField] private GameObject messagePanel;

    public void ShowPlace(int place, int racers)
    {
        placeText.text = GameMode.Ordinal(place);
        racersText.text = "of " + racers;
    }

    public void ShowMessage(string message)
    {
        messagePanel.SetActive(message.Length > 0);
        messageText.text = message;
    }
}
