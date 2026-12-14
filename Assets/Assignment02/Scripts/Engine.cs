using UnityEngine;

public class Engine : MonoBehaviour
{
    // «Кукурузник», п. 3: Tmax = 2–5 кН, F = Tmax*throttle и плавный Lerp.
    // https://buildin.ai/share/f491bbb7-08d2-465b-a919-e91106b07cd6
    [SerializeField] private float _maximumThrust = 3500f;
    [SerializeField] private float _response = 2.5f;
    [SerializeField] private Transform _propeller = null;
    private Rigidbody _body;
    private float _targetThrottle = 0.4f;
    private float _throttle = 0.4f;

    public float MaximumThrust => _maximumThrust;
    public float Throttle => _throttle;
    public float TargetThrottle => _targetThrottle;
    public float Thrust => _maximumThrust * _throttle;

    private void Awake() { _body = GetComponentInParent<Rigidbody>(); }
    private void FixedUpdate() { ApplyThrust(Time.fixedDeltaTime); }
    private void Update()
    {
        if (_propeller != null)
            _propeller.Rotate(Vector3.forward, (250f + 1600f * _throttle) * 6f * Time.deltaTime, Space.Self);
    }

    public void SetThrottle(float value) { _targetThrottle = Mathf.Clamp01(value); }
    public void InitializeThrottle(float value) { _throttle = _targetThrottle = Mathf.Clamp01(value); }

    public void ApplyThrust(float dt)
    {
        if (_body == null) _body = GetComponentInParent<Rigidbody>();
        _throttle = Mathf.Lerp(_throttle, _targetThrottle, 1f - Mathf.Exp(-_response * dt));
        _body.AddForceAtPosition(transform.forward * Thrust, transform.position, ForceMode.Force);
    }
}
