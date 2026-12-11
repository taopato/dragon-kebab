using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace DragonKebab
{
    public sealed class VillageNavigation : MonoBehaviour
    {
        private NavMeshSurface surface;
        private NavMeshData data;
        private AsyncOperation rebuild;
        private bool dirty;

        public static VillageNavigation Create(Transform world)
        {
            var navigation = world.gameObject.AddComponent<VillageNavigation>();
            var ground = Art.Empty("Navigation ground", world).AddComponent<BoxCollider>();
            ground.size = Balance.NavigationFloor;
            ground.center = new Vector3(0f, -ground.size.y * 0.5f, Balance.NavigationFloorCenterZ);

            var surface = world.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = Balance.NavigationVoxelSize;
            navigation.surface = surface;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            navigation.data = surface.navMeshData;
            return navigation;
        }

        public void RequestRebuild() => dirty = true;

        private void LateUpdate()
        {
            if (!dirty || data == null || (rebuild != null && !rebuild.isDone)) return;
            dirty = false;
            Physics.SyncTransforms();
            rebuild = surface.UpdateNavMesh(data);
        }

        private void OnDestroy()
        {
            if (data == null) return;
            if (rebuild != null && !rebuild.isDone) NavMeshBuilder.Cancel(data);
            if (Application.isPlaying) Destroy(data);
            else DestroyImmediate(data);
        }

        public static bool TryPoint(Vector3 position, out Vector3 point)
        {
            bool found = NavMesh.SamplePosition(position, out var hit, Balance.NavigationSnap, NavMesh.AllAreas);
            point = found ? hit.position : position;
            return found;
        }

        // People pass through each other (the genre standard): only dragons steer around other agents.
        // Crowd separation would otherwise shove the player into chefs, porters and queueing customers.
        public static NavMeshAgent Attach(GameObject actor, bool avoidOthers = false)
        {
            if (TryPoint(actor.transform.position, out var point)) actor.transform.position = point;
            var agent = actor.AddComponent<NavMeshAgent>();
            agent.radius = Balance.NavigationActorRadius;
            agent.acceleration = Balance.NavigationAcceleration;
            agent.updateRotation = false;
            agent.autoBraking = false;
            agent.obstacleAvoidanceType = avoidOthers ? ObstacleAvoidanceType.LowQualityObstacleAvoidance
                : ObstacleAvoidanceType.NoObstacleAvoidance;
            return agent;
        }

        public static bool Place(NavMeshAgent agent, Vector3 position)
            => TryPoint(position, out var point) && agent.Warp(point);

        // The physics check also covers the frame before a newly closed gate is carved.
        public static Vector3 ConstrainStep(Vector3 position, Vector3 step)
        {
            float distance = step.magnitude;
            if (distance <= Mathf.Epsilon) return Vector3.zero;
            if (Physics.SphereCast(position + Vector3.up * Balance.NavigationProbeHeight,
                Balance.NavigationProbeRadius, step / distance, out var hit, distance,
                Physics.AllLayers, QueryTriggerInteraction.Ignore))
                return Vector3.ProjectOnPlane(step, hit.normal);
            return step;
        }

        public static BoxCollider Block(Transform parent, float width, float depth, Vector3 offset = default)
        {
            var box = parent.gameObject.AddComponent<BoxCollider>();
            box.center = offset + Vector3.up * (Balance.NavigationBlockHeight * 0.5f);
            box.size = new Vector3(width, Balance.NavigationBlockHeight, depth);
            return box;
        }

        // Only trees, big rocks and the fountain block; pebbles, plants and props stay walkable.
        public static void BlockScenery(string path, GameObject model, float size)
        {
            bool rock = path.StartsWith("Kenney/Nature/rock", System.StringComparison.Ordinal);
            if (!path.StartsWith("Kenney/Nature/tree", System.StringComparison.Ordinal)
                && !(rock && size >= Balance.NavigationMinRockSize)
                && path != "Kenney/Town/fountainRound") return;

            var collider = model.AddComponent<CapsuleCollider>();
            bool tree = path.StartsWith("Kenney/Nature/tree", System.StringComparison.Ordinal);
            var bounds = Art.Bounds(model);
            collider.radius = tree ? size * Balance.NavigationTrunkRadius
                : Mathf.Min(bounds.extents.x, bounds.extents.z);
            collider.height = Mathf.Max(Balance.NavigationBlockHeight, collider.radius * 2f);
            collider.center = Vector3.up * (collider.height * 0.5f);
        }
    }
}
