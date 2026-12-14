using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TrajectoryRenderer : MonoBehaviour
{
    [Header("Отрисовка")]
    [SerializeField, Min(2)] private int _pointsCount = 501;
    [SerializeField, Min(0.001f)] private float _timeStep = 0.02f;
    [SerializeField, Min(0.001f)] private float _widthLine = 0.02f;
    [SerializeField] private LayerMask _collisionMask = ~0;

    [Header("Физика воздуха")]
    [SerializeField] private float _mass = 1f;
    [SerializeField] private float _radius = 0.1f;
    [SerializeField] private float _dragCoefficient = 0.47f;
    [SerializeField] private float _airDensity = 1.225f;
    [SerializeField] private Vector3 _wind = Vector3.zero;

    private LineRenderer _line;
    private float _area;
    private Material _ownedMaterial;

    public float Mass => _mass;
    public float Radius => _radius;
    public float TimeStep => _timeStep;

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _line.useWorldSpace = true;
        _line.startWidth = _widthLine;
        _line.endWidth = _widthLine;
        if (_line.sharedMaterial == null)
        {
            _ownedMaterial = new Material(Shader.Find("Sprites/Default"));
            _line.sharedMaterial = _ownedMaterial;
        }
        _area = Mathf.PI * _radius * _radius;
    }

    public void SetPhysicalParams(float m, float r, float Cd, float rho, Vector3 w)
    {
        _mass = Mathf.Max(0.001f, m);
        _radius = Mathf.Max(0.001f, r);
        _dragCoefficient = Mathf.Max(0f, Cd);
        _airDensity = Mathf.Max(0f, rho);
        _wind = w;
        _area = Mathf.PI * _radius * _radius;
    }

    // Аналитическая формула из первого этапа справки.
    public void DrawVacuum(Vector3 startPosition, Vector3 startVelocity)
    {
        _line.positionCount = Mathf.Max(2, _pointsCount);
        for (int i = 0; i < _line.positionCount; i++)
        {
            float t = i * _timeStep;
            _line.SetPosition(i, startPosition + startVelocity * t + 0.5f * Physics.gravity * (t * t));
        }
    }

    // Полунеявный шаг Эйлера из справки: сначала скорость, затем положение.
    public Vector3 StepWithAir(ref Vector3 velocity, Vector3 position, float dt)
    {
        Vector3 vRel = velocity - _wind;
        float speed = vRel.magnitude;
        Vector3 drag = speed > 1e-6f
            ? (-0.5f * _airDensity * _dragCoefficient * _area * speed) * vRel
            : Vector3.zero;
        Vector3 acceleration = Physics.gravity + drag / _mass;
        velocity += acceleration * dt;
        return position + velocity * dt;
    }

    public void DrawWithAirEuler(Vector3 startPosition, Vector3 startVelocity)
    {
        Vector3 p = startPosition;
        Vector3 v = startVelocity;
        _line.positionCount = Mathf.Max(2, _pointsCount);
        _line.SetPosition(0, p);

        for (int i = 1; i < _line.positionCount; i++)
        {
            Vector3 next = StepWithAir(ref v, p, _timeStep);
            Vector3 segment = next - p;
            float distance = segment.magnitude;
            if (distance > 1e-6f && Physics.SphereCast(p, _radius, segment / distance,
                    out RaycastHit hit, distance, _collisionMask, QueryTriggerInteraction.Ignore))
            {
                // Линия показывает центр сферы в момент контакта, а не точку на поверхности.
                _line.SetPosition(i, p + segment / distance * hit.distance);
                _line.positionCount = i + 1;
                return;
            }
            _line.SetPosition(i, next);
            p = next;
        }
    }

    private void OnDestroy()
    {
        if (_ownedMaterial == null) return;
        if (Application.isPlaying) Destroy(_ownedMaterial);
        else DestroyImmediate(_ownedMaterial);
    }
}
