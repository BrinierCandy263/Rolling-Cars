using UnityEngine;

/// <summary>
/// TrafficLightTextMenu script // Shows before game and give to players time
/// to get ready before race
/// </summary>
public class TrafficLightTextMenu : MenuManager
{
    [SerializeField] private GameObject HUD;
    private TopDownCarController[] _cars;

    Timer trafficLightTimer;

    /// <summary>
    /// Disabling cars and HUD and setting Timer
    /// </summary>
    void Start()
    {
        _cars = FindObjectsByType<TopDownCarController>(FindObjectsInactive.Exclude);

        //Disabling HUD and cars
        HUD.SetActive(false);
        _initializedTrafficLightTextMenu = true;

        foreach (TopDownCarController car in _cars) car.enabled = false;

        //Setting Start timer
        trafficLightTimer = gameObject.AddComponent<Timer>();
        trafficLightTimer.Duration = 3f;

        trafficLightTimer.OnTimerFinished += EnableHUDAndCars;
        trafficLightTimer.Run();
    }

        /// <summary>
    /// Method called when the timer finishes.
    /// </summary>
    private void EnableHUDAndCars()
    {
        HUD.SetActive(true);
        _initializedTrafficLightTextMenu = false;

        foreach (TopDownCarController car in _cars) car.enabled = true;
        
        Destroy(trafficLightTimer);
    }
}
