using System.Collections.Generic;
using UnityEngine;

public class TargetSpawner : MonoBehaviour
{
    [SerializeField] private GameObject _targetPrefab = null;
    [SerializeField] private Vector3 _spawnHalfExtents = new Vector3(16, 2, 7);
    [SerializeField] private Vector2 _massRange = new Vector2(0.5f, 5f);
    [SerializeField] private Vector2 _radiusRange = new Vector2(0.35f, 0.8f);
    [SerializeField] private Vector2 _speedRange = new Vector2(1.5f, 3.5f);
    [SerializeField, Min(1)] private int _initialCount = 6;
    [SerializeField, Min(1)] private int _maxTargets = 12;
    [SerializeField, Min(0.1f)] private float _spawnInterval = 1.5f;
    [SerializeField, Min(0.1f)] private float _targetLifetime = 14f;

    private readonly List<Target> _targets = new List<Target>();
    private float _nextSpawnTime;
    public int ActiveTargets => _targets.FindAll(target => target != null && target.gameObject.activeInHierarchy).Count;

    private void Start()
    {
        for (int i = 0; i < Mathf.Min(_initialCount, _maxTargets); i++) SpawnTarget();
        _nextSpawnTime = Time.time + _spawnInterval;
    }

    private void Update()
    {
        _targets.RemoveAll(target => target == null);
        if (Time.time < _nextSpawnTime) return;
        if (_targets.Count < _maxTargets) SpawnTarget();
        _nextSpawnTime = Time.time + _spawnInterval;
    }

    public Target SpawnTarget()
    {
        if (_targetPrefab == null) return null;
        Vector3 position = transform.position + new Vector3(
            Random.Range(-_spawnHalfExtents.x, _spawnHalfExtents.x),
            Random.Range(-_spawnHalfExtents.y, _spawnHalfExtents.y),
            Random.Range(-_spawnHalfExtents.z, _spawnHalfExtents.z));
        GameObject instance = Instantiate(_targetPrefab, position, Quaternion.identity);
        Target target = instance.GetComponent<Target>();
        float mass = Random.Range(_massRange.x, _massRange.y);
        float radius = Random.Range(_radiusRange.x, _radiusRange.y);
        float direction = Random.value < 0.5f ? -1f : 1f;
        float speed = Random.Range(_speedRange.x, _speedRange.y);
        target.Initialize(mass, radius, Vector3.right * (direction * speed), _targetLifetime);
        _targets.Add(target);
        return target;
    }

    private void OnValidate()
    {
        _massRange.x = Mathf.Max(0.001f, _massRange.x);
        _massRange.y = Mathf.Max(_massRange.x, _massRange.y);
        _radiusRange.x = Mathf.Max(0.001f, _radiusRange.x);
        _radiusRange.y = Mathf.Max(_radiusRange.x, _radiusRange.y);
        _speedRange.x = Mathf.Max(0f, _speedRange.x);
        _speedRange.y = Mathf.Max(_speedRange.x, _speedRange.y);
        _spawnHalfExtents = new Vector3(Mathf.Abs(_spawnHalfExtents.x), Mathf.Abs(_spawnHalfExtents.y), Mathf.Abs(_spawnHalfExtents.z));
    }
}
