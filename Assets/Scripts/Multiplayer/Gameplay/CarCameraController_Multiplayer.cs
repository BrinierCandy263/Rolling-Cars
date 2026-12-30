using UnityEngine;

using Mirror;

public class CarCameraController_Multiplayer : NetworkBehaviour
{
    private Unity.Cinemachine.CinemachineVirtualCamera _camera;
    private Rigidbody2D _rb;
    private TopDownCarController_Multiplayer _topDownCarController;

    [SerializeField] private float minFOV;
    [SerializeField] private float maxFOV;

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        _camera = FindAnyObjectByType<Unity.Cinemachine.CinemachineVirtualCamera>();
        _rb = GetComponent<Rigidbody2D>();
        _topDownCarController = GetComponent<TopDownCarController_Multiplayer>();
        
        if(_camera != null) _camera.Follow = transform;
    }

    void Update()
    {
        //Only the own car has a camera
        if (!isLocalPlayer || _camera == null) return;

        float speedNormalized = Mathf.Clamp01(_rb.linearVelocity.magnitude / _topDownCarController.MaxSpeed);
        float targetFOV = Mathf.Lerp(minFOV, maxFOV, speedNormalized);

        // Smoothly adjust the camera's FOV
        _camera.m_Lens.OrthographicSize = Mathf.Lerp(_camera.m_Lens.OrthographicSize, targetFOV, Time.deltaTime * 3f);
    }
}
