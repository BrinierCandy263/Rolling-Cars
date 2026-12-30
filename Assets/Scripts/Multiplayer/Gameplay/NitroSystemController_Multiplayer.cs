using System.Collections;
using UnityEngine;
using Mirror;

/// <summary>
/// NitroSystemController_Multiplayer script // The player's own computer runs the nitro,
/// so it reacts at once. Everybody else only sees the flames
/// </summary>
public sealed class NitroSystemController_Multiplayer : NetworkBehaviour, INitro
{
    [SyncVar(hook = nameof(OnFlamesChanged))]
    private bool _hasFlames = false;

    private bool _isNitroActive = false;
    private bool _canNitroBeUsed = true;
    private TopDownCarController_Multiplayer _car;

    public bool IsNitroActive => _isNitroActive;
    public bool IsReady => _canNitroBeUsed;
    public KeyCode ActivationButton => nitroActivationButton;

    /// <summary>
    /// How full the nitro is, from 0 to 1. Drains while active, refills during cooldown
    /// </summary>
    public float Charge { get; private set; } = 1f;

    [SerializeField] private KeyCode nitroActivationButton;
    [SerializeField] private float nitroDuration;
    [SerializeField] private float nitroCoolDownTime;

    [SerializeField] private ParticleSystem nitroParticleSystem;

    private void Awake()
    {
        _car = GetComponent<TopDownCarController_Multiplayer>();
    }

    void Update()
    {
        if (!isLocalPlayer) return; // Ensure only local player triggers nitro

        if (Input.GetKeyDown(nitroActivationButton)) Activate();

        if (_isNitroActive) Charge = Mathf.MoveTowards(Charge, 0f, Time.deltaTime / nitroDuration);
        else if (!_canNitroBeUsed) Charge = Mathf.MoveTowards(Charge, 1f, Time.deltaTime / nitroCoolDownTime);
        else Charge = 1f;
    }

    public void Activate()
    {
        if (_canNitroBeUsed && _car.HasControl) StartCoroutine(NitroCoroutine());
    }

    private IEnumerator NitroCoroutine()
    {
        _isNitroActive = true;
        _canNitroBeUsed = false;
        ShowFlames(true);
        CmdSetFlames(true);

        yield return new WaitForSeconds(nitroDuration);

        _isNitroActive = false;
        ShowFlames(false);
        CmdSetFlames(false);

        yield return new WaitForSeconds(nitroCoolDownTime);
        _canNitroBeUsed = true;
    }

    [Command]
    private void CmdSetFlames(bool hasFlames) => _hasFlames = hasFlames;

    private void OnFlamesChanged(bool oldValue, bool newValue)
    {
        if (!isLocalPlayer) ShowFlames(newValue);
    }

    private void ShowFlames(bool isActive)
    {
        if (isActive) nitroParticleSystem.Play();
        else nitroParticleSystem.Stop();
    }
}
