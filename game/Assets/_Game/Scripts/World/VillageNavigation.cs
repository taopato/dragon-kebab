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
        private BoxCollider villageFloor, bakeryFloor;
        private BoxCollider eastField, eastPassage, westField, westPassage;

        public static VillageNavigation Create(Transform world)
        {
            var navigation = world.gameObject.AddComponent<VillageNavigation>();
            navigation.villageFloor = AddFloor("Navigation ground", world);
            navigation.bakeryFloor = AddFloor("Bakery ground", world);
            navigation.eastField = AddFloor("East hunting ground", world);
            navigation.eastPassage = AddFloor("East hunting passage", world);
            navigation.westField = AddFloor("West hunting ground", world);
            navigation.westPassage = AddFloor("West hunting passage", world);
            navigation.RefreshFloor();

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

        private static BoxCollider AddFloor(string name, Transform parent)
            => Art.Empty(name, parent).AddComponent<BoxCollider>();

        private void RefreshFloor()
        {
            PlaceFloor(villageFloor, World.MinX, World.MaxX, Balance.NavigationMarketApproachZ, World.MaxZ);

            var bakery = World.CourtyardBounds((Balance.BakeryCourtSouth + Balance.BakeryCourtNorth) * 0.5f);
            bakeryFloor.enabled = bakery.Min < World.MinX || bakery.Max > World.MaxX;
            if (bakeryFloor.enabled)
            {
                bool west = bakery.Min < World.MinX;
                float inside = west ? World.MinX + Balance.NavigationFloorJoin : World.MaxX - Balance.NavigationFloorJoin;
                PlaceFloor(bakeryFloor, inside, west ? bakery.Min : bakery.Max, Balance.BakeryCourtSouth, Balance.BakeryCourtNorth);
            }

            PlaceHuntingGround(eastField, eastPassage, 1f, World.EastOpen);
            PlaceHuntingGround(westField, westPassage, -1f, World.WestOpen);
        }

        private static void PlaceHuntingGround(BoxCollider field, BoxCollider passage, float side, bool open)
        {
            field.enabled = passage.enabled = open;
            if (!open) return;
            PlaceFloor(field, side * World.SideFence, side * World.SideOuter, World.SideSouth, World.SideTop);
            PlaceFloor(passage, side * (World.MaxX - Balance.NavigationFloorJoin),
                side * (World.SideFence + Balance.NavigationFloorJoin), World.SidePassageZ, World.SideTop);
        }

        private static void PlaceFloor(BoxCollider floor, float x1, float x2, float south, float north)
        {
            floor.size = new Vector3(Mathf.Abs(x2 - x1), 1f, north - south);
            floor.center = new Vector3((x1 + x2) * 0.5f, -0.5f, (south + north) * 0.5f);
        }

        private void LateUpdate()
        {
            if (!dirty || data == null || (rebuild != null && !rebuild.isDone)) return;
            dirty = false;
            RefreshFloor();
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
