using UnityEngine;

public class WingAerodynamics : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float _area = 8f;
    [SerializeField] private float _airDensity = 1.225f;
    [SerializeField] private float _zeroLift = 0.2f;
    [SerializeField] private float _liftSlope = 0.08f;
    [SerializeField] private float _baseDrag = 0.025f;
    [SerializeField] private float _rollSign = 1f;
    [SerializeField] private float _aileronAngle = 4f;
    private Rigidbody _body;
    private float _control;
    private bool _brake;
    private Vector3 _wind;

    public float Area => _area;
    public float AngleOfAttack { get; private set; }
    public float EffectiveAngle { get; private set; }
    public float LiftCoefficient { get; private set; }
    public float DragCoefficient { get; private set; }
    public Vector3 LiftForce { get; private set; }
    public Vector3 DragForce { get; private set; }
    public bool IsStalled => Mathf.Abs(EffectiveAngle) > 16f;

    private void Awake() { _body = GetComponentInParent<Rigidbody>(); }
    private void FixedUpdate() { ApplyAerodynamics(); }

    public void SetControl(float roll, bool brake, Vector3 wind)
    {
        _control = Mathf.Clamp(roll, -1f, 1f);
        _brake = brake;
        _wind = wind;
    }

    public void ApplyAerodynamics()
    {
        if (_body == null) _body = GetComponentInParent<Rigidbody>();
        Vector3 relative = _body.GetPointVelocity(transform.position) - _wind;
        // «Кукурузник», п. 1.2: V — модуль скорости относительно воздуха.
        // https://buildin.ai/share/f491bbb7-08d2-465b-a919-e91106b07cd6
        float forward = Vector3.Dot(relative, transform.forward);
        float vertical = Vector3.Dot(relative, transform.up);
        float projectedSpeedSquared = forward * forward + vertical * vertical;
        AngleOfAttack = projectedSpeedSquared > 0.01f ? Aerodynamics.AngleOfAttack(vertical, forward) : 0f;
        EffectiveAngle = AngleOfAttack + _rollSign * _control * _aileronAngle;
        LiftCoefficient = Aerodynamics.LiftCoefficient(EffectiveAngle, _zeroLift, _liftSlope);
        DragCoefficient = Aerodynamics.DragCoefficient(AngleOfAttack, LiftCoefficient, _baseDrag, _brake);
        float pressureArea = 0.5f * _airDensity * relative.sqrMagnitude * _area;
        LiftForce = transform.up * (pressureArea * LiftCoefficient);
        DragForce = relative.sqrMagnitude > 1e-6f ? -relative.normalized * (pressureArea * DragCoefficient) : Vector3.zero;
        _body.AddForceAtPosition(LiftForce, transform.position, ForceMode.Force);
        _body.AddForceAtPosition(DragForce, transform.position, ForceMode.Force);
    }
}
