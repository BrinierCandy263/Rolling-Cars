using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// NitroBar script // Shows how much nitro a player has
/// and which key activates it
/// </summary>
public sealed class NitroBar : MonoBehaviour
{
    [SerializeField] private string carTag;
    [SerializeField] private RectTransform fill;
    [SerializeField] private Image fillImage;
    [SerializeField] private Text label;
    [SerializeField] private Color readyColor;
    [SerializeField] private Color rechargingColor;

    private INitro _nitro;

    /// <summary>
    /// Shows the nitro of this car, instead of the one with the tag
    /// </summary>
    public void Follow(INitro nitro)
    {
        _nitro = nitro;
        gameObject.SetActive(true);
    }

    private void Start()
    {
        if (_nitro != null) return;

        GameObject car = GameObject.FindWithTag(carTag);
        if (car != null) _nitro = car.GetComponent<NitroSystemController>();
        if (_nitro == null) gameObject.SetActive(false);
    }

    private void Update()
    {
        if (_nitro == null) return;

        fill.anchorMax = new Vector2(_nitro.Charge, 1f);
        fillImage.color = _nitro.IsReady || _nitro.IsNitroActive ? readyColor : rechargingColor;
        label.text = _nitro.IsNitroActive ? "Boost!" : _nitro.IsReady ? $"Nitro - press {_nitro.ActivationButton}" : "Recharging";
    }
}
