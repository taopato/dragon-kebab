using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum DragonKind { Lizard, Whelp, Brute, FireDrake, Elder }

    // Animated dragons (Quaternius CC0 models). Forest dragons wander and are hunted; wave dragons march on the village.
    // Tier: the weapon tier needed to hurt it in the forest.
    public sealed class Dragon : MonoBehaviour
    {
        public static readonly List<Dragon> All = new List<Dragon>();

        public DragonKind Kind;
        public bool Wave;
        public int Hp, MaxHp, Tier;
        public bool Dead => Hp <= 0;
        public bool Flying => flying;
        public System.Action<Dragon> Died;
        public float Size;

        private float speed;
        private int drops, bite;
        private bool flying;
        private Puppet puppet;
        private Transform hover;
        private Vector3 wanderTarget;
        private float wanderTimer, attackTimer, flashTimer, stunTimer, lockedHintAt;
        private IBurnable burnTarget;
        private GameObject hpBar;
        private Transform hpFill;
        private Vector3 knock;
        private float seed;
        private string walkState, runState, attackState;
        private Color bodyColor;

        private static int combo;
        private static float comboUntil;

        private struct Spec
        {
            public string Model; public float Height; public int Hp, Tier, Drops, Bite; public float Speed; public bool Flying;
            public Dictionary<string, Color> Paint; public Color Body;
        }

        private static Spec SpecOf(DragonKind k)
        {
            switch (k)
            {
                case DragonKind.Lizard:
                    return new Spec { Model = "Velociraptor", Height = 1.05f, Hp = 3, Tier = 0, Drops = 2, Bite = 0, Speed = 2.4f, Body = Art.Hex("#2F8FE8"), Paint = new Dictionary<string, Color>
                        // Bright blue so the little raptors stand out from the green forest.
                        { { "Brown", Art.Hex("#2F8FE8") }, { "LightBrown", Art.Hex("#CDEBFF") }, { "Black", Art.Hex("#1B2A4A") } } };
                case DragonKind.Whelp:
                    return new Spec { Model = "Dragon", Height = 1.35f, Hp = 10, Tier = 1, Drops = 3, Bite = 9, Speed = 2.5f, Flying = true, Body = Art.Hex("#E2553A"), Paint = new Dictionary<string, Color>
                        { { "Main", Art.Hex("#E2553A") }, { "Belly", Art.Hex("#FFD36B") }, { "Wings", Art.Hex("#8E2A1E") }, { "Claws", Art.Hex("#3B2A22") }, { "Eyes", Art.Hex("#141414") } } };
                case DragonKind.Brute:
                    return new Spec { Model = "Trex", Height = 2.3f, Hp = 36, Tier = 2, Drops = 7, Bite = 18, Speed = 2.1f, Body = Art.Hex("#8C6239"), Paint = new Dictionary<string, Color>
                        { { "Green", Art.Hex("#8C6239") }, { "LightGreen", Art.Hex("#B98A56") }, { "LightYellow", Art.Hex("#F3DDA6") }, { "Red", Art.Hex("#C0392B") }, { "Black", Art.Hex("#1E1E1E") } } };
                case DragonKind.FireDrake:
                    return new Spec { Model = "Dragon", Height = 2.1f, Hp = 40, Tier = 2, Drops = 4, Bite = 15, Speed = 2.0f, Flying = true, Body = Art.Hex("#7E57C2"), Paint = new Dictionary<string, Color>
                        { { "Main", Art.Hex("#7E57C2") }, { "Belly", Art.Hex("#D9C2FF") }, { "Wings", Art.Hex("#3E2A80") }, { "Claws", Art.Hex("#2A2140") }, { "Eyes", Art.Hex("#141414") } } };
                default:
                    return new Spec { Model = "Dragon", Height = 3.2f, Hp = 160, Tier = 3, Drops = 12, Bite = 25, Speed = 1.7f, Flying = true, Body = Art.Hex("#F2B632"), Paint = new Dictionary<string, Color>
                        { { "Main", Art.Hex("#F2B632") }, { "Belly", Art.Hex("#FFF1BD") }, { "Wings", Art.Hex("#B5651D") }, { "Claws", Art.Hex("#5A3A12") }, { "Eyes", Art.Hex("#141414") } } };
            }
        }

        public static string NameOf(DragonKind k) => Loc.T("d." + k);

        public static Dragon Spawn(DragonKind kind, Vector3 pos, bool wave)
        {
            var g = new GameObject(kind.ToString());
            g.transform.position = pos;
            var d = g.AddComponent<Dragon>();
            d.Kind = kind;
            d.Wave = wave;
            d.seed = Random.Range(0f, 100f);
            var s = SpecOf(kind);
            if (Regions.PlayingIndex > 0)
            {
                var profile = RegionProfile.Current;
                Color regional = Art.Hex(profile.Dye);
                foreach (string key in new List<string>(s.Paint.Keys))
                    if (key != "Eyes" && key != "Black")
                        s.Paint[key] = Color.Lerp(s.Paint[key], regional, kind == DragonKind.Elder ? 0.25f : 0.62f);
                s.Body = Color.Lerp(s.Body, regional, 0.62f);
                s.Height *= profile.BeastScale;
                if (kind == DragonKind.Lizard && RegionProfile.Theme == RegionTheme.Desert)
                {
                    s.Model = "Trex";
                    s.Paint["Green"] = Art.Hex("#D0A365");
                    s.Paint["LightGreen"] = Art.Hex("#E8CA8B");
                }
            }
            d.MaxHp = d.Hp = s.Hp;
            d.Tier = s.Tier;
            d.speed = s.Speed;
            d.drops = s.Drops;
            d.bite = s.Bite;
            d.flying = s.Flying;
            d.Size = s.Height;
            d.bodyColor = s.Body;
            d.Build(s);
            if (!d.flying) { d.groundWalker = g.AddComponent<Walker>(); d.groundWalker.AvoidOthers = true; }
            d.wanderTarget = pos;
            Tween.ScaleIn(d.hover, Vector3.one, 0.4f);
            return d;
        }

        public void SetRaidSpeed(float multiplier) => speed *= multiplier;

        private Walker groundWalker;
        private Vector3 movementTarget;

        private Vector3 Toward(Vector3 target, float movementSpeed)
        {
            movementTarget = target;
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            return direction.normalized * movementSpeed;
        }

        private void Build(Spec s)
        {
            Art.Decal(transform, Vector3.zero, s.Height * (flying ? 1.1f : 1.25f), Sprites.SoftShadow, new Color(1, 1, 1, 0.9f));
            hover = Art.Empty("Hover", transform).transform;
            puppet = Puppet.Create(hover, s.Model, s.Height);
            puppet.Paint(s.Paint);
            if (flying) { walkState = runState = "Flying"; attackState = "Attack"; hover.localPosition = Vector3.up * s.Height * 0.25f; }
            else { walkState = "Walk"; runState = "Run"; attackState = "Attack"; }
            puppet.Loop(flying ? "Flying" : "Idle");

            float top = s.Height * (flying ? 1.25f : 1.05f) + 0.3f;
            hpBar = Art.Empty("Hp", transform, new Vector3(0, top, 0));
            float w = BarWidth;
            var bg = Art.Prim(PrimitiveType.Quad, hpBar.transform, Vector3.zero, new Vector3(w + 0.06f, 0.16f, 1f), Color.black, default, false);
            bg.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#2B1B17"));
            hpFill = Art.Prim(PrimitiveType.Quad, hpBar.transform, new Vector3(0, 0, -0.01f), new Vector3(w, 0.1f, 1f), Color.red, default, false).transform;
            hpFill.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Wave ? Art.Hex("#FF5252") : Art.Hex("#FFB300"));
            hpBar.SetActive(Kind == DragonKind.Elder);
        }

        private float BarWidth => Mathf.Clamp(Size * 0.7f, 0.9f, 2.2f);

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public bool CanBeHurtBy(int weaponTier) => Wave || weaponTier >= Tier;

        // weaponTier < 0: towers and soldiers (never blocked).
        public void Hit(int damage, Vector3 from, int weaponTier = -1, bool crit = false, bool silent = false)
        {
            if (Dead) return;
            Vector3 head = transform.position + Vector3.up * Size * 0.8f;
            if (weaponTier >= 0 && !CanBeHurtBy(weaponTier))
            {
                // Too tough for this weapon: sparks and a hint.
                Art.Burst(head, Art.Hex("#CFD8DC"), 8, 0.12f, 4f, 0.25f, 0.5f);
                Sfx.PlayAt(transform.position, Sfx.Hit, 0.4f, 1.8f);
                Tween.Pop(hover, 0.06f, 0.12f, Vector3.one);
                if (Time.time > lockedHintAt)
                {
                    lockedHintAt = Time.time + 1.2f;
                    Game.I.Hud.Float(head + Vector3.up * 0.4f, Loc.F("need.weapon", Loc.T("w" + Tier)), Art.Hex("#ECEFF1"), 0.8f);
                }
                return;
            }
            if (weaponTier >= 0 && Wave && weaponTier < Tier) damage = Mathf.Max(1, damage / 2);
            Hp = Mathf.Max(0, Hp - damage);
            bool byPlayer = weaponTier >= 0;
            if (byPlayer || Hp == 0) { flashTimer = 0.07f; puppet.Flash(true, Color.white); }
            Vector3 dir = transform.position - from;
            dir.y = 0f;
            float heavy = Kind == DragonKind.Elder ? 0.25f : Kind == DragonKind.Brute || Kind == DragonKind.FireDrake ? 0.5f : 1f;
            knock = dir.normalized * (crit ? 5f : byPlayer ? 3f : 1.2f) * heavy;
            stunTimer = (byPlayer ? 0.14f : 0.05f) * heavy;
            Tween.Pop(hover, crit ? 0.32f : byPlayer ? 0.2f : 0.08f, 0.18f, Vector3.one);
            if (Hp > 0 && byPlayer) puppet.Shot(puppet.Has("Hit") ? "Hit" : attackState, 2.2f);
            hpBar.SetActive(true);
            SetBar();
            if (!silent) Sfx.PlayAt(transform.position, Sfx.Hit, crit ? 0.7f : 0.5f, Random.Range(0.9f, 1.15f) * (crit ? 0.8f : 1f));
            Art.Burst(head, Color.white, crit ? 12 : 6, 0.16f, 4.5f, 0.28f, 0.5f);
            Art.Burst(head, bodyColor, crit ? 8 : 4, 0.2f, 3.5f, 0.45f, 2f);
            if (weaponTier >= 0)
            {
                Game.I.Hud.Float(head, crit ? damage + "!" : damage.ToString(Loc.Culture), crit ? Art.Hex("#FF5252") : Art.Hex("#FFE082"), crit ? 1.35f : 0.95f);
                if (crit) { Game.I.Hud.Float(head + Vector3.up * 0.55f, Loc.T("crit"), Art.Hex("#FF8A65"), 0.7f); Juice.Shake(0.18f, 0.15f); Juice.HitStop(0.05f); }
                else Juice.Shake(0.07f, 0.08f);
                Haptics.Light();
            }
            if (Hp == 0) Die(weaponTier >= 0);
        }

        private void SetBar()
        {
            float w = BarWidth;
            float k = (float)Hp / MaxHp;
            hpFill.localScale = new Vector3(w * k, 0.1f, 1f);
            hpFill.localPosition = new Vector3(-w * 0.5f * (1f - k), 0, -0.01f);
        }

        private void Die(bool byPlayer)
        {
            Died?.Invoke(this);
            if (groundWalker != null) groundWalker.enabled = false;
            enabled = false;
            All.Remove(this);
            hpBar.SetActive(false);
            puppet.Flash(false, Color.white);
            puppet.Final("Death", 1.4f);
            bool big = Kind == DragonKind.Elder || Kind == DragonKind.Brute || Kind == DragonKind.FireDrake;
            Juice.HitStop(Kind == DragonKind.Elder ? 0.35f : big ? 0.12f : 0.06f, Kind == DragonKind.Elder ? 0.15f : 0.04f);
            Juice.Shake(Kind == DragonKind.Elder ? 0.6f : big ? 0.35f : 0.2f, big ? 0.35f : 0.2f);
            Sfx.PlayAt(transform.position, Sfx.Roar, 0.55f, Kind == DragonKind.Lizard ? 1.6f : big ? 0.65f : 1.1f);
            Vector3 c = transform.position + Vector3.up * Size * 0.5f;
            Art.Burst(c, Art.Hex("#FFF3E0"), 18, 0.35f, 5f, 0.5f, 0.6f);
            Art.Burst(c, Art.Hex("#FFD54F"), 14, 0.22f, 7f, 0.6f, 2.5f);
            if (byPlayer)
            {
                Game.I.RecordKill();
                if (Time.time < comboUntil) combo++; else combo = 1;
                comboUntil = Time.time + 2.5f;
                if (combo >= 2) Game.I.Hud.Float(c + Vector3.up * 1.2f, Loc.F("combo", combo), Art.Hex("#FFCA28"), 1.1f);
            }
            if (Kind == DragonKind.Elder) Game.I.Hud.Banner(Loc.T("boss.down"), Art.Hex("#F9A825"));
            Vector3 at = transform.position;
            int n = drops;
            Tween.Delay(0.3f, () =>
            {
                LooseItem.Drop(ItemType.Meat, at, n);
                Game.I.RecordHarvest(n);
                Art.Burst(at + Vector3.up * 0.4f, Art.Hex("#BCAAA4"), 10, 0.6f, 1.5f, 0.8f, -0.2f);
                Sfx.PlayAt(at, Sfx.Pick, 0.5f, 0.7f);
            });
            Tween.Delay(1.1f, () =>
            {
                if (this == null) return;
                Art.Burst(transform.position + Vector3.up * 0.5f, Art.Hex("#ECEFF1"), 16, 0.7f, 1.2f, 0.9f, -0.3f);
                Tween.ScaleOut(hover, 0.25f, () => Destroy(gameObject));
            });
        }

        private void Update()
        {
            if (Dead || Game.I == null) return;
            float dt = Time.deltaTime;
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f) puppet.Flash(false, Color.white);
            }
            if (hpBar.activeSelf) hpBar.transform.rotation = Game.I.Cam.transform.rotation;
            if (flying) hover.localPosition = Vector3.up * (Size * 0.25f + Mathf.Sin(Time.time * 2.2f + seed) * 0.08f);
            knock = Vector3.MoveTowards(knock, Vector3.zero, dt * 14f);
            if (flying) transform.position += knock * dt;
            else groundWalker.Nudge(knock * dt);
            if (stunTimer > 0f)
            {
                stunTimer -= dt;
                if (groundWalker != null) groundWalker.Halt();
                return;
            }

            Vector3 move = Wave ? WaveBrain(dt) : ForestBrain(dt);
            float mag = move.magnitude;
            if (mag > 0.01f)
            {
                if (flying)
                {
                    transform.position += move * dt;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), dt * 8f);
                }
                else
                {
                    groundWalker.Speed = mag;
                    groundWalker.GoTo(movementTarget);
                }
                if (!puppet.InShot) puppet.Loop(mag > speed * 0.7f ? runState : walkState, flying ? 1f : Mathf.Clamp(mag / speed * 1.2f, 0.6f, 1.4f));
            }
            else
            {
                if (groundWalker != null) groundWalker.Halt();
                puppet.Loop(flying ? "Flying" : "Idle");
            }
            if (!flying) return;
            Vector3 clamped = transform.position;
            clamped.y = 0f;
            clamped.x = Mathf.Clamp(clamped.x, -11f, 11f);
            clamped.z = Mathf.Min(clamped.z, World.MaxZ);
            transform.position = clamped;
        }

        private bool InOwnArea(Vector3 p) => Kind == DragonKind.Brute ? p.z > World.DeepMinZ : p.z < World.ForestMaxZ + 0.5f;

        private Vector3 ForestBrain(float dt)
        {
            var player = Game.I.Player;
            var soldier = SoldierThreat();
            Vector3 toTarget = player.transform.position - transform.position;
            toTarget.y = 0f;
            float dist = player.Fainted ? float.PositiveInfinity : toTarget.magnitude;
            if (soldier != null)
            {
                Vector3 toSoldier = soldier.transform.position - transform.position;
                toSoldier.y = 0f;
                if (toSoldier.magnitude < dist)
                {
                    toTarget = toSoldier;
                    dist = toSoldier.magnitude;
                }
                else soldier = null;
            }
            if (Kind == DragonKind.Lizard && dist < 3.2f)
            {
                Vector3 away = -toTarget.normalized;
                if (transform.position.z < World.ForestMinZ + 1f) away.z = Mathf.Abs(away.z) + 0.3f;
                Vector3 escape = transform.position + away.normalized * Balance.NavigationEscapeDistance;
                escape.x = Mathf.Clamp(escape.x, World.MinX, World.MaxX);
                escape.z = Mathf.Clamp(escape.z, World.ForestMinZ, World.ForestMaxZ);
                return Toward(escape, speed * 0.85f);
            }
            float aggro = Kind == DragonKind.Brute ? 5.5f : 4.2f;
            Vector3 targetPosition = soldier != null ? soldier.transform.position : player.transform.position;
            if (bite > 0 && dist < aggro && targetPosition.z > World.WallZ - 0.5f)
            {
                float reach = 0.9f + Size * 0.3f;
                if (dist > reach) return Toward(targetPosition, speed * 1.1f);
                Bite(soldier, reach, dt);
                if (toTarget.sqrMagnitude > 0f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toTarget), dt * 10f);
                return Vector3.zero;
            }
            wanderTimer -= dt;
            Vector3 d = wanderTarget - transform.position;
            d.y = 0f;
            if (wanderTimer <= 0f || d.magnitude < 0.3f || !InOwnArea(wanderTarget))
            {
                wanderTimer = Random.Range(2f, 5f);
                wanderTarget = Kind == DragonKind.Brute ? World.RandomDeepPoint() : World.RandomForestPoint();
                return Vector3.zero;
            }
            return Toward(wanderTarget, speed * 0.45f);
        }

        private Soldier SoldierThreat()
        {
            Soldier nearest = null;
            float best = float.PositiveInfinity;
            foreach (var soldier in Soldier.All)
            {
                if (soldier.Fainted || !soldier.Hunts(this)) continue;
                float distance = (transform.position - soldier.transform.position).sqrSqr();
                if (distance >= best) continue;
                best = distance;
                nearest = soldier;
            }
            return nearest;
        }

        private void Bite(Soldier soldier, float reach, float dt)
        {
            attackTimer -= dt;
            if (attackTimer > 0f) return;
            attackTimer = Kind == DragonKind.Brute ? 1.7f : 1.4f;
            puppet.Shot(attackState, 1.4f);
            Vector3 from = transform.position;
            float range = reach + 0.8f;
            bool attackingPlayer = soldier == null;
            Tween.Delay(0.25f, () =>
            {
                if (this == null || Dead) return;
                if (attackingPlayer)
                {
                    var player = Game.I.Player;
                    if ((player.transform.position - from).sqrSqr() < range * range) player.Hurt(bite, from);
                }
                else if (soldier != null && (soldier.transform.position - from).sqrSqr() < range * range)
                    soldier.Hurt(bite);
            });
        }

        private Vector3 WaveBrain(float dt)
        {
            Vector3 pos = transform.position;
            Gate gate = Game.I.Gate;
            bool walled = gate != null && gate.Built;
            if (walled && pos.z > World.WallZ)
            {
                Vector3 front = new Vector3(0f, 0f, World.WallZ + 1.2f + Size * 0.2f);
                if (gate.Closed)
                {
                    Vector3 to = front - pos;
                    to.y = 0f;
                    if (to.magnitude > 0.6f) return Toward(front, speed);
                    attackTimer -= dt;
                    if (attackTimer <= 0f)
                    {
                        attackTimer = 1.2f;
                        puppet.Shot(attackState, 1.3f);
                        gate.Damage(Kind == DragonKind.Elder ? 25 : Kind == DragonKind.FireDrake ? 12 : 5);
                    }
                    return Vector3.zero;
                }
                if (Mathf.Abs(pos.x) > 0.8f && pos.z > World.WallZ + 0.3f)
                    return Toward(front, speed);
                return Toward(new Vector3(0f, 0f, World.WallZ - 1.5f), speed);
            }
            if (burnTarget == null || !burnTarget.Active || burnTarget.Burning) burnTarget = PickTarget(pos);
            if (burnTarget == null) return Toward(new Vector3(0, 0, -6f), speed * 0.3f);
            Vector3 dir = burnTarget.Position - pos;
            dir.y = 0f;
            if (dir.magnitude > 2.0f + Size * 0.3f) return Toward(burnTarget.Position, speed);
            attackTimer -= dt;
            if (attackTimer <= 0f)
            {
                attackTimer = 1.5f;
                puppet.Shot(puppet.Has("Attack2") ? "Attack2" : attackState, 1.2f);
                burnTarget.Burn(Balance.BurnSeconds);
                Art.Burst(burnTarget.Position + Vector3.up, Art.Hex("#FF7043"), 18, 0.5f, 3f, 0.7f, -0.3f);
                Sfx.PlayAt(transform.position, Sfx.Roar, 0.5f, Kind == DragonKind.Whelp ? 1.1f : 0.7f);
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
    }
}
