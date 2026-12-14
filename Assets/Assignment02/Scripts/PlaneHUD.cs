using UnityEngine;

public class PlaneHUD : MonoBehaviour
{
    [SerializeField] private PlaneController _plane;
    private Vector3 _previousVelocity;
    private bool _hasSample;
    private GUIStyle _label, _title, _warning;
    public float GForce { get; private set; }
    public float VerticalSpeed => _plane.Body.linearVelocity.y;
    public Vector3 Attitude
    {
        get
        {
            Vector3 e = _plane.transform.eulerAngles;
            return new Vector3(-Mathf.DeltaAngle(0, e.x), e.y, -Mathf.DeltaAngle(0, e.z));
        }
    }

    public void ResetTelemetry() { _hasSample = false; GForce = 0; }
    private void FixedUpdate()
    {
        Vector3 velocity = _plane.Body.linearVelocity;
        if (_hasSample)
            GForce = ((velocity - _previousVelocity) / Time.fixedDeltaTime - Physics.gravity).magnitude
                / Mathf.Max(Physics.gravity.magnitude, 0.01f);
        _previousVelocity = velocity;
        _hasSample = true;
    }

    private void OnGUI()
    {
        if (_plane.Body == null) return;
        if (_label == null)
        {
            _label = new GUIStyle(GUI.skin.label) { fontSize = 17, normal = { textColor = Color.white } };
            _title = new GUIStyle(_label) { fontSize = 21, fontStyle = FontStyle.Bold };
            _warning = new GUIStyle(_title) { normal = { textColor = new Color(1, 0.38f, 0.2f) } };
        }
        float scale = Mathf.Clamp(Screen.height / 850f, 0.65f, 1.3f);
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUI.Box(new Rect(16, 16, 365, 365), GUIContent.none);
        GUI.Label(new Rect(30, 26, 340, 32), "КУКУРУЗНИК  /  Задание №2", _title);
        float speed = _plane.AirSpeed;
        Vector3 attitude = Attitude;
        string[] rows = {
            $"Скорость   {speed:F1} м/с  /  {speed * 3.6f:F0} км/ч",
            $"Угол атаки α   {_plane.AngleOfAttack:F1}°",
            $"Тяга   {_plane.Motor.Thrust / 1000f:F2} кН",
            $"Газ   {_plane.Motor.Throttle * 100f:F0}%",
            $"Вертикальная скорость   {VerticalSpeed:+0.0;-0.0;0.0} м/с",
            $"Крен   {attitude.z:+0.0;-0.0;0.0}°   Тангаж   {attitude.x:+0.0;-0.0;0.0}°",
            $"Курс / Yaw   {attitude.y:F0}°",
            $"Перегрузка   {GForce:F2} G",
            $"Высота   {_plane.transform.position.y:F0} м",
            $"Подъём L / R   {_plane.WingLift.x / 1000f:F2} / {_plane.WingLift.y / 1000f:F2} кН",
            $"Сопротивление   {_plane.AerodynamicDrag / 1000f:F2} кН"
        };
        for (int i = 0; i < rows.Length; i++)
            GUI.Label(new Rect(30, 66 + i * 25, 345, 28), rows[i], _label);
        if (_plane.IsStalled) GUI.Label(new Rect(405, 28, 450, 35), "СВАЛИВАНИЕ — опусти нос, добавь газ", _warning);
        if (_plane.Braking) GUI.Label(new Rect(405, 68, 300, 30), "ВОЗДУШНЫЙ ТОРМОЗ", _label);
        float bottom = Screen.height / scale - 82;
        GUI.Box(new Rect(16, bottom, 850, 66), GUIContent.none);
        GUI.Label(new Rect(30, bottom + 7, 825, 26), "W / ↑ — нос вниз    S / ↓ — нос вверх    A / D — крен    Q / E — рыскание", _label);
        GUI.Label(new Rect(30, bottom + 33, 825, 26), "Left Shift / Ctrl — газ + / −    Пробел — воздушный тормоз    R — начать полёт заново", _label);
        GUI.matrix = old;
    }
}
