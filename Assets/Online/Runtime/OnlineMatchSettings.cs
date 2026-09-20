using System;
using Unity.Netcode;
using UnityEngine;

namespace DroneExpress.Online
{
    public struct OnlineMatchSettings : INetworkSerializable, IEquatable<OnlineMatchSettings>
    {
        public int MatchSeconds, MaxHp, OvertimeSeconds, RespawnSeconds;
        public static OnlineMatchSettings Default => new() { MatchSeconds = 180, MaxHp = 3, OvertimeSeconds = 60, RespawnSeconds = 5 };
        public OnlineMatchSettings Clamped() => new()
        {
            MatchSeconds = Mathf.Clamp(MatchSeconds, 60, 600), MaxHp = Mathf.Clamp(MaxHp, 1, 10),
            OvertimeSeconds = Mathf.Clamp(OvertimeSeconds, 0, 180), RespawnSeconds = Mathf.Clamp(RespawnSeconds, 1, 10)
        };
        public string Summary => $"試合 {MatchSeconds / 60}分　HP {MaxHp}\n延長 {(OvertimeSeconds == 0 ? "なし" : OvertimeSeconds + "秒")}　復帰 {RespawnSeconds}秒";
        public string Encode() => $"{MatchSeconds},{MaxHp},{OvertimeSeconds},{RespawnSeconds}";
        public static bool IsReadyForRules(string readyToken, string rulesToken) =>
            !string.IsNullOrEmpty(rulesToken) && readyToken == rulesToken;
        public static OnlineMatchSettings Decode(string value)
        {
            var parts = (value ?? "").Split(',');
            if (parts.Length != 4 || !int.TryParse(parts[0], out var seconds) || !int.TryParse(parts[1], out var hp) ||
                !int.TryParse(parts[2], out var overtime) || !int.TryParse(parts[3], out var respawn)) return Default;
            return new OnlineMatchSettings { MatchSeconds = seconds, MaxHp = hp, OvertimeSeconds = overtime, RespawnSeconds = respawn }.Clamped();
        }
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref MatchSeconds); serializer.SerializeValue(ref MaxHp);
            serializer.SerializeValue(ref OvertimeSeconds); serializer.SerializeValue(ref RespawnSeconds);
        }
        public bool Equals(OnlineMatchSettings other) => MatchSeconds == other.MatchSeconds && MaxHp == other.MaxHp &&
            OvertimeSeconds == other.OvertimeSeconds && RespawnSeconds == other.RespawnSeconds;
        public override bool Equals(object obj) => obj is OnlineMatchSettings other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(MatchSeconds, MaxHp, OvertimeSeconds, RespawnSeconds);
    }
}
