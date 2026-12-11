using UnityEngine;
using UnityEngine.AI;

namespace DragonKebab
{
    // Shared ground movement for customers, workers and ground dragons.
    public sealed class Walker : MonoBehaviour
    {
        public float Speed = 3f;
        public Rig Rig;
        public bool AvoidOthers;   // dragons only
        public bool Staff;         // village staff: slowed by the Frost Pass cold
        private NavMeshAgent agent;
        private Vector3 target, destination;
        private bool moving, needsPath;
        private float stoppingDistance, retryAt;

        public bool Arrived => !moving;

        private void Start()
        {
            agent = VillageNavigation.Attach(gameObject, AvoidOthers);
            agent.autoBraking = true;
        }

        public void GoTo(Vector3 position, float stop = Balance.NavigationCornerTolerance)
        {
            if (moving && (target - position).sqrMagnitude < Balance.NavigationRepathDistance * Balance.NavigationRepathDistance
                && stoppingDistance == stop) return;
            target = position;
            stoppingDistance = stop;
            moving = needsPath = true;
        }

        public void Halt()
        {
            if (!moving) return;
            moving = false;
            if (agent != null && agent.isOnNavMesh) agent.ResetPath();
        }

        public void Warp(Vector3 position)
        {
            if (agent == null) { transform.position = position; return; }
            agent.enabled = true;
            VillageNavigation.Place(agent, position);
        }

        public void Nudge(Vector3 step)
        {
            if (agent != null && agent.isOnNavMesh) agent.Move(step);
        }

        private void OnDisable()
        {
            Halt();
            if (agent != null) agent.enabled = false;
        }

        public void Face(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0f;
            if (direction != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * Balance.NavigationTurnSpeed);
        }

        private void Update()
        {
            if (!agent.enabled) agent.enabled = true;
            if (!agent.isOnNavMesh && !VillageNavigation.Place(agent, transform.position)) return;
            agent.speed = Staff ? Speed * Warmth.WorkerSpeed(transform.position) : Speed;
            if (moving)
            {
                if (needsPath || agent.isPathStale || (!agent.hasPath && !agent.pathPending && Time.time >= retryAt))
                {
                    retryAt = Time.time + Balance.NavigationRetry;
                    needsPath = false;
                    if (VillageNavigation.TryPoint(target, out destination))
                    {
                        agent.stoppingDistance = stoppingDistance;
                        agent.SetDestination(destination);
                    }
                }
                float arrival = stoppingDistance + Balance.NavigationArrivalTolerance;
                Vector3 remaining = destination - transform.position;
                remaining.y = 0f;
                if (!agent.pathPending && (remaining.sqrMagnitude <= arrival * arrival
                    || (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete && agent.remainingDistance <= arrival)))
                    Halt();
                else if (agent.velocity.sqrMagnitude > 0f)
                    Face(transform.position + agent.velocity);
            }
            if (Rig != null)
            {
                float speed = Speed > 0f ? Mathf.Clamp01(agent.velocity.magnitude / Speed) : 0f;
                Rig.Speed01 = Mathf.MoveTowards(Rig.Speed01, speed, Time.deltaTime * Balance.NavigationAnimationSpeed);
            }
        }
    }
}
