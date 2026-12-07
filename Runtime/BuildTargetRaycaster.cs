using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LOGIYGames.SurvivalBuilding
{
    /// <summary>
    /// Resolves the active building target from marker triggers and solid world surfaces.
    /// This is an internal runtime detail; input controllers only provide a ray.
    /// </summary>
    internal sealed class BuildTargetRaycaster
    {
        private RaycastHit[] _markerHitBuffer = new RaycastHit[128];

        /// <summary>
        /// Finds the nearest marker trigger or solid surface for the supplied ray.
        /// Markers may slightly overlap their supporting surface but cannot be selected through
        /// a nearer solid obstruction.
        /// </summary>
        public bool TryGetHit(
            PhysicsScene physicsScene,
            Ray ray,
            float maxDistance,
            LayerMask solidLayers,
            float markerSurfaceTolerance,
            out RaycastHit hit)
        {
            hit = default;
            maxDistance = Mathf.Max(0f, maxDistance);
            if (maxDistance <= 0f)
                return false;

            var markerHitCount = GetMarkerQueryHitCount(physicsScene, ray, maxDistance);
            var hasMarkerHit = false;
            var nearestMarkerDistance = float.MaxValue;
            var nearestMarkerHit = default(RaycastHit);

            for (var index = 0; index < markerHitCount; index++)
            {
                var candidate = _markerHitBuffer[index];
                if (candidate.collider == null
                    || candidate.collider.GetComponentInParent<BuildMarker>() == null
                    || candidate.distance >= nearestMarkerDistance)
                {
                    continue;
                }

                hasMarkerHit = true;
                nearestMarkerDistance = candidate.distance;
                nearestMarkerHit = candidate;
            }

            var hasWorldHit = physicsScene.Raycast(
                ray.origin,
                ray.direction,
                out var worldHit,
                maxDistance,
                solidLayers,
                QueryTriggerInteraction.Ignore);

            var allowedTolerance = Mathf.Max(0f, markerSurfaceTolerance);
            if (hasMarkerHit
                && (!hasWorldHit || nearestMarkerDistance <= worldHit.distance + allowedTolerance))
            {
                hit = nearestMarkerHit;
                return true;
            }

            if (!hasWorldHit)
                return false;

            hit = worldHit;
            return true;
        }

        /// <summary>Queries all colliders and grows the reusable buffer only when it is full.</summary>
        private int GetMarkerQueryHitCount(PhysicsScene physicsScene, Ray ray, float maxDistance)
        {
            int hitCount;
            do
            {
                hitCount = physicsScene.Raycast(
                    ray.origin,
                    ray.direction,
                    _markerHitBuffer,
                    maxDistance,
                    ~0,
                    QueryTriggerInteraction.Collide);

                if (hitCount < _markerHitBuffer.Length)
                    return hitCount;

                // The result buffer may be full. Grow and query again to avoid silently missing
                // a nearby marker in scenes containing many colliders.
                Array.Resize(ref _markerHitBuffer, _markerHitBuffer.Length * 2);
            }
            while (true);
        }
    }
}
