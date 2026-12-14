using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class Target : MonoBehaviour
{
    private bool _wasHit;
    public float Mass { get; private set; }
    public float Radius { get; private set; }

    public void Initialize(float mass, float radius, Vector3 horizontalVelocity, float lifetime)
    {
        Mass = Mathf.Max(0.001f, mass);
        Radius = Mathf.Max(0.001f, radius);
        transform.localScale = Vector3.one * (2f * Radius);
        GetComponent<SphereCollider>().radius = 0.5f;
        Rigidbody body = GetComponent<Rigidbody>();
        body.mass = Mass;
        body.useGravity = false;
        body.linearDamping = 0f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.linearVelocity = new Vector3(horizontalVelocity.x, 0, horizontalVelocity.z);
        if (Application.isPlaying) Destroy(gameObject, lifetime);
    }

    public bool TryHit()
    {
        if (_wasHit) return false;
        _wasHit = true;
        GetComponent<SphereCollider>().enabled = false;
        if (Application.isPlaying) Destroy(gameObject);
        return true;
    }
}
