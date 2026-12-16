using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>Состояние шины за последний физический шаг (для телеметрии).</summary>
    public struct WheelState
    {
        public float VLong;
        public float VLat;
        public float Fx;
        public float Fy;
    }

    /// <summary>
    /// Шасси картинга: вес по осям, руль, силы шин с фрикционным кругом, ручник.
    /// Колёса — четыре точки; опорную реакцию держит коллайдер корпуса без трения.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartController : MonoBehaviour
    {
        public const int FrontLeft = 0;
        public const int FrontRight = 1;
        public const int RearLeft = 2;
        public const int RearRight = 3;

        [Header("Physics")]
        [SerializeField] private float _gravity = 9.81f;

        [Header("Wheel attachment points")]
        [SerializeField] private Transform _frontLeftWheel;
        [SerializeField] private Transform _frontRightWheel;
        [SerializeField] private Transform _rearLeftWheel;
        [SerializeField] private Transform _rearRightWheel;

        [Tooltip("Низкий центр масс не даёт картингу переворачиваться в поворотах.")]
        [SerializeField] private Vector3 _centerOfMass = new Vector3(0f, 0.15f, 0f);

        [Header("Weight distribution")]
        [Range(0f, 1f)]
        [SerializeField] private float _frontAxleShare = 0.45f;

        [Header("Steering")]
        [SerializeField] private float _maxSteerAngle = 30f;

        [Header("Input (New Input System)")]
        [SerializeField] private InputActionReference _moveActionRef;
        [SerializeField] private InputActionReference _handbrakeActionRef;

        [Header("Engine & drivetrain")]
        [SerializeField] private KartEngine _engine;
        [SerializeField] private float _gearRatio = 12f;
        [SerializeField] private float _drivetrainEfficiency = 0.9f;
        [SerializeField] private float _wheelRadius = 0.3f;

        [Header("Tyres")]
        [SerializeField] private float _frictionCoefficient = 1.0f;     // μ
        [SerializeField] private float _frontLateralStiffness = 400f;   // Cα, Н·с/м
        [SerializeField] private float _rearLateralStiffness = 500f;
        [SerializeField] private float _rollingResistance = 2f;          // Н·с/м на колесо
        [SerializeField] private float _brakeForce = 500f;               // Н на колесо

        [Header("Handbrake")]
        [SerializeField] private float _handbrakeRollingResistance = 40f;

        private Rigidbody _rb;
        private Quaternion _frontLeftInitialLocalRot;
        private Quaternion _frontRightInitialLocalRot;
        private readonly float[] _normalForce = new float[4];
        private readonly WheelState[] _wheels = new WheelState[4];

        private float _throttleInput;   // -1..1
        private float _steerInput;      // -1..1
        private bool _handbrake;

        public WheelState[] Wheels => _wheels;
        public float ForwardSpeed { get; private set; }
        public float EngineTorque { get; private set; }
        public bool HandbrakeActive => _handbrake;
        public KartEngine Engine => _engine;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.centerOfMass = _centerOfMass;
            _frontLeftInitialLocalRot = _frontLeftWheel.localRotation;
            _frontRightInitialLocalRot = _frontRightWheel.localRotation;
            ComputeStaticWheelLoads();
        }

        private void OnEnable()
        {
            _moveActionRef.action.Enable();
            _handbrakeActionRef.action.Enable();
        }

        private void OnDisable()
        {
            _moveActionRef.action.Disable();
            _handbrakeActionRef.action.Disable();
        }

        private void Update()
        {
            ReadInput();
            RotateFrontWheels();
        }

        private void FixedUpdate()
        {
            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            EngineTorque = _engine.Simulate(Mathf.Max(0f, _throttleInput), ForwardSpeed, _gearRatio, _wheelRadius, Time.fixedDeltaTime);

            // Момент на одно ведущее колесо (два задних).
            float wheelTorque = EngineTorque * _gearRatio * _drivetrainEfficiency * 0.5f;
            float brake = Mathf.Max(0f, -_throttleInput);

            ApplyWheelForces(FrontLeft, _frontLeftWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);
            ApplyWheelForces(FrontRight, _frontRightWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);

            float rearStiffness = _handbrake ? 0f : _rearLateralStiffness;
            float rearRolling = _handbrake ? _handbrakeRollingResistance : _rollingResistance;
            ApplyWheelForces(RearLeft, _rearLeftWheel, wheelTorque, brake, rearStiffness, rearRolling);
            ApplyWheelForces(RearRight, _rearRightWheel, wheelTorque, brake, rearStiffness, rearRolling);
        }

        private void ComputeStaticWheelLoads()
        {
            float totalWeight = _rb.mass * _gravity;
            float frontWeight = totalWeight * _frontAxleShare;
            float rearWeight = totalWeight * (1f - _frontAxleShare);

            _normalForce[FrontLeft] = frontWeight * 0.5f;
            _normalForce[FrontRight] = frontWeight * 0.5f;
            _normalForce[RearLeft] = rearWeight * 0.5f;
            _normalForce[RearRight] = rearWeight * 0.5f;
        }

        private void ReadInput()
        {
            Vector2 move = _moveActionRef.action.ReadValue<Vector2>();
            _steerInput = Mathf.Clamp(move.x, -1f, 1f);
            _throttleInput = Mathf.Clamp(move.y, -1f, 1f);
            _handbrake = _handbrakeActionRef.action.IsPressed();
        }

        private void RotateFrontWheels()
        {
            Quaternion steer = Quaternion.Euler(0f, _maxSteerAngle * _steerInput, 0f);
            _frontLeftWheel.localRotation = _frontLeftInitialLocalRot * steer;
            _frontRightWheel.localRotation = _frontRightInitialLocalRot * steer;
        }

        private void ApplyWheelForces(int index, Transform wheel, float driveTorque, float brake,
            float lateralStiffness, float rollingResistance)
        {
            Vector3 position = wheel.position;
            Vector3 velocity = _rb.GetPointVelocity(position);

            float vLong = Vector3.Dot(velocity, wheel.forward);
            float vLat = Vector3.Dot(velocity, wheel.right);

            float fx = driveTorque / _wheelRadius;                       // тяга двигателя
            fx += -rollingResistance * vLong;                            // сопротивление качению
            fx += -Mathf.Clamp(vLong, -1f, 1f) * _brakeForce * brake;    // тормоз
            float fy = -lateralStiffness * vLat;                         // боковая сила шины

            // Фрикционный круг: √(Fx² + Fy²) ≤ μ·N
            Vector2 force = Vector2.ClampMagnitude(new Vector2(fx, fy), _frictionCoefficient * _normalForce[index]);

            _rb.AddForceAtPosition(wheel.forward * force.x + wheel.right * force.y, position, ForceMode.Force);
            _wheels[index] = new WheelState { VLong = vLong, VLat = vLat, Fx = force.x, Fy = force.y };
        }
    }
}
