using UnityEngine;

[RequireComponent(typeof(QuadraticDrag))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float _lifetime = 12f;
    private ShootingStats _statistics;
    private bool _resolved;

    public void Initialize(ShootingStats statistics)
    {
        _statistics = statistics;
        if (Application.isPlaying) Destroy(gameObject, _lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        Target target = collision.collider.GetComponentInParent<Target>();
        if (target != null) TryHit(target);
        else if (Application.isPlaying) Destroy(gameObject, 0.1f);
    }

    public bool TryHit(Target target)
    {
        if (_resolved || target == null || !target.TryHit()) return false;
        _resolved = true;
        if (_statistics != null) _statistics.RegisterHit();
        if (Application.isPlaying) Destroy(gameObject);
        return true;
    }
}
