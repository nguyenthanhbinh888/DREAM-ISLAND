using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Interaction
{
    /// <summary>
    /// Candidate entry evaluated by InteractionTargetSelector.
    /// </summary>
    public readonly struct InteractionCandidate
    {
        public int Index { get; }
        public Vector2 Position { get; }
        public int Priority { get; }
        public bool HasLineOfSight { get; }

        public InteractionCandidate(int index, Vector2 position, int priority, bool hasLineOfSight = true)
        {
            Index = index;
            Position = position;
            Priority = priority;
            HasLineOfSight = hasLineOfSight;
        }
    }

    /// <summary>
    /// Pure domain selector prioritizing nearby interactables aligned with facing direction.
    /// </summary>
    public static class InteractionTargetSelector
    {
        public static int SelectBestCandidateIndex(
            Vector2 origin,
            Vector2 facingDirection,
            float maxRange,
            IReadOnlyList<InteractionCandidate> candidates)
        {
            if (candidates == null || candidates.Count == 0 || maxRange <= 0f)
            {
                return -1;
            }

            Vector2 dir = facingDirection.sqrMagnitude > 0.0001f ? facingDirection.normalized : Vector2.down;
            float maxRangeSqr = maxRange * maxRange;

            int bestIndex = -1;
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < candidates.Count; i++)
            {
                InteractionCandidate candidate = candidates[i];
                if (!candidate.HasLineOfSight)
                {
                    continue;
                }

                Vector2 toTarget = candidate.Position - origin;
                float sqrDist = toTarget.sqrMagnitude;
                if (sqrDist > maxRangeSqr)
                {
                    continue;
                }

                float dist = Mathf.Sqrt(sqrDist);
                float facingDot = dist > 0.001f ? Vector2.Dot(dir, toTarget / dist) : 1f;
                float score = candidate.Priority * 100f + facingDot * 1.5f - dist;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = candidate.Index;
                }
            }

            return bestIndex;
        }
    }
}
