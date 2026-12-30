using System.Collections;
using UnityEngine;

public sealed class NitroSystemController : MonoBehaviour, INitro
{
    private bool _isNitroActive = false;
    private bool _canNitroBeUsed = true;

    public bool IsNitroActive {get => _isNitroActive; }

    /// <summary>
    /// How full the nitro is, from 0 to 1. Drains while active, refills during cooldown
    /// </summary>
    public float Charge { get; private set; } = 1f;
    public bool IsReady {get => _canNitroBeUsed; }
    public KeyCode ActivationButton {get => nitroActivationButton; }

    public bool IsDrivenByAi { get; set; } = false;

    [SerializeField] private KeyCode nitroActivationButton;
    [SerializeField] private float nitroDuration;
    [SerializeField] private float nitroCoolDownTime;
 
    [SerializeField] private ParticleSystem nitroParticleSystem;

    // Update is called once per frame
    void Update()
    {
         if (!IsDrivenByAi && Input.GetKeyDown(nitroActivationButton)) Activate();

        if (_isNitroActive) Charge = Mathf.MoveTowards(Charge, 0f, Time.deltaTime / nitroDuration);
        else if (!_canNitroBeUsed) Charge = Mathf.MoveTowards(Charge, 1f, Time.deltaTime / nitroCoolDownTime);
        else Charge = 1f;
    }

    public void Activate()
    {
        if (_canNitroBeUsed) StartCoroutine(ActivateNitro());
    }

    private IEnumerator ActivateNitro()
    {
        _isNitroActive = true;
        _canNitroBeUsed = false;

        nitroParticleSystem.Play();

        yield return new WaitForSeconds(nitroDuration);

        // Revert to original speed
        _isNitroActive = false;
        nitroParticleSystem.Stop();

        // Start cooldown timer
        yield return new WaitForSeconds(nitroCoolDownTime);

        _canNitroBeUsed = true;
    }
}
