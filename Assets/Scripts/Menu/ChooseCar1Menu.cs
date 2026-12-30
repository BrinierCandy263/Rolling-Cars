using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;

public sealed class ChooseCarMenu1 : MonoBehaviour
{
 [SerializeField] private List<GameObject> carOptions;

    [SerializeField] private Slider driftSlider;
    [SerializeField] private Slider accelerationSlider;
    [SerializeField] private Slider turnFactorSlider;
    [SerializeField] private Slider nitroBoost;
    [SerializeField] private Image carImage;
    [SerializeField] private Text carNameText;
    [SerializeField] private Text titleText;
    [SerializeField] private Text selectButtonText;
    [SerializeField] private Text controlsText;
    [SerializeField] private List<GameObject> selectionFrames;
    [SerializeField] private List<Text> carNames;

    protected static GameObject _choosedCar = null;
    public static GameObject ChoosedCar {get => _choosedCar;}

    /// <summary>
    /// Shows the last chosen car, or the first one, so the screen is never empty
    /// </summary>
    private void Start()
    {
        if (GameMode.IsSinglePlayer)
        {
            titleText.text = "Pick your car";
            selectButtonText.text = "Next: pick a track";
            controlsText.text = controlsText.text.Replace("Reset: G", "Reset: R");
        }

        HandleChooseButton(Mathf.Max(0, carOptions.IndexOf(_choosedCar)));
    }

    public void HandleChooseButton(int choosedCarIndex)
    {
        _choosedCar = carOptions[choosedCarIndex];

        SpriteRenderer carSpriteRenderer = _choosedCar.GetComponent<SpriteRenderer>();
        TopDownCarController carInputHandler = GetCarInputHandler();

        carImage.sprite = carSpriteRenderer.sprite;
        driftSlider.value = carInputHandler.DriftFactor;

        accelerationSlider.value = carInputHandler.AccelerationFactor;
        turnFactorSlider.value = carInputHandler.TurnFactor;
        
        nitroBoost.value = carInputHandler.NitroBoost;

        carNameText.text = carNames[choosedCarIndex].text;
        for (int i = 0; i < selectionFrames.Count; i++) selectionFrames[i].SetActive(i == choosedCarIndex);

    }

    public void HandleBackButton()
    {
        MenuManager.SwitchToScene(MenuName.MainMenu);
    }

    private TopDownCarController GetCarInputHandler()
    {
        return _choosedCar.GetComponent<CarInputHandler>();
    }

    public void HandleSelectButton()
    {
        if(_choosedCar != null) MenuManager.SwitchToScene(GameMode.IsSinglePlayer ? MenuName.MapSelector : MenuName.Car2ChooseMenu);
    }
}
