using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class QuadraticDrag : MonoBehaviour
{
    private float _mass = 1f;
    private float _radius = 0.1f;
    private float _dragCoefficient = 0.47f;
    private float _airDensity = 1.225f;
    private Vector3 _wind = Vector3.zero;
    private Rigidbody _rb;
    private float _area;

    public float Mass => _mass;
    public float Radius => _radius;

    private void Awake() { _rb = GetComponent<Rigidbody>(); }

    public void SetPhysicalParams(float m, float r, float Cd, float rho, Vector3 w, Vector3 initialVelocity)
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        _mass = Mathf.Max(0.001f, m);
        _radius = Mathf.Max(0.001f, r);
        _dragCoefficient = Mathf.Max(0f, Cd);
        _airDensity = Mathf.Max(0f, rho);
        _wind = w;
        _rb.mass = _mass;
        _rb.linearDamping = 0f;
        _rb.angularDamping = 0f;
        _rb.useGravity = true;
        _rb.linearVelocity = initialVelocity;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _area = Mathf.PI * _radius * _radius;

        // У встроенной Sphere радиус меша 0.5: диаметр масштаба равен 2r.
        transform.localScale = Vector3.one * (2f * _radius);
        GetComponent<SphereCollider>().radius = 0.5f;
    }

    private void FixedUpdate()
    {
        Vector3 vRel = _rb.linearVelocity - _wind;
        float speed = vRel.magnitude;
        if (speed < 1e-6f) return;
        Vector3 drag = -0.5f * _airDensity * _dragCoefficient * _area * speed * vRel;
        _rb.AddForce(drag, ForceMode.Force);
    }
}
