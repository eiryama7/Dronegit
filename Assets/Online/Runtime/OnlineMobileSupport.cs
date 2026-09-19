using System.Text;
using UnityEngine;

namespace DroneExpress.Online
{
    internal static class OnlineMobileSupport
    {
        public static bool IsNativeMobile => Application.platform == RuntimePlatform.IPhonePlayer ||
                                             Application.platform == RuntimePlatform.Android;
        public static Rect SafeArea => ClampSafeArea(Screen.safeArea, Screen.width, Screen.height);

        internal static Rect ClampSafeArea(Rect area, int width, int height)
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);
            float left = Mathf.Clamp(area.xMin, 0, width), bottom = Mathf.Clamp(area.yMin, 0, height);
            float right = Mathf.Clamp(area.xMax, left, width), top = Mathf.Clamp(area.yMax, bottom, height);
            return right <= left || top <= bottom ? new Rect(0, 0, width, height) : Rect.MinMaxRect(left, bottom, right, top);
        }

        internal static float FitScale(Vector2 available, Vector2 design) =>
            Mathf.Max(.01f, Mathf.Min(available.x / design.x, available.y / design.y));

        internal static string NormalizeJoinCode(string text)
        {
            var result = new StringBuilder(12);
            foreach (char raw in text ?? string.Empty)
            {
                char c = raw >= '！' && raw <= '～' ? (char)(raw - 0xFEE0) : raw;
                c = char.ToUpperInvariant(c);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) result.Append(c);
                if (result.Length == 12) break;
            }
            return result.ToString();
        }
    }
}
