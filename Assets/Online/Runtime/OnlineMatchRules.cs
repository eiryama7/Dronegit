using System;
using System.Collections.Generic;
using UnityEngine;

namespace DroneExpress.Online
{
    public enum OnlineMatchPhase : byte
    {
        Waiting,
        Countdown,
        Playing,
        Overtime,
        Reconnecting,
        Finished
    }

    public enum OnlineCargoPhase : byte
    {
        Spawned,
        Carried,
        Dropped,
        Delivered,
        Respawning
    }

    public static class OnlineMatchRules
    {
        public const int MaxPlayers = 2;
        public const int InitialCargoCount = 5;
        public const int DeliveryScore = 100;
        public const int MaxHp = 3;
        public const float CountdownSeconds = 3f;
        public const float MatchSeconds = 180f;
        public const float OvertimeSeconds = 60f;
        public const float CargoRespawnSeconds = 3f;
        public const float RespawnSeconds = 5f;
        public const float RespawnInvulnerabilitySeconds = 2f;
        public const float DamageCooldownSeconds = 0.75f;
        public const float FireCooldownSeconds = 0.8f;
        public const float HitSlowSeconds = 0.8f;
        public const float HitMoveScale = 0.5f;
        public const float ProjectileRadius = 0.35f;
        public const float ProjectileLifetimeSeconds = 3f;
        public const float DisconnectGraceSeconds = 30f;

        public static bool IsMatchActive(OnlineMatchPhase phase)
        {
            return phase == OnlineMatchPhase.Playing || phase == OnlineMatchPhase.Overtime;
        }

        public static bool ShouldFinishRegulation(int firstScore, int secondScore)
        {
            return firstScore != secondScore;
        }

        public static int ResolveWinner(int firstScore, int secondScore)
        {
            if (firstScore == secondScore)
            {
                return -1;
            }

            return firstScore > secondScore ? 0 : 1;
        }

        public static int SelectRespawnPoint(
            IReadOnlyList<Vector3> candidates,
            IReadOnlyList<Vector3> players,
            IReadOnlyList<Vector3> cargo,
            int previousIndex,
            float playerClearance,
            float cargoClearance,
            int seed)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return -1;
            }

            var strict = CollectValid(candidates, players, cargo, previousIndex, playerClearance, cargoClearance, true);
            if (strict.Count > 0)
            {
                return strict[new System.Random(seed).Next(strict.Count)];
            }

            var relaxed = CollectValid(candidates, players, cargo, previousIndex, 0f, cargoClearance, false);
            return relaxed.Count > 0 ? relaxed[new System.Random(seed).Next(relaxed.Count)] : -1;
        }

        private static List<int> CollectValid(
            IReadOnlyList<Vector3> candidates,
            IReadOnlyList<Vector3> players,
            IReadOnlyList<Vector3> cargo,
            int previousIndex,
            float playerClearance,
            float cargoClearance,
            bool excludePrevious)
        {
            var result = new List<int>();
            for (var i = 0; i < candidates.Count; i++)
            {
                if (excludePrevious && i == previousIndex)
                {
                    continue;
                }

                if (IsNearAny(candidates[i], players, playerClearance) ||
                    IsNearAny(candidates[i], cargo, cargoClearance))
                {
                    continue;
                }

                result.Add(i);
            }

            return result;
        }

        private static bool IsNearAny(Vector3 point, IReadOnlyList<Vector3> others, float clearance)
        {
            if (others == null || clearance <= 0f)
            {
                return false;
            }

            var squared = clearance * clearance;
            for (var i = 0; i < others.Count; i++)
            {
                if ((point - others[i]).sqrMagnitude < squared)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
