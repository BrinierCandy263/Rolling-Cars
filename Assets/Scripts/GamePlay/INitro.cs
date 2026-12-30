using UnityEngine;

/// <summary>
/// INitro // What the nitro bar needs to know, the same for offline and online cars
/// </summary>
public interface INitro
{
    float Charge { get; }
    bool IsReady { get; }
    bool IsNitroActive { get; }
    KeyCode ActivationButton { get; }
}
