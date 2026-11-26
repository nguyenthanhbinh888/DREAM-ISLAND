using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Interaction
{
    /// <summary>
    /// Shared physics scan + line-of-sight + directional priority query used by both PlayerInteractor and PlayerToolController.
    /// </summary>
    public static class WorldTargetQuery
    {
        public static TTarget FindBestTarget<TTarget>(
            Vector2 origin,
            Vector2 facingDirection,
            float maxRange,
            ContactFilter2D filter,
            LayerMask obstacleLayerMask,
            GameObject ignoreRoot,
            List<Collider2D> overlapBuffer,
            List<TTarget> discoveredTargets,
            List<InteractionCandidate> candidateBuffer,
            Func<TTarget, Transform> getTargetTransform,
            Func<TTarget, int> getPriority) where TTarget : class
        {
            overlapBuffer.Clear();
            discoveredTargets.Clear();
            candidateBuffer.Clear();

            Physics2D.OverlapCircle(origin, maxRange, filter, overlapBuffer);

            for (int i = 0; i < overlapBuffer.Count; i++)
            {
                Collider2D col = overlapBuffer[i];
                if (col == null || (ignoreRoot != null && col.gameObject == ignoreRoot))
                {
                    continue;
                }

                TTarget target = col.GetComponentInParent<TTarget>();
                if (target == null || discoveredTargets.Contains(target))
                {
                    continue;
                }

                Transform targetTransform = getTargetTransform(target) ?? col.transform;
                Vector2 targetPos = targetTransform.position;
                bool clearSight = HasClearLineOfSight(origin, targetPos, targetTransform, obstacleLayerMask);

                int idx = discoveredTargets.Count;
                discoveredTargets.Add(target);
                candidateBuffer.Add(new InteractionCandidate(idx, targetPos, getPriority(target), clearSight));
            }

            int bestIndex = InteractionTargetSelector.SelectBestCandidateIndex(
                origin,
                facingDirection,
                maxRange,
                candidateBuffer);

            return bestIndex >= 0 ? discoveredTargets[bestIndex] : null;
        }

        public static bool HasClearLineOfSight(
            Vector2 origin,
            Vector2 targetPos,
            Transform targetRoot,
            LayerMask obstacleLayerMask)
        {
            if (obstacleLayerMask == 0)
            {
                return true;
            }

            RaycastHit2D hit = Physics2D.Linecast(origin, targetPos, obstacleLayerMask);
            if (hit.collider == null)
            {
                return true;
            }

            return targetRoot != null &&
                   (hit.collider.transform == targetRoot || hit.collider.transform.IsChildOf(targetRoot));
        }
    }
}
