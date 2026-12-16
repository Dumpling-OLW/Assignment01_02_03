using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Общая отрисовка панели для KartTelemetry из практики 12.</summary>
    public static class HudDrawer
    {
        private static GUIStyle _style;

        public static void Draw(string text)
        {
            if (_style == null)
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17, richText = true, wordWrap = true,
                    padding = new RectOffset(14, 14, 10, 10),
                    normal = { textColor = Color.white }
                };
            float scale = Mathf.Min(Screen.width / 1100f, Screen.height / 700f);
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var area = new Rect(16, 16, 680, 195);
            GUI.Box(area, GUIContent.none);
            GUI.Label(area, text, _style);
            GUI.matrix = original;
        }
    }
}
