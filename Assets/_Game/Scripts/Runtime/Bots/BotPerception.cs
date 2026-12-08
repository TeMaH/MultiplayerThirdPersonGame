using System.Collections.Generic;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Fills <see cref="BotContext"/> with what the bot can see: opponents, obstacles and whether it is stuck.
    /// </summary>
    public sealed class BotPerception
    {
        #region Fields & Properties

        private static readonly IComparer<RaycastHit> k_DistanceComparer =
            Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        private readonly List<CorePlayerState> m_Players = new List<CorePlayerState>();
        private readonly RaycastHit[] m_Hits = new RaycastHit[16];
        private float m_NextScanTime;
        private Vector3 m_LastStuckCheckPosition;
        private float m_NextStuckCheckTime = -1f;

        #endregion

        #region Public Methods

        /// <summary>
        /// Updates targets, <see cref="BotContext.ObstacleAhead"/> and <see cref="BotContext.IsStuck"/>.
        /// Time, positions and camera direction must already be set by the caller.
        /// </summary>
        public void Fill(BotContext context, CorePlayerState self, Vector3 lastMoveDirection, BotSettings settings)
        {
            if (context.Time >= m_NextScanTime)
            {
                m_NextScanTime = context.Time + settings.TargetScanInterval;
                m_Players.Clear();
                m_Players.AddRange(Object.FindObjectsByType<CorePlayerState>());
            }

            context.Targets.Clear();
            Vector3 eye = self.transform.position + Vector3.up * settings.EyeHeight;
            foreach (CorePlayerState player in m_Players)
            {
                if (player == null || player == self || !player.IsSpawned || !player.IsActive)
                {
                    continue;
                }

                Vector3 aimPoint = player.transform.position + Vector3.up * settings.AimPointHeight;
                context.Targets.Add(new BotTarget
                {
                    ClientId = player.OwnerClientId,
                    Name = player.PlayerName,
                    AimPoint = aimPoint,
                    Distance = Vector3.Distance(eye, aimPoint),
                    IsVisible = HasLineOfSight(eye, aimPoint, self, player)
                });
            }

            Vector3 flatMove = BotMath.Flatten(lastMoveDirection);
            if (flatMove.sqrMagnitude > 0.01f)
            {
                Vector3 origin = self.transform.position + Vector3.up * 0.5f;
                context.ObstacleAhead = FirstHitOwner(origin, flatMove.normalized, settings.ObstacleCheckDistance, self, out _);
            }
            else
            {
                context.ObstacleAhead = false;
            }

            context.IsStuck = false;
            if (m_NextStuckCheckTime < 0f)
            {
                m_NextStuckCheckTime = context.Time + settings.StuckCheckInterval;
                m_LastStuckCheckPosition = self.transform.position;
            }
            else if (context.Time >= m_NextStuckCheckTime)
            {
                float moved = BotMath.Flatten(self.transform.position - m_LastStuckCheckPosition).magnitude;
                context.IsStuck = flatMove.sqrMagnitude > 0.01f && moved < settings.StuckMinDistance;
                m_LastStuckCheckPosition = self.transform.position;
                m_NextStuckCheckTime = context.Time + settings.StuckCheckInterval;
            }
        }

        /// <summary>Forgets the player list and the stuck timer. Called on spawn and respawn.</summary>
        public void Reset()
        {
            m_NextScanTime = 0f;
            m_NextStuckCheckTime = -1f;
            m_Players.Clear();
        }

        #endregion

        #region Private Methods

        private bool HasLineOfSight(Vector3 from, Vector3 to, CorePlayerState self, CorePlayerState target)
        {
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < 1e-4f)
            {
                return true;
            }

            if (!FirstHitOwner(from, delta.normalized, delta.magnitude, self, out CorePlayerState owner))
            {
                return true;
            }

            return owner == target;
        }

        /// <summary>
        /// Casts a ray and returns true if it hits anything other than the bot itself.
        /// <paramref name="owner"/> is the player that owns the first collider hit, or null for level geometry.
        /// </summary>
        private bool FirstHitOwner(Vector3 origin, Vector3 direction, float distance, CorePlayerState self, out CorePlayerState owner)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, m_Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(m_Hits, 0, count, k_DistanceComparer);
            for (int i = 0; i < count; i++)
            {
                var hitOwner = m_Hits[i].collider.GetComponentInParent<CorePlayerState>();
                if (hitOwner == self)
                {
                    continue;
                }

                owner = hitOwner;
                return true;
            }

            owner = null;
            return false;
        }

        #endregion
    }
}
