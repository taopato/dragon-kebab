using UnityEngine;

namespace DragonKebab
{
    // Straight-line mover for NPCs that drives the rig animation.
    public sealed class Walker : MonoBehaviour
    {
        public float Speed = 3f;
        public Rig Rig;
        public Vector3 Target;
        public bool HasTarget;
        public float Stop = 0.08f;

        public bool Arrived => !HasTarget;

        public void GoTo(Vector3 p, float stop = 0.08f)
        {
            Target = new Vector3(p.x, 0f, p.z);
            Stop = stop;
            HasTarget = true;
        }

        public void Face(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 12f);
        }

        private void Update()
        {
            float speed01 = 0f;
            if (HasTarget)
            {
                Vector3 d = Target - transform.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist <= Stop) HasTarget = false;
                else
                {
                    Vector3 step = d / dist * Mathf.Min(dist, Speed * Time.deltaTime);
                    transform.position += step;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 10f);
                    speed01 = 1f;
                }
            }
            if (Rig != null) Rig.Speed01 = Mathf.MoveTowards(Rig.Speed01, speed01, Time.deltaTime * 6f);
        }
    }
}
