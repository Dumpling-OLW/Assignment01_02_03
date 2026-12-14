using UnityEngine;

public class ShootingStats : MonoBehaviour
{
    [SerializeField] private CannonController _cannon = null;
    [SerializeField] private TargetSpawner _spawner = null;
    public int Shots { get; private set; }
    public int Hits { get; private set; }
    public float Accuracy => Shots > 0 ? 100f * Hits / Shots : 0f;

    public void RegisterShot() { Shots++; }
    public void RegisterHit() { Hits++; }

    private void OnGUI()
    {
        GUI.Box(new Rect(16, 16, 480, 340), "");
        var style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(30, 28, 450, 28), "Задание №1: Стрельба по мишеням", style);
        GUI.Label(new Rect(30, 59, 450, 26), $"Выстрелы: {Shots}   Попадания: {Hits}   Точность: {Accuracy:F0}%", style);
        if (_cannon != null)
        {
            GUI.Label(new Rect(30, 87, 450, 26), $"Следующее ядро: {_cannon.CurrentMass:F2} кг; r = {_cannon.CurrentRadius:F2} м", style);
            GUI.Label(new Rect(30, 119, 450, 26), $"Сила выстрела (скорость): {_cannon.LaunchSpeed:F1} м/с", style);
            float speed = GUI.HorizontalSlider(new Rect(30, 151, 440, 20), _cannon.LaunchSpeed,
                _cannon.SpeedLimits.x, _cannon.SpeedLimits.y);
            GUI.Label(new Rect(30, 179, 450, 26), $"Угол возвышения: {_cannon.Elevation:F1}°", style);
            float angle = GUI.HorizontalSlider(new Rect(30, 211, 440, 20), _cannon.Elevation,
                _cannon.AngleLimits.x, _cannon.AngleLimits.y);
            if (!Mathf.Approximately(speed, _cannon.LaunchSpeed) || !Mathf.Approximately(angle, _cannon.Elevation))
                _cannon.SetAim(speed, angle);
        }
        GUI.Label(new Rect(30, 243, 450, 26), "W/S — угол; ↑/↓ — сила выстрела", style);
        GUI.Label(new Rect(30, 271, 450, 26), "A/D или Q/E — поворот; пробел — выстрел", style);
        string targets = _spawner != null ? $"Мишеней: {_spawner.ActiveTargets}" : "";
        GUI.Label(new Rect(30, 305, 450, 26), targets, style);
    }
}
