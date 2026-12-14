using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(TrajectoryRenderer))]
public class CannonController : MonoBehaviour
{
    [Header("Пушка")]
    [SerializeField] private Transform _muzzle = null;
    [SerializeField] private Transform _barrelPivot = null;
    [SerializeField] private float _barrelLength = 1.8f;
    [SerializeField] private GameObject _projectilePrefab = null;
    [SerializeField] private ShootingStats _statistics = null;
    [SerializeField] private float _turnSpeed = 60f;
    [SerializeField] private float _elevationSpeed = 30f;
    [SerializeField] private float _powerChangeSpeed = 8f;
    [SerializeField] private float _launchSpeed = 20f;
    [SerializeField, Range(1f, 89f)] private float _angleDeg = 30f;
    [SerializeField] private Vector2 _speedLimits = new Vector2(5f, 35f);
    [SerializeField] private Vector2 _angleLimits = new Vector2(5f, 80f);

    [Header("Случайные параметры каждого выстрела")]
    [SerializeField] private Vector2 _massRange = new Vector2(0.5f, 3f);
    [SerializeField] private Vector2 _radiusRange = new Vector2(0.08f, 0.22f);
    [SerializeField] private float _dragCoefficient = 0.47f;
    [SerializeField] private float _airDensity = 1.225f;
    [SerializeField] private Vector3 _wind = Vector3.zero;

    private TrajectoryRenderer _trajectory;
    private float _mass;
    private float _radius;

    public float CurrentMass => _mass;
    public float CurrentRadius => _radius;
    public Transform Muzzle => _muzzle;
    public Transform BarrelPivot => _barrelPivot;
    public float LaunchSpeed => _launchSpeed;
    public float Elevation => _angleDeg;
    public Vector2 SpeedLimits => _speedLimits;
    public Vector2 AngleLimits => _angleLimits;
    public Vector3 InitialVelocity
    {
        get
        {
            float angle = _angleDeg * Mathf.Deg2Rad;
            return (_muzzle.forward * Mathf.Cos(angle) + _muzzle.up * Mathf.Sin(angle)) * _launchSpeed;
        }
    }

    private void Awake()
    {
        _trajectory = GetComponent<TrajectoryRenderer>();
        UpdateBarrelPose();
        PrepareNextShot();
    }

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            float yaw = ((keys.dKey.isPressed || keys.eKey.isPressed) ? 1 : 0)
                - ((keys.aKey.isPressed || keys.qKey.isPressed) ? 1 : 0);
            float elevation = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
            float power = (keys.upArrowKey.isPressed ? 1 : 0) - (keys.downArrowKey.isPressed ? 1 : 0);
            Aim(yaw, elevation, power, Time.deltaTime);
            if (keys.spaceKey.wasPressedThisFrame) Fire();
        }
        RefreshPreview();
    }

    public void Aim(float turn, float elevation, float power, float deltaTime)
    {
        if (turn == 0 && elevation == 0 && power == 0) return;
        transform.Rotate(Vector3.up, turn * _turnSpeed * deltaTime, Space.World);
        SetAim(_launchSpeed + power * _powerChangeSpeed * deltaTime,
            _angleDeg + elevation * _elevationSpeed * deltaTime);
    }

    // В справке сила выстрела задаётся начальной скоростью v0.
    public void SetAim(float launchSpeed, float elevation)
    {
        _launchSpeed = Mathf.Clamp(launchSpeed, _speedLimits.x, _speedLimits.y);
        _angleDeg = Mathf.Clamp(elevation, _angleLimits.x, _angleLimits.y);
        UpdateBarrelPose();
        RefreshPreview();
    }

    private void UpdateBarrelPose()
    {
        if (_barrelPivot == null || _muzzle == null) return;
        _barrelPivot.localRotation = Quaternion.Euler(-_angleDeg, 0, 0);
        _muzzle.position = _barrelPivot.TransformPoint(Vector3.forward * _barrelLength);
        // Forward LaunchPoint остаётся горизонтальным: угол вводится в формуле v0.
        _muzzle.rotation = transform.rotation;
    }

    private void RefreshPreview()
    {
        if (_muzzle != null && _trajectory != null)
            _trajectory.DrawWithAirEuler(_muzzle.position, InitialVelocity);
    }

    public void PrepareNextShot()
    {
        _mass = Random.Range(_massRange.x, _massRange.y);
        _radius = Random.Range(_radiusRange.x, _radiusRange.y);
        if (_trajectory == null) _trajectory = GetComponent<TrajectoryRenderer>();
        _trajectory.SetPhysicalParams(_mass, _radius, _dragCoefficient, _airDensity, _wind);
    }

    public GameObject Fire()
    {
        if (_projectilePrefab == null || _muzzle == null) return null;
        GameObject core = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
        core.GetComponent<QuadraticDrag>().SetPhysicalParams(
            _mass, _radius, _dragCoefficient, _airDensity, _wind, InitialVelocity);
        core.GetComponent<Projectile>().Initialize(_statistics);
        if (_statistics != null) _statistics.RegisterShot();
        // Сначала выпускается ядро с параметрами показанного превью; затем выбирается следующий выстрел.
        PrepareNextShot();
        RefreshPreview();
        return core;
    }

    private void OnValidate()
    {
        _massRange.x = Mathf.Max(0.001f, _massRange.x);
        _massRange.y = Mathf.Max(_massRange.x, _massRange.y);
        _radiusRange.x = Mathf.Max(0.001f, _radiusRange.x);
        _radiusRange.y = Mathf.Max(_radiusRange.x, _radiusRange.y);
        _speedLimits.x = Mathf.Max(0.1f, _speedLimits.x);
        _speedLimits.y = Mathf.Max(_speedLimits.x, _speedLimits.y);
        _angleLimits.x = Mathf.Clamp(_angleLimits.x, 1f, 89f);
        _angleLimits.y = Mathf.Clamp(_angleLimits.y, _angleLimits.x, 89f);
        _launchSpeed = Mathf.Clamp(_launchSpeed, _speedLimits.x, _speedLimits.y);
        _angleDeg = Mathf.Clamp(_angleDeg, _angleLimits.x, _angleLimits.y);
        _barrelLength = Mathf.Max(0.1f, _barrelLength);
        UpdateBarrelPose();
    }
}
