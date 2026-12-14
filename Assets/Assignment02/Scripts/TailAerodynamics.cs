using UnityEngine;

public class TailAerodynamics : MonoBehaviour
{
    [SerializeField] private bool _vertical;
    [SerializeField, Min(0.01f)] private float _area = 2.4f;
    [SerializeField] private float _airDensity = 1.225f;
    [SerializeField] private float _liftSlope = 0.06f;
    [SerializeField] private float _controlAngle = 8f;
    private Rigidbody _body;
    private float _control;
    private bool _brake;
    private Vector3 _wind;

    public bool IsVertical => _vertical;
    public float Area => _area;
    public float AngleOfAttack { get; private set; }
    public Vector3 LiftForce { get; private set; }
    public Vector3 DragForce { get; private set; }

    private void Awake() { _body = GetComponentInParent<Rigidbody>(); }
    private void FixedUpdate() { ApplyAerodynamics(); }

    public void SetControl(float value, bool brake, Vector3 wind)
    {
        _control = Mathf.Clamp(value, -1f, 1f);
        _brake = brake;
        _wind = wind;
    }

    public void ApplyAerodynamics()
    {
        if (_body == null) _body = GetComponentInParent<Rigidbody>();
        Vector3 direction = _vertical ? transform.right : transform.up;
        Vector3 relative = _body.GetPointVelocity(transform.position) - _wind;
        float forward = Vector3.Dot(relative, transform.forward);
        float side = Vector3.Dot(relative, direction);
        float projectedSpeedSquared = forward * forward + side * side;
        AngleOfAttack = projectedSpeedSquared > 0.01f ? Aerodynamics.AngleOfAttack(side, forward) : 0f;
        float coefficient = Aerodynamics.LiftCoefficient(AngleOfAttack - _control * _controlAngle, 0, _liftSlope);
        float dragCoefficient = Aerodynamics.DragCoefficient(AngleOfAttack, coefficient, 0.02f, _brake);
        // П. 1.3 задания использует ту же формулу L = 0.5*rho*V²*S*CL.
        // https://buildin.ai/share/f491bbb7-08d2-465b-a919-e91106b07cd6
        float pressureArea = 0.5f * _airDensity * relative.sqrMagnitude * _area;
        LiftForce = direction * (pressureArea * coefficient);
        DragForce = relative.sqrMagnitude > 1e-6f ? -relative.normalized * (pressureArea * dragCoefficient) : Vector3.zero;
        _body.AddForceAtPosition(LiftForce, transform.position, ForceMode.Force);
        _body.AddForceAtPosition(DragForce, transform.position, ForceMode.Force);
    }
}
