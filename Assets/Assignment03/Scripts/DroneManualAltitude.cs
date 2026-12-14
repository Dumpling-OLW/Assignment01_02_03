using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneManualAttitude : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float pitchAcceleration = 4f;
        [SerializeField, Min(0f)] private float rollAcceleration = 4f;
        [SerializeField, Min(0f)] private float yawAcceleration = 2f;

        private Rigidbody _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            float pitch = (keyboard.wKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed ? 1f : 0f);
            float roll = (keyboard.aKey.isPressed ? 1f : 0f)
                - (keyboard.dKey.isPressed ? 1f : 0f);
            float yaw = (keyboard.eKey.isPressed ? 1f : 0f)
                - (keyboard.qKey.isPressed ? 1f : 0f);

            Vector3 angularAcceleration = new Vector3(
                pitch * pitchAcceleration,
                yaw * yawAcceleration,
                roll * rollAcceleration);
            _body.AddRelativeTorque(angularAcceleration, ForceMode.Acceleration);
        }
    }
}