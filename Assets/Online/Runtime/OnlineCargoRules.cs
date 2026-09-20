using UnityEngine;

namespace DroneExpress.Online
{
    public enum OnlineCargoKind : byte { Light, Heavy, Fragile }

    public static class OnlineCargoRules
    {
        public const float SpecialInterval = 45f;
        public const float SpecialLifetime = 35f;
        public const float SpecialWarningSeconds = 5f;
        public const int SpecialScore = 350;
        public static bool ShowSpecialStatus(bool active, float nextSeconds) => active || nextSeconds <= SpecialWarningSeconds;
        public static string Name(OnlineCargoKind kind, bool special = false) => special ? "特別配送" :
            kind == OnlineCargoKind.Heavy ? "重量荷物" : kind == OnlineCargoKind.Fragile ? "壊れ物" : "軽量荷物";
        public static int Score(OnlineCargoKind kind, int damage, bool special = false) => special ? SpecialScore :
            kind == OnlineCargoKind.Heavy ? 180 : kind == OnlineCargoKind.Fragile ? 200 - Mathf.Clamp(damage, 0, 3) * 40 : 100;
        public static float CarryMass(OnlineCargoKind kind) => kind == OnlineCargoKind.Heavy ? .12f : .05f;
        public static float MoveScale(OnlineCargoKind kind) => kind == OnlineCargoKind.Heavy ? .72f : 1f;
        public static Color Color(OnlineCargoKind kind, bool special = false) => special ? new Color(1f, .7f, .08f) :
            kind == OnlineCargoKind.Heavy ? new Color(.45f, .6f, 1f) : kind == OnlineCargoKind.Fragile ? new Color(1f, .45f, .65f) : new Color(.4f, 1f, .7f);
        public static bool CanDamage(OnlineCargoKind kind, OnlineCargoPhase phase, float speed) =>
            kind == OnlineCargoKind.Fragile && (phase == OnlineCargoPhase.Carried || phase == OnlineCargoPhase.Dropped) &&
            !float.IsNaN(speed) && !float.IsInfinity(speed) && speed >= 6f && speed <= 100f;
    }
}
