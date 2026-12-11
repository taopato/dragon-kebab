using UnityEngine;

namespace DragonKebab
{
    // The kebab master: joystick movement, auto attack, carries a stack on his back.
    public sealed class Player : MonoBehaviour
    {
        public ItemStack Back;
        public Rig Rig;
        public Fighter Fighter;
        public Interactor Interactor;
        public Vector2? AutoInput;   // set by the dev autopilot

        private CharacterController controller;
        private Transform backPivot;
        private Vector3 velocity;
        private float stunUntil;
        private Vector3 bump;

        public int Capacity
        {
            get => Back.Capacity;
            set => Back.Capacity = value;
        }

        public static Player Create(Vector3 pos)
        {
            var g = new GameObject("Player");
            g.transform.position = pos;
            var p = g.AddComponent<Player>();
            p.controller = g.AddComponent<CharacterController>();
            p.controller.height = 1.6f;
            p.controller.radius = 0.38f;
            p.controller.center = new Vector3(0, 0.8f, 0);
            p.controller.stepOffset = 0.2f;
            p.Rig = Rig.Human(g.transform, Color.white, Art.Hex("#37474F"), Art.Hex("#F1C27D"), Hat.Chef, true, 1.05f);
            Art.Prim(PrimitiveType.Cube, p.Rig.Body, new Vector3(0, 0.33f, 0.24f), new Vector3(0.5f, 0.55f, 0.05f), Art.Hex("#E53935"));
            // Big kebab cleaver in the right hand.
            var cleaver = Art.Empty("Cleaver", p.Rig.Hand).transform;
            cleaver.localRotation = Quaternion.Euler(90, 0, 0);
            Art.Prim(PrimitiveType.Cube, cleaver, new Vector3(0, 0, 0.12f), new Vector3(0.06f, 0.06f, 0.26f), Art.Hex("#5D4037"));
            Art.Prim(PrimitiveType.Cube, cleaver, new Vector3(0, 0.08f, 0.42f), new Vector3(0.03f, 0.3f, 0.38f), Art.Hex("#CFD8DC"));
            p.backPivot = Art.Empty("BackPivot", g.transform, new Vector3(0, 0.95f, -0.48f)).transform;
            p.Back = Art.Empty("Back", p.backPivot).AddComponent<ItemStack>();
            p.Back.Capacity = Balance.StartCapacity;
            p.Fighter = g.AddComponent<Fighter>();
            p.Fighter.Damage = Balance.PlayerDamage;
            p.Fighter.Interval = Balance.PlayerAttackInterval;
            p.Fighter.Range = Balance.PlayerAttackRange;
            p.Fighter.Rig = p.Rig;
            p.Interactor = g.AddComponent<Interactor>();
            p.Interactor.Back = p.Back;
            p.Interactor.IsPlayer = true;
            return p;
        }

        // A whelp bite: tiny knockback and a short stun; the player never dies.
        public void Bump(Vector3 from)
        {
            Vector3 d = transform.position - from;
            d.y = 0f;
            bump = d.normalized * 6f;
            stunUntil = Time.time + 0.35f;
            Tween.Pop(Rig.transform, 0.25f, 0.2f, Rig.transform.localScale);
            Sfx.Play(Sfx.Hit, 0.4f, 0.8f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = AutoInput ?? Joystick.Value;
            if (Time.time < stunUntil) input = Vector2.zero;
            Vector3 dir = new Vector3(input.x, 0f, input.y);
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            Vector3 target = dir * Balance.PlayerSpeed;
            velocity = Vector3.MoveTowards(velocity, target, dt * 40f);
            bump = Vector3.MoveTowards(bump, Vector3.zero, dt * 25f);
            controller.Move((velocity + bump) * dt);
            Vector3 p = transform.position;
            p.y = 0f;
            p.x = Mathf.Clamp(p.x, World.MinX, World.MaxX);
            p.z = Mathf.Clamp(p.z, World.MinZ, World.MaxZ);
            transform.position = p;

            if (velocity.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(velocity), dt * 14f);
            else if (Fighter.Current != null)
            {
                Vector3 to = Fighter.Current.transform.position - p;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 14f);
            }

            float speed01 = Mathf.Clamp01(velocity.magnitude / Balance.PlayerSpeed);
            Rig.Speed01 = speed01;
            Rig.Carrying = false;
            // The back stack leans against the walking direction.
            Vector3 local = transform.InverseTransformDirection(velocity) / Balance.PlayerSpeed;
            backPivot.localRotation = Quaternion.Slerp(backPivot.localRotation, Quaternion.Euler(-local.z * 9f, 0, local.x * 9f), dt * 8f);
        }
    }
}
