using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum DragonKind { Lizard, Whelp, FireDrake }

    // Chubby procedural dragon. Forest dragons wander and are hunted; wave dragons march on the village.
    public sealed class Dragon : MonoBehaviour
    {
        public static readonly List<Dragon> All = new List<Dragon>();

        public DragonKind Kind;
        public bool Wave;
        public int Hp, MaxHp;
        public bool Dead => Hp <= 0;
        public System.Action<Dragon> Died;

        private float speed;
        private int drops;
        private Transform model, wingL, wingR, body;
        private readonly List<Transform> legs = new List<Transform>();
        private readonly List<(MeshRenderer r, Material m)> paint = new List<(MeshRenderer, Material)>();
        private Vector3 wanderTarget;
        private float wanderTimer, attackTimer, flashTimer, stunTimer;
        private IBurnable burnTarget;
        private GameObject hpBar;
        private Transform hpFill;
        private float moving;
        private float baseScale;
        private Vector3 knock;
        private float seed;

        public static Dragon Spawn(DragonKind kind, Vector3 pos, bool wave)
        {
            var g = new GameObject(kind.ToString());
            g.transform.position = pos;
            var d = g.AddComponent<Dragon>();
            d.Kind = kind;
            d.Wave = wave;
            d.seed = Random.Range(0f, 100f);
            switch (kind)
            {
                case DragonKind.Lizard: d.MaxHp = 3; d.speed = 2.3f; d.drops = 1; d.baseScale = 0.75f; break;
                case DragonKind.Whelp: d.MaxHp = 8; d.speed = 2.5f; d.drops = 2; d.baseScale = 1.0f; break;
                default: d.MaxHp = 22; d.speed = 2.0f; d.drops = 4; d.baseScale = 1.45f; break;
            }
            d.Hp = d.MaxHp;
            d.Build();
            d.wanderTarget = pos;
            Tween.ScaleIn(d.model, Vector3.one * d.baseScale, 0.4f);
            return d;
        }

        private void Build()
        {
            model = Art.Empty("Model", transform).transform;
            Color main, belly, wing;
            switch (Kind)
            {
                case DragonKind.Lizard: main = Art.Hex("#7CB342"); belly = Art.Hex("#E6EE9C"); wing = main; break;
                case DragonKind.Whelp: main = Art.Hex("#F0653A"); belly = Art.Hex("#FFD59A"); wing = Art.Hex("#C62828"); break;
                default: main = Art.Hex("#7E57C2"); belly = Art.Hex("#D1C4E9"); wing = Art.Hex("#4527A0"); break;
            }
            bool lizard = Kind == DragonKind.Lizard;
            Transform m = model;
            Art.Decal(m, Vector3.zero, 1.6f, Sprites.SoftShadow, Color.white);
            body = Art.Empty("Body", m).transform;
            float h = lizard ? 0.42f : 0.62f;
            Paint(Art.Prim(PrimitiveType.Sphere, body, new Vector3(0, h, 0), lizard ? new Vector3(0.7f, 0.46f, 1.15f) : new Vector3(0.92f, 0.78f, 1.05f), main), main);
            Paint(Art.Prim(PrimitiveType.Sphere, body, new Vector3(0, h - 0.08f, 0.14f), lizard ? new Vector3(0.56f, 0.34f, 0.9f) : new Vector3(0.74f, 0.6f, 0.8f), belly), belly);
            float hy = lizard ? 0.62f : 1.08f, hz = lizard ? 0.62f : 0.5f;
            Paint(Art.Prim(PrimitiveType.Sphere, body, new Vector3(0, hy, hz), Vector3.one * (lizard ? 0.48f : 0.64f), main), main);
            Paint(Art.Prim(PrimitiveType.Sphere, body, new Vector3(0, hy - 0.08f, hz + 0.3f), new Vector3(0.42f, 0.3f, 0.42f), main), main);
            Art.Prim(PrimitiveType.Sphere, body, new Vector3(-0.08f, hy - 0.02f, hz + 0.5f), Vector3.one * 0.05f, Art.Hex("#3E2723"));
            Art.Prim(PrimitiveType.Sphere, body, new Vector3(0.08f, hy - 0.02f, hz + 0.5f), Vector3.one * 0.05f, Art.Hex("#3E2723"));
            for (int s = -1; s <= 1; s += 2)
            {
                Art.Prim(PrimitiveType.Sphere, body, new Vector3(0.16f * s, hy + 0.12f, hz + 0.22f), Vector3.one * 0.2f, Color.white);
                Art.Prim(PrimitiveType.Sphere, body, new Vector3(0.17f * s, hy + 0.12f, hz + 0.31f), Vector3.one * 0.1f, Art.Hex("#1B1B1B"));
                if (!lizard)
                    Art.Prim(PrimitiveType.Capsule, body, new Vector3(0.17f * s, hy + 0.36f, hz - 0.08f), new Vector3(0.09f, 0.14f, 0.09f), belly, new Vector3(-35f, 0, 15f * s));
                var leg = Art.Empty("Leg", body, new Vector3(0.3f * s, 0.3f, 0.3f)).transform;
                Paint(Art.Prim(PrimitiveType.Capsule, leg, new Vector3(0, -0.14f, 0), new Vector3(0.22f, 0.16f, 0.22f), main), main);
                legs.Add(leg);
                var back = Art.Empty("Leg", body, new Vector3(0.3f * s, 0.3f, -0.3f)).transform;
                Paint(Art.Prim(PrimitiveType.Capsule, back, new Vector3(0, -0.14f, 0), new Vector3(0.24f, 0.16f, 0.24f), main), main);
                legs.Add(back);
            }
            float ty = lizard ? 0.36f : 0.52f;
            Paint(Art.Prim(PrimitiveType.Sphere, body, new Vector3(0, ty, -0.62f), Vector3.one * 0.42f, main), main);
            Paint(Art.Prim(PrimitiveType.Sphere, body, new Vector3(0, ty + 0.06f, -0.95f), Vector3.one * 0.3f, main), main);
            Paint(Art.Prim(PrimitiveType.Sphere, body, new Vector3(0, ty + 0.14f, -1.2f), Vector3.one * 0.2f, main), main);
            Art.Prim(PrimitiveType.Cube, body, new Vector3(0, ty + 0.2f, -1.36f), Vector3.one * 0.16f, belly, new Vector3(45, 0, 0));
            for (int i = 0; i < 3; i++)
                Art.Prim(PrimitiveType.Cube, body, new Vector3(0, h + (lizard ? 0.22f : 0.38f) - i * 0.04f, 0.2f - i * 0.28f), Vector3.one * 0.14f, wing, new Vector3(45, 0, 0));
            if (!lizard)
            {
                wingL = Art.Empty("WingL", body, new Vector3(-0.38f, 0.98f, -0.05f)).transform;
                wingR = Art.Empty("WingR", body, new Vector3(0.38f, 0.98f, -0.05f)).transform;
                Paint(Art.Prim(PrimitiveType.Cube, wingL, new Vector3(-0.42f, 0, 0), new Vector3(0.85f, 0.05f, 0.52f), wing, new Vector3(0, 0, 0)), wing);
                Paint(Art.Prim(PrimitiveType.Cube, wingR, new Vector3(0.42f, 0, 0), new Vector3(0.85f, 0.05f, 0.52f), wing), wing);
                Art.Prim(PrimitiveType.Cube, wingL, new Vector3(-0.42f, 0.03f, 0.22f), new Vector3(0.9f, 0.07f, 0.07f), main * 0.8f);
                Art.Prim(PrimitiveType.Cube, wingR, new Vector3(0.42f, 0.03f, 0.22f), new Vector3(0.9f, 0.07f, 0.07f), main * 0.8f);
            }

            hpBar = Art.Empty("Hp", transform, new Vector3(0, (lizard ? 1.15f : 1.75f) * baseScale + 0.2f, 0));
            var bg = Art.Prim(PrimitiveType.Quad, hpBar.transform, Vector3.zero, new Vector3(0.9f, 0.13f, 1f), Color.black, default, false);
            bg.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#2B1B17"));
            hpFill = Art.Prim(PrimitiveType.Quad, hpBar.transform, new Vector3(0, 0, -0.01f), new Vector3(0.84f, 0.08f, 1f), Color.red, default, false).transform;
            hpFill.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Wave ? Art.Hex("#FF5252") : Art.Hex("#FFB300"));
            hpBar.SetActive(false);
        }

        private void Paint(GameObject g, Color c)
        {
            var r = g.GetComponent<MeshRenderer>();
            paint.Add((r, r.sharedMaterial));
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void Hit(int damage, Vector3 from)
        {
            if (Dead) return;
            Hp = Mathf.Max(0, Hp - damage);
            flashTimer = 0.08f;
            foreach (var p in paint) p.r.sharedMaterial = Art.Unlit(Color.white);
            Vector3 dir = transform.position - from;
            dir.y = 0f;
            knock = dir.normalized * 2.5f;
            stunTimer = 0.15f;
            Tween.Pop(model, 0.22f, 0.18f, Vector3.one * baseScale);
            hpBar.SetActive(true);
            hpFill.localScale = new Vector3(0.84f * Hp / MaxHp, 0.08f, 1f);
            hpFill.localPosition = new Vector3(-0.42f * (1f - (float)Hp / MaxHp), 0, -0.01f);
            Sfx.Play(Sfx.Hit, 0.45f, Random.Range(0.9f, 1.15f));
            Art.Burst(transform.position + Vector3.up * 0.7f, Color.white, 5, 0.18f, 3f, 0.3f, 0.5f);
            if (Hp == 0) Die();
        }

        private void Die()
        {
            LooseItem.Drop(ItemType.Meat, transform.position, drops);
            Art.Burst(transform.position + Vector3.up * 0.5f, Art.Hex("#FFF3E0"), 14, 0.45f, 3f, 0.6f, 0.2f);
            Died?.Invoke(this);
            enabled = false;
            All.Remove(this);
            hpBar.SetActive(false);
            Tween.ScaleOut(model, 0.25f, () => Destroy(gameObject));
        }

        private void Update()
        {
            if (Dead || Game.I == null) return;
            float dt = Time.deltaTime;
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f) foreach (var p in paint) p.r.sharedMaterial = p.m;
            }
            if (hpBar.activeSelf) hpBar.transform.rotation = Game.I.Cam.transform.rotation;
            knock = Vector3.MoveTowards(knock, Vector3.zero, dt * 12f);
            transform.position += knock * dt;
            if (stunTimer > 0f) { stunTimer -= dt; Animate(dt, 0f); return; }

            Vector3 move = Wave ? WaveBrain(dt) : ForestBrain(dt);
            moving = Mathf.MoveTowards(moving, move.sqrMagnitude > 0.0001f ? 1f : 0f, dt * 5f);
            if (move.sqrMagnitude > 0.0001f)
            {
                transform.position += move * dt;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), dt * 8f);
            }
            Vector3 clamped = transform.position;
            clamped.y = 0f;
            clamped.x = Mathf.Clamp(clamped.x, -11f, 11f);
            transform.position = clamped;
            Animate(dt, moving);
        }

        private Vector3 ForestBrain(float dt)
        {
            Vector3 player = Game.I.Player.transform.position;
            Vector3 toPlayer = player - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (Kind == DragonKind.Lizard && dist < 3.2f)
            {
                Vector3 away = -toPlayer.normalized;
                if (transform.position.z < 11f) away.z = Mathf.Abs(away.z) + 0.3f;
                return away.normalized * speed * 0.85f;
            }
            if (Kind != DragonKind.Lizard && dist < 4f)
            {
                attackTimer -= dt;
                if (dist > 1.2f) return toPlayer.normalized * speed;
                if (attackTimer <= 0f)
                {
                    attackTimer = 1.4f;
                    Game.I.Player.Bump(transform.position);
                    Tween.Pop(model, 0.3f, 0.2f, Vector3.one * baseScale);
                }
                return Vector3.zero;
            }
            wanderTimer -= dt;
            Vector3 d = wanderTarget - transform.position;
            d.y = 0f;
            if (wanderTimer <= 0f || d.magnitude < 0.3f)
            {
                wanderTimer = Random.Range(2f, 5f);
                wanderTarget = World.RandomForestPoint();
                return Vector3.zero;
            }
            return d.normalized * speed * 0.45f;
        }

        private Vector3 WaveBrain(float dt)
        {
            Vector3 pos = transform.position;
            Gate gate = Game.I.Gate;
            bool walled = gate != null && gate.Built;
            if (walled && pos.z > World.WallZ)
            {
                Vector3 front = new Vector3(0f, 0f, World.WallZ + 1.2f);
                if (gate.Alive)
                {
                    Vector3 to = front - pos;
                    to.y = 0f;
                    if (to.magnitude > 0.6f) return to.normalized * speed;
                    attackTimer -= dt;
                    if (attackTimer <= 0f)
                    {
                        attackTimer = 1.2f;
                        gate.Damage(Kind == DragonKind.FireDrake ? 12 : 5);
                        Tween.Pop(model, 0.3f, 0.2f, Vector3.one * baseScale);
                    }
                    return Vector3.zero;
                }
                Vector3 through = new Vector3(0f, 0f, World.WallZ - 1.5f) - pos;
                through.y = 0f;
                if (Mathf.Abs(pos.x) > 0.8f && pos.z > World.WallZ + 0.3f)
                    return (front - pos).normalized * speed;
                return through.normalized * speed;
            }
            if (burnTarget == null || !burnTarget.Active || burnTarget.Burning) burnTarget = PickTarget(pos);
            if (burnTarget == null) return (new Vector3(0, 0, -6f) - pos).normalized * speed * 0.3f;
            Vector3 dir = burnTarget.Position - pos;
            dir.y = 0f;
            if (dir.magnitude > 2.0f) return dir.normalized * speed;
            attackTimer -= dt;
            if (attackTimer <= 0f)
            {
                attackTimer = 1.5f;
                burnTarget.Burn(Balance.BurnSeconds);
                Art.Burst(burnTarget.Position + Vector3.up, Art.Hex("#FF7043"), 18, 0.5f, 3f, 0.7f, -0.3f);
                Sfx.Play(Sfx.Roar, 0.5f, Kind == DragonKind.FireDrake ? 0.7f : 1.1f);
                burnTarget = null;
            }
            return Vector3.zero;
        }

        private static IBurnable PickTarget(Vector3 pos)
        {
            IBurnable best = null;
            float bestD = float.MaxValue;
            foreach (var t in Grill.Targets)
            {
                if (!t.Active || t.Burning) continue;
                float d = (t.Position - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = t; }
            }
            return best;
        }

        private void Animate(float dt, float walk)
        {
            float t = Time.time * (6f + walk * 6f) + seed;
            body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(t)) * 0.08f * (0.4f + walk);
            for (int i = 0; i < legs.Count; i++)
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(t + i * Mathf.PI) * 35f * walk, 0, 0);
            if (wingL != null)
            {
                float flap = Mathf.Sin(Time.time * 14f + seed) * (Wave ? 35f : 18f);
                wingL.localRotation = Quaternion.Euler(0, 0, -15f + flap);
                wingR.localRotation = Quaternion.Euler(0, 0, 15f - flap);
            }
        }
    }
}
