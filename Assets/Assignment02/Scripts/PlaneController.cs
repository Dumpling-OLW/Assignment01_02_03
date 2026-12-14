using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlaneController : MonoBehaviour
{
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private Engine _engine;
    [SerializeField] private WingAerodynamics _leftWing;
    [SerializeField] private WingAerodynamics _rightWing;
    [SerializeField] private TailAerodynamics _horizontalTail;
    [SerializeField] private TailAerodynamics _verticalTail;
    [SerializeField] private Vector3 _centerOfMass = new Vector3(0, -0.15f, 0);
    [SerializeField] private Vector3 _wind;
    [SerializeField] private float _initialSpeed = 26f;
    [SerializeField, Range(0, 1)] private float _initialThrottle = 0.4f;
    [SerializeField] private float _throttleRate = 0.35f;
    private InputActionAsset _runtimeActions;
    private InputActionMap _map;
    private InputAction _pitch, _roll, _yaw, _throttle, _brake, _reset;
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private Rigidbody _body;

    public Rigidbody Body => _body;
    public Engine Motor => _engine;
    public InputActionMap ActionMap => _map;
    public float PitchInput { get; private set; }
    public float RollInput { get; private set; }
    public float YawInput { get; private set; }
    public bool Braking { get; private set; }
    public float AngleOfAttack => (_leftWing.AngleOfAttack + _rightWing.AngleOfAttack) * 0.5f;
    public bool IsStalled => _leftWing.IsStalled || _rightWing.IsStalled || AirSpeed < 12f;
    public float AirSpeed => (_body.linearVelocity - _wind).magnitude;
    public Vector2 WingLift => new Vector2(_leftWing.LiftForce.magnitude, _rightWing.LiftForce.magnitude);
    public float AerodynamicDrag => (_leftWing.DragForce + _rightWing.DragForce
        + _horizontalTail.DragForce + _verticalTail.DragForce).magnitude;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _body.centerOfMass = _centerOfMass;
        _body.maxAngularVelocity = 3f;
        _startPosition = transform.position;
        _startRotation = transform.rotation;
        _runtimeActions = Instantiate(_inputActions);
        _map = _runtimeActions.FindActionMap("Plane", true);
        _pitch = _map.FindAction("Pitch", true);
        _roll = _map.FindAction("Roll", true);
        _yaw = _map.FindAction("Yaw", true);
        _throttle = _map.FindAction("Throttle", true);
        _brake = _map.FindAction("Brake", true);
        _reset = _map.FindAction("Reset", true);
    }

    private void OnEnable() { _map?.Enable(); }
    private void OnDisable() { _map?.Disable(); }
    private void OnDestroy() { if (_runtimeActions != null) Destroy(_runtimeActions); }
    private void Start() { ResetFlight(); }

    private void Update()
    {
        if (_reset.WasPressedThisFrame()) ResetFlight();
        ApplyControls(_pitch.ReadValue<float>(), _roll.ReadValue<float>(), _yaw.ReadValue<float>(),
            _brake.IsPressed());
        _engine.SetThrottle(_engine.TargetThrottle + _throttle.ReadValue<float>() * _throttleRate * Time.deltaTime);
    }

    // «Кукурузник», п. 2 и 5.1: ввод в Update, Pitch/Roll/Yaw распределяются по модулям.
    // https://buildin.ai/share/f491bbb7-08d2-465b-a919-e91106b07cd6
    public void ApplyControls(float pitch, float roll, float yaw, bool brake)
    {
        PitchInput = Mathf.Clamp(pitch, -1, 1);
        RollInput = Mathf.Clamp(roll, -1, 1);
        YawInput = Mathf.Clamp(yaw, -1, 1);
        Braking = brake;
        _leftWing.SetControl(RollInput, brake, _wind);
        _rightWing.SetControl(RollInput, brake, _wind);
        _horizontalTail.SetControl(PitchInput, brake, _wind);
        _verticalTail.SetControl(YawInput, brake, _wind);
    }

    public void ResetFlight()
    {
        _body.position = _startPosition;
        _body.rotation = _startRotation;
        _body.linearVelocity = _startRotation * Vector3.forward * _initialSpeed;
        _body.angularVelocity = Vector3.zero;
        _engine.InitializeThrottle(_initialThrottle);
        ApplyControls(0, 0, 0, false);
        _body.WakeUp();
        GetComponentInChildren<PlaneHUD>()?.ResetTelemetry();
    }
}
