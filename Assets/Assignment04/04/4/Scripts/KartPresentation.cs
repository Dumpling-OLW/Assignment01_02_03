using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SimulationCourse
{
    /// <summary>Камера позади машины, подсказка управления и перезапуск сцены.</summary>
    public sealed class KartPresentation : MonoBehaviour
    {
        [SerializeField] private Transform _kart;
        [SerializeField] private Vector3 _offset = new Vector3(0, 3.4f, -6.4f);

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void LateUpdate()
        {
            Quaternion heading = Quaternion.Euler(0, _kart.eulerAngles.y, 0);
            transform.position = _kart.position + heading * _offset;
            transform.rotation = Quaternion.LookRotation(_kart.position + Vector3.up * 0.6f - transform.position);
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(12, Screen.height - 65, Screen.width - 24, 53),
                "W — газ   S — тормоз   A/D — руль   Space — ручник   R — сначала\n" +
                "Геймпад: левый стик — газ, тормоз и руль; нижняя кнопка — ручник", style);
        }
    }
}
