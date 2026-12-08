using System.Collections.Generic;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// A seen opponent, as this client sees it (interpolated network state).
    /// </summary>
    public struct BotTarget
    {
        /// <summary>Network client id of the opponent.</summary>
        public ulong ClientId;

        /// <summary>Display name of the opponent.</summary>
        public string Name;

        /// <summary>World point to aim at (chest height).</summary>
        public Vector3 AimPoint;

        /// <summary>Distance from the bot to the opponent.</summary>
        public float Distance;

        /// <summary>True if the line of sight to the opponent is clear.</summary>
        public bool IsVisible;
    }

    /// <summary>
    /// Everything a behaviour may read in one frame. Filled by BotRunner and BotPerception,
    /// built by hand in tests. Contains no Unity objects, so behaviours stay testable.
    /// </summary>
    public sealed class BotContext
    {
        /// <summary>Unscaled time in seconds.</summary>
        public float Time;

        /// <summary>Length of the current frame in seconds.</summary>
        public float DeltaTime;

        /// <summary>World position of the bot's character.</summary>
        public Vector3 SelfPosition;

        /// <summary>World position of the bot's camera.</summary>
        public Vector3 CameraPosition;

        /// <summary>Forward direction of the bot's camera.</summary>
        public Vector3 CameraForward = Vector3.forward;

        /// <summary>The player has an aim controller and a weapon controller (Shooter).</summary>
        public bool CanShoot;

        /// <summary>Aiming is on right now.</summary>
        public bool IsAiming;

        /// <summary>Something blocks the way in the direction the bot moved last frame.</summary>
        public bool ObstacleAhead;

        /// <summary>The bot tried to move but barely moved since the last stuck check.</summary>
        public bool IsStuck;

        /// <summary>Random source for behaviours. Seeded per run, or fixed in tests.</summary>
        public System.Random Random = new System.Random(0);

        /// <summary>All opponents seen this frame, visible or not.</summary>
        public readonly List<BotTarget> Targets = new List<BotTarget>();

        /// <summary>Finds the nearest target with line of sight.</summary>
        public bool TryGetNearestVisibleTarget(out BotTarget target)
        {
            target = default;
            bool found = false;
            foreach (BotTarget candidate in Targets)
            {
                if (!candidate.IsVisible) continue;
                if (!found || candidate.Distance < target.Distance)
                {
                    target = candidate;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Finds a target by client id, visible or not.</summary>
        public bool TryGetTarget(ulong clientId, out BotTarget target)
        {
            foreach (BotTarget candidate in Targets)
            {
                if (candidate.ClientId == clientId)
                {
                    target = candidate;
                    return true;
                }
            }

            target = default;
            return false;
        }

        /// <summary>Random float in [min, max).</summary>
        public float Range(float min, float max) => min + (float)Random.NextDouble() * (max - min);
    }
}
