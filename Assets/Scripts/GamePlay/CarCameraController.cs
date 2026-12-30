using UnityEngine;


public class CarCameraController : MonoBehaviour
{
    protected Unity.Cinemachine.CinemachineVirtualCamera _camera;
    protected Rigidbody2D _rb;
    protected TopDownCarController _topDownCarController;

    [SerializeField] private float minFOV;
    [SerializeField] private float maxFOV;

    void Awake()
    {
        _camera = GetComponent<Unity.Cinemachine.CinemachineVirtualCamera>();
        AssignOutputChannel();
    }

    /// <summary>
    /// Cinemachine 3+ pairs cameras by output channel and ignores layers.
    /// Gives this virtual camera its own channel, shared only with the split-screen
    /// camera whose culling mask includes this object's layer.
    /// </summary>
    private void AssignOutputChannel()
    {
        int layerMask = 1 << gameObject.layer;
        var channel = gameObject.layer == LayerMask.NameToLayer("Car2 Camera")
            ? Unity.Cinemachine.OutputChannels.Channel02
            : Unity.Cinemachine.OutputChannels.Channel01;

        _camera.OutputChannel = channel;

        foreach (Camera cam in Camera.allCameras)
        {
            if ((cam.cullingMask & layerMask) != 0 && cam.TryGetComponent(out Unity.Cinemachine.CinemachineBrain brain))
                brain.ChannelMask = channel;
        }
    }

    void Update()
    {
        float speedNormalized = Mathf.Clamp01(_rb.linearVelocity.magnitude / _topDownCarController.MaxSpeed);
        float targetFOV = Mathf.Lerp(minFOV, maxFOV, speedNormalized);

        // Smoothly adjust the camera's FOV
        _camera.m_Lens.OrthographicSize = Mathf.Lerp(_camera.m_Lens.OrthographicSize, targetFOV, Time.deltaTime * 3f);
    }
}
