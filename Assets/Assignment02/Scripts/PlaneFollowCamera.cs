using UnityEngine;

public class PlaneFollowCamera : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private float _distance = 12f;
    [SerializeField] private float _height = 4f;
    [SerializeField] private float _response = 5f;

    private void LateUpdate()
    {
        Vector3 desired = _target.position - _target.forward * _distance + Vector3.up * _height;
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-_response * Time.deltaTime));
        Vector3 look = _target.position + _target.forward * 8f + Vector3.up * 1.3f;
        transform.rotation = Quaternion.LookRotation(look - transform.position, Vector3.up);
    }
}
