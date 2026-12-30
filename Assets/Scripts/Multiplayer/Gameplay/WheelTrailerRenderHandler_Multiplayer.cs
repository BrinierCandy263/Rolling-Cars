using UnityEngine;
using Mirror;

public sealed class WheelTrailerRenderHandler_Multiplayer : NetworkBehaviour
{
    private const float MaxStep = 15f; // a car that moves further in one frame was put back on the road

    [SyncVar(hook = nameof(OnSkidmarksChanged))]
    private bool _hasSkidmarks = false;

    private TrailRenderer _trailRenderer;
    private TopDownCarController_Multiplayer _topDownController;
    private bool _isEmitting = false;
    private Vector3 _lastPosition;

    private void Awake()
    {
        _topDownController = GetComponentInParent<TopDownCarController_Multiplayer>();
        _trailRenderer = GetComponentInChildren<TrailRenderer>();
        _trailRenderer.emitting = false;
        _lastPosition = transform.position;
    }

    private void Update()
    {
        if (!isLocalPlayer) return; // Only local player checks for skidding

        bool shouldEmit = _topDownController.IsTireScreeching(out float lateralVelocity, out bool isBraking);
        
        if (shouldEmit != _isEmitting) // Only update if there's a change
        {
            _isEmitting = shouldEmit;
            _trailRenderer.emitting = shouldEmit;
            CmdSetSkidmarks(shouldEmit);
        }
    }

    private void LateUpdate()
    {
        // Otherwise a skid mark would be drawn from the old place to the new one
        if ((transform.position - _lastPosition).sqrMagnitude > MaxStep * MaxStep) _trailRenderer.Clear();
        _lastPosition = transform.position;
    }

    [Command]
    private void CmdSetSkidmarks(bool hasSkidmarks) => _hasSkidmarks = hasSkidmarks;

    private void OnSkidmarksChanged(bool oldValue, bool newValue)
    {
        if (!isLocalPlayer) _trailRenderer.emitting = newValue;
    }
}
