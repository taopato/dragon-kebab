using UnityEngine;
using UnityEngine.AI;

namespace DragonKebab
{
    // Auto-attacks the nearest dragon in range (player, soldiers).
    public sealed class Fighter : MonoBehaviour
    {
        public int Damage = 1;
        public float Interval = 0.4f, Range = 2f;
        public Rig Rig;
        public bool WaveOnly;
        public System.Predicate<Dragon> TargetFilter;
        public System.Func<Dragon> Preferred;   // hit this one first when it is in reach
        public bool IsPlayer;
        public int Tier = -1;   // weapon tier; -1 = never blocked (soldiers)
        public Dragon Current { get; private set; }
        private float cooldown;

        private void Update()
        {
            cooldown -= Time.deltaTime;
            // The player finishes the dragon already being hit; hopping between a herd's nearest ones killed none.
            Dragon preferred = Preferred != null ? Preferred() : IsPlayer ? Current : null;
            Current = preferred != null && !preferred.Dead && InReach(transform.position, preferred, Range)
                ? preferred
                : Nearest(transform.position, Range, WaveOnly, filter: TargetFilter, body: true);
            if (Current == null || cooldown > 0f) return;
            cooldown = Interval;
            Rig?.Swing(IsPlayer ? 2.0f : 1.5f);
            Dragon target = Current;
            bool crit = IsPlayer && Random.value < Balance.CritChance;
            int dmg = crit ? Damage * 2 : Damage;
            Tween.Delay(0.1f, () =>
            {
                if (!isActiveAndEnabled || target == null || target.Dead) return;
                target.Hit(dmg, transform.position, IsPlayer ? Tier : -1, crit);
                if (IsPlayer) Sfx.Play(Sfx.Whoosh, 0.25f, 1.4f + Random.value * 0.3f);
            });
        }

        // Range is measured to the dragon's body, not its centre: big dragons can be hit from further away.
        public static float BodyRadius(Dragon d) => d.Size * Balance.DragonBodyRadius;

        public static bool InReach(Vector3 p, Dragon d, float range)
        {
            Vector3 v = d.transform.position - p;
            v.y = 0f;
            float reach = range + BodyRadius(d);
            return v.sqrMagnitude <= reach * reach;
        }

        public static Dragon Nearest(Vector3 p, float range, bool waveOnly = false, bool forestOnly = false, System.Predicate<Dragon> filter = null, bool body = false)
        {
            Dragon best = null;
            float bestGap = range;
            foreach (var d in Dragon.All)
            {
                if (d.Dead || (waveOnly && !d.Wave) || (forestOnly && d.Wave) || (filter != null && !filter(d))) continue;
                Vector3 v = d.transform.position - p;
                v.y = 0f;
                // Gap to the centre, or to the body surface when body is set (the closest body wins).
                float gap = v.magnitude - (body ? BodyRadius(d) : 0f);
                if (gap <= bestGap) { bestGap = gap; best = d; }
            }
            return best;
        }
    }

    // Archer tower that shoots arrows at any dragon in range.
    public sealed class Tower : MonoBehaviour
    {
        public static int Damage = Balance.TowerDamage;
        public static float Rate = 1f;   // crew upgrade: archer fire rate
        private float cooldown;
        private Transform archer;
        private Vector3 muzzle;

        public static Tower Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("Tower", parent, pos);
            var t = root.AddComponent<Tower>();
            VillageNavigation.Block(root.transform, Balance.TowerFootprint, Balance.TowerFootprint);
            Art.Model("Kenney/Castle/towerSquareBase", root.transform, Vector3.zero, 2.0f, 0f, true);
            var mid = Art.Model("Kenney/Castle/towerSquareMid", root.transform, Vector3.zero, 2.0f, 0f, true);
            float baseH = Art.Bounds(root.transform.GetChild(0).gameObject).size.y;
            mid.transform.localPosition = new Vector3(0, baseH, 0);
            float top = baseH + Art.Bounds(mid).size.y;
            t.archer = Art.Model("Kenney/Castle/knightBlue", root.transform, new Vector3(0, top, 0), 1.2f, 180f).transform;
            var flag = Art.Model("Kenney/Castle/flagBlue", root.transform, new Vector3(0.75f, top, 0.75f), 1.4f);
            t.muzzle = new Vector3(0, top + 0.8f, 0);
            Art.Decal(root.transform, Vector3.zero, 3.4f, Sprites.Ring, new Color(1f, 0.3f, 0.3f, 0.08f), Art.DecalArea).transform.localScale = new Vector3(Balance.TowerRange * 2f, Balance.TowerRange * 2f, 1f);
            return t;
        }

        private void Update()
        {
            cooldown -= Time.deltaTime;
            Dragon target = Fighter.Nearest(transform.position, Balance.TowerRange, waveOnly: true, filter: d => d.Flying)
                ?? Fighter.Nearest(transform.position, Balance.TowerRange);
            if (target == null) return;
            Vector3 look = target.transform.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) archer.rotation = Quaternion.Slerp(archer.rotation, Quaternion.LookRotation(-look), Time.deltaTime * 10f);
            if (cooldown > 0f) return;
            cooldown = Balance.TowerInterval / Rate;
            Arrow.Fire(transform.TransformPoint(muzzle), target, Damage);
            Tween.Pop(archer, 0.15f, 0.15f, archer.localScale);
        }
    }

    public sealed class Arrow : MonoBehaviour
    {
        private Dragon target;
        private Vector3 from, lastTarget;
        private float t, duration;
        private int damage;

        public static void Fire(Vector3 from, Dragon target, int damage)
        {
            var g = new GameObject("Arrow");
            Art.Prim(PrimitiveType.Cube, g.transform, Vector3.zero, new Vector3(0.05f, 0.05f, 0.7f), Art.Hex("#8D6E63"), default, false);
            Art.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0, 0.38f), new Vector3(0.1f, 0.1f, 0.12f), Art.Hex("#B0BEC5"), new Vector3(45, 45, 0), false);
            Art.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0, -0.32f), new Vector3(0.16f, 0.02f, 0.14f), Color.white, default, false);
            var a = g.AddComponent<Arrow>();
            a.from = from;
            a.target = target;
            a.damage = damage;
            a.lastTarget = target.transform.position + Vector3.up * 0.6f;
            a.duration = Mathf.Clamp(Vector3.Distance(from, a.lastTarget) / 18f, 0.15f, 0.5f);
            g.transform.position = from;
            Sfx.PlayAt(from, Sfx.BowShot, 0.55f, Random.Range(0.92f, 1.1f));
        }

        private void Update()
        {
            if (target != null && !target.Dead) lastTarget = target.transform.position + Vector3.up * 0.6f;
            t += Time.deltaTime / duration;
            Vector3 p = Vector3.Lerp(from, lastTarget, t) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 1.2f;
            Vector3 dir = p - transform.position;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
            transform.position = p;
            if (t < 1f) return;
            if (target != null && !target.Dead)
            {
                Sfx.PlayAt(transform.position, Sfx.ArrowHit, 0.6f, Random.Range(0.9f, 1.12f));
                target.Hit(damage, from, silent: true);
            }
            Destroy(gameObject);
        }
    }

    // Wooden gate in the wall; wave dragons must break it before entering.
    public sealed class Gate : MonoBehaviour
    {
        public bool Built;
        public int Hp;
        private static readonly Vector3 GateScale = new Vector3(1f, 0.7f, 1f);
        public bool Alive => Built && Hp > 0;
        private GameObject visual;
        private BoxCollider barrier;
        private NavMeshObstacle obstacle;
        public bool Closed => barrier != null && barrier.enabled;
        private Transform hpFill;
        private GameObject hpBar;

        public static Gate Create(Transform parent, Vector3 pos)
        {
            var g = Art.Empty("Gate", parent, pos).AddComponent<Gate>();
            g.visual = Art.Model("Kenney/Castle/gate", g.transform, Vector3.zero, 3.2f, 90f, true);
            g.visual.transform.localScale = GateScale;
            g.visual.SetActive(false);
            g.barrier = VillageNavigation.Block(g.transform, Balance.GateFootprint.x, Balance.GateFootprint.y);
            g.barrier.enabled = false;
            g.obstacle = g.gameObject.AddComponent<NavMeshObstacle>();
            g.obstacle.shape = NavMeshObstacleShape.Box;
            g.obstacle.center = g.barrier.center;
            g.obstacle.size = g.barrier.size;
            g.obstacle.carving = true;
            g.obstacle.carveOnlyStationary = false;
            g.obstacle.enabled = false;
            g.hpBar = Art.Empty("Hp", g.transform, new Vector3(0, 2.8f, 0));
            Art.Prim(PrimitiveType.Quad, g.hpBar.transform, Vector3.zero, new Vector3(2f, 0.2f, 1f), Color.black, default, false)
                .GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#2B1B17"));
            g.hpFill = Art.Prim(PrimitiveType.Quad, g.hpBar.transform, new Vector3(0, 0, -0.01f), new Vector3(1.9f, 0.13f, 1f), Color.green, default, false).transform;
            g.hpFill.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#66BB6A"));
            g.hpBar.SetActive(false);
            return g;
        }

        public void Build()
        {
            Built = true;
            Hp = Balance.GateHealth;
            SetClosed(Game.I.Waves.Active);
            UpdateBar();
        }

        public void SetClosed(bool closed)
        {
            bool blocking = closed && Alive;
            if (blocking && !barrier.enabled)
            {
                var player = Game.I.Player;
                Vector3 relative = player.transform.position - transform.position;
                if (Mathf.Abs(relative.x) <= barrier.size.x * 0.5f + Balance.NavigationActorRadius
                    && Mathf.Abs(relative.z) < Balance.GateClearance)
                {
                    float side = relative.z > 0f ? 1f : -1f;
                    player.Warp(new Vector3(player.transform.position.x, 0f, transform.position.z + side * Balance.GateClearance));
                }
            }
            barrier.enabled = blocking;
            obstacle.enabled = blocking;
            visual.SetActive(blocking);
        }

        public void Repair()
        {
            if (!Built) return;
            Hp = Balance.GateHealth;
            SetClosed(false);
            UpdateBar();
        }

        public void Damage(int amount)
        {
            if (!Alive) return;
            Hp = Mathf.Max(0, Hp - amount);
            Tween.Pop(visual.transform, 0.08f, 0.15f, GateScale);
            Sfx.PlayAt(transform.position, Sfx.Hit, 0.5f, 0.6f);
            Art.Burst(transform.position + Vector3.up * 1.5f, Art.Hex("#A1887F"), 6, 0.3f, 3f, 0.5f, 1f);
            UpdateBar();
            if (Hp == 0)
            {
                Art.Burst(transform.position + Vector3.up, Art.Hex("#8D6E63"), 30, 0.5f, 5f, 0.9f, 1.5f);
                SetClosed(false);
                Game.I.Hud.Toast(Loc.T("gate.broken"));
            }
        }

        private void UpdateBar()
        {
            hpBar.SetActive(Built && Hp > 0 && Hp < Balance.GateHealth);
            hpFill.localScale = new Vector3(1.9f * Hp / Balance.GateHealth, 0.13f, 1f);
            hpFill.localPosition = new Vector3(-0.95f * (1f - (float)Hp / Balance.GateHealth), 0, -0.01f);
        }

        private void Update()
        {
            if (hpBar.activeSelf) hpBar.transform.rotation = Game.I.Cam.transform.rotation;
        }
    }
}
