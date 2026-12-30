using UnityEngine;
using Mirror;

public sealed class WheelSmokeController_Multiplayer : NetworkBehaviour
{
    private const float RateStep = 10f; // other players get the smoke in steps, so it is sent only when it really changes

    [SyncVar(hook = nameof(OnSmokeStepChanged))]
    private byte _smokeStep;

    private byte _sentStep;
    private float _particleEmissionRate = 0f;
    private TopDownCarController_Multiplayer _topDownCarController;
    private ParticleSystem _particleSystem;
    private ParticleSystem.EmissionModule _particleSystemEmissionModule;

    void Awake()
    {
        _topDownCarController = GetComponentInParent<TopDownCarController_Multiplayer>();
        _particleSystem = GetComponent<ParticleSystem>();
        _particleSystemEmissionModule = _particleSystem.emission;
        _particleSystemEmissionModule.rateOverTime = 0;
    }

    void Update()
    {
        if (!isLocalPlayer) return;

        _particleEmissionRate = Mathf.Lerp(_particleEmissionRate, 0, Time.deltaTime * 5);
        
        if (_topDownCarController.IsTireScreeching(out float lateralVelocity, out bool isBraking))
        {
            _particleEmissionRate = isBraking ? 30 : Mathf.Abs(lateralVelocity) * 2;
        }

        _particleSystemEmissionModule.rateOverTime = _particleEmissionRate;

        byte step = (byte)Mathf.Min(Mathf.RoundToInt(_particleEmissionRate / RateStep), byte.MaxValue);
        if (step == _sentStep) return;
        _sentStep = step;
        CmdSetSmoke(step);
    }

    [Command]
    private void CmdSetSmoke(byte step) => _smokeStep = step;

    private void OnSmokeStepChanged(byte oldStep, byte newStep)
    {
        if (!isLocalPlayer) _particleSystemEmissionModule.rateOverTime = newStep * RateStep;
    }
}
