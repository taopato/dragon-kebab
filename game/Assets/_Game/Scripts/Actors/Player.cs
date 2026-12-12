using UnityEngine;
using UnityEngine.AI;

namespace DragonKebab
{
    // The kebab master: joystick movement, auto attack with the current weapon, carries a stack on the back,
    // has health (faints at zero and wakes up in the village).
    public sealed class Player : MonoBehaviour
    {
        public ItemStack Back;
        public Rig Rig;
        public Fighter Fighter;
        public Interactor Interactor;
        public Vector2? AutoInput;   // set by the dev autopilot

        public float Hp;
        public int MaxHp = Balance.PlayerHp;
        public int WeaponTier { get; private set; }
        public float SpeedMul = 1f;
        public bool Fainted { get; private set; }
        public bool Moving => velocity.sqrMagnitude > 0.3f;

        private NavMeshAgent agent;
        private MaterialPropertyBlock hatColor;
        private Transform backPivot, weapon, hpBar, hpFill;
        private Material hpMat;
        private Vector3 velocity;
        private float stunUntil, hurtAt = -10f, flashUntil;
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
            p.Rig = Rig.Character(g.transform, RegionProfile.Current.Chef, 1.7f, Hat.Chef);
            p.backPivot = Art.Empty("BackPivot", g.transform, new Vector3(0, 0.95f, -0.42f)).transform;
            p.Back = Art.Empty("Back", p.backPivot).AddComponent<ItemStack>();
            p.Back.Capacity = Balance.StartCapacity;
            p.Back.SeparateFoodTypes = true;
            p.Fighter = g.AddComponent<Fighter>();
            p.Fighter.Interval = Balance.PlayerAttackInterval;
            p.Fighter.Range = Balance.PlayerAttackRange;
            p.Fighter.Rig = p.Rig;
            p.Fighter.IsPlayer = true;
            p.Interactor = g.AddComponent<Interactor>();
            p.Interactor.Back = p.Back;
            p.Interactor.IsPlayer = true;
            p.Hp = p.MaxHp;
            p.SetWeapon(0, false);
            p.ApplyChefColor();
            p.BuildHpBar();
            return p;
        }

        public void Warp(Vector3 position)
        {
            if (agent == null) agent = VillageNavigation.Attach(gameObject);
            VillageNavigation.Place(agent, position);
        }

        public void ApplyChefColor()
        {
            int id = Game.I.Save.chefColor;
            Color color = Art.Hex(Balance.ChefDyes[id]);
            hatColor ??= new MaterialPropertyBlock();
            hatColor.SetColor("_BaseColor", color);
            hatColor.SetColor("_Color", color);
            foreach (var renderer in Rig.HatRoot.GetComponentsInChildren<Renderer>())
                renderer.SetPropertyBlock(hatColor);
        }

        private GameObject axe;
        private float axeUntil;

        // Woodcutting: the weapon makes way for a small axe for a moment.
        public void ShowAxe()
        {
            if (axe == null)
            {
                axe = Art.Empty("Axe", Rig.Hand);
                axe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var m = Art.Model("Weapons/Axe_Small", axe.transform, Vector3.zero, 0.6f);
                m.transform.localPosition = new Vector3(0, -0.12f, 0);
                Art.SetLayerShadows(axe, false);
            }
            axe.SetActive(true);
            if (weapon != null) weapon.gameObject.SetActive(false);
            axeUntil = Time.time + 0.7f;
        }

        public void SetWeapon(int tier, bool animate)
        {
            WeaponTier = Mathf.Clamp(tier, 0, Balance.WeaponModel.Length - 1);
            Fighter.Damage = Balance.WeaponDamage[WeaponTier];
            Fighter.Tier = WeaponTier;
            if (weapon != null) Destroy(weapon.gameObject);
            weapon = Art.Empty("Weapon", Rig.Hand).transform;
            weapon.localPosition = Vector3.zero;
            weapon.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var theme = Regions.Playing.Theme;
            if (theme == RegionTheme.Forest)
            {
                var m = Art.Model("Weapons/" + Balance.WeaponModel[WeaponTier], weapon, Vector3.zero, WeaponTier == 0 ? 0.55f : 0.85f);
                m.transform.localPosition = new Vector3(0, -0.12f, 0);
            }
            else RegionalArt.Weapon(weapon, WeaponTier, theme);
            Art.SetLayerShadows(weapon.gameObject, false);
            if (animate)
            {
                Tween.ScaleIn(weapon, Vector3.one, 0.4f);
                Art.Burst(transform.position + Vector3.up * 1.2f, Art.Hex("#FFD54F"), 24, 0.25f, 5f, 0.8f, 1f);
            }
        }

        private void BuildHpBar()
        {
            hpBar = Art.Empty("Hp", transform, new Vector3(0, 2.35f, 0)).transform;
            Art.Prim(PrimitiveType.Quad, hpBar, Vector3.zero, new Vector3(1.06f, 0.17f, 1f), Color.black, default, false)
                .GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#2B1B17"));
            hpFill = Art.Prim(PrimitiveType.Quad, hpBar, new Vector3(0, 0, -0.01f), new Vector3(1f, 0.11f, 1f), Color.green, default, false).transform;
            hpMat = Art.Transparent(Texture2D.whiteTexture, Art.Hex("#66BB6A"));
            hpFill.GetComponent<MeshRenderer>().sharedMaterial = hpMat;
            hpBar.gameObject.SetActive(false);
        }

        public void Hurt(int damage, Vector3 from)
        {
            if (Fainted || damage <= 0) return;
            Hp = Mathf.Max(0f, Hp - damage);
            hurtAt = Time.time;
            Vector3 d = transform.position - from;
            d.y = 0f;
            bump = d.normalized * 7f;
            stunUntil = Time.time + 0.25f;
            flashUntil = Time.time + 0.1f;
            Rig.Puppet.Flash(true, Art.Hex("#FF5252"));
            Game.I.Hud.Float(transform.position + Vector3.up * 2.1f, "-" + damage, Art.Hex("#FF5252"), 1.0f);
            Game.I.Hud.DamageFlash();
            Juice.Shake(0.22f, 0.18f);
            Sfx.Play(Sfx.Hit, 0.55f, 0.7f);
            Haptics.Light();
            if (Hp <= 0f) Faint();
        }

        public static int Faints;   // dev stat

        private void Faint()
        {
            Faints++;
            Fainted = true;
            Interactor.enabled = false;
            Rig.Puppet.Flash(false, Color.white);
            Rig.Die();
            int meat = 0;
            while (Back.CountOf(ItemType.Meat) > 0) { ItemFactory.Release(Back.TakeTop(ItemType.Meat)); meat++; }
            if (meat > 0) LooseItem.Drop(ItemType.Meat, transform.position, meat);
            Game.I.Hud.Toast(Loc.T("fainted"));
            Sfx.Play(Sfx.Roar, 0.4f, 1.4f);
            Tween.Delay(Balance.RespawnSeconds, WakeUp);
        }

        private void WakeUp()
        {
            if (!Fainted) return;
            Warp(World.PlayerStart);
            Hp = MaxHp;
            Fainted = false;
            Interactor.enabled = true;
            Rig.Revive();
            Tween.Pop(Rig.transform, 0.3f, 0.3f, Vector3.one);
            Art.Burst(transform.position + Vector3.up, Art.Hex("#A5D6A7"), 20, 0.3f, 3f, 0.8f, -0.4f);
        }

        // A light shove from a wave dragon brushing past (no damage).
        public void Bump(Vector3 from)
        {
            Vector3 d = transform.position - from;
            d.y = 0f;
            bump = d.normalized * 6f;
            stunUntil = Time.time + 0.2f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (flashUntil > 0f && Time.time > flashUntil) { flashUntil = 0f; Rig.Puppet.Flash(false, Color.white); }
            Fighter.enabled = !Fainted;
            UpdateHealth(dt);
            if (Fainted) { Rig.Speed01 = 0f; return; }

            Vector2 input = AutoInput ?? Joystick.Value;
            if (Time.time < stunUntil) input = Vector2.zero;
            Vector3 dir = new Vector3(input.x, 0f, input.y);
            if (!AutoInput.HasValue) dir = Quaternion.Euler(0f, CameraFollow.Yaw, 0f) * dir;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            float maxSpeed = Balance.PlayerSpeed * SpeedMul * Warmth.PlayerSpeed;
            Vector3 target = dir * maxSpeed;
            velocity = Vector3.MoveTowards(velocity, target, dt * 40f);
            bump = Vector3.MoveTowards(bump, Vector3.zero, dt * 25f);
            if (agent == null) agent = VillageNavigation.Attach(gameObject);
            Vector3 start = transform.position;
            Vector3 p = start + (velocity + bump) * dt;
            World.ClampMove(start, ref p);
            if (agent.isOnNavMesh || VillageNavigation.Place(agent, start))
                agent.Move(VillageNavigation.ConstrainStep(start, p - start));
            p = transform.position;

            if (velocity.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(velocity), dt * 14f);
            else if (Fighter.Current != null)
            {
                Vector3 to = Fighter.Current.transform.position - p;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 14f);
            }

            float speed01 = Mathf.Clamp01(velocity.magnitude / maxSpeed);
            Rig.Speed01 = speed01;
            Rig.Carrying = Back.Count > 0;
            // The back stack leans against the walking direction.
            Vector3 local = transform.InverseTransformDirection(velocity) / maxSpeed;
            backPivot.localRotation = Quaternion.Slerp(backPivot.localRotation, Quaternion.Euler(-local.z * 9f, 0, local.x * 9f), dt * 8f);
        }

        private void UpdateHealth(float dt)
        {
            if (Warmth.Active || Desert.Active)
            {
                // Frost Pass and the desert: warmth or shade heals, the open cold or sun slowly hurts.
                Vector3 at = transform.position;
                bool comfortable = Warmth.Active ? Warmth.PlayerWarm(at) : Desert.InShade(at);
                float exposure = Warmth.Active ? Warmth.Chill : Desert.Heat;
                if (!Fainted && comfortable && Hp < MaxHp && Time.time - hurtAt > 1f)
                    Hp = Mathf.Min(MaxHp, Hp + Balance.ClimateHeal * dt);
                else if (!Fainted && !comfortable && exposure >= 0.99f)
                {
                    Hp = Mathf.Max(0f, Hp - Balance.ClimateDrain * dt);
                    if (Hp <= 0f) Faint();
                }
            }
            else if (!Fainted && Hp < MaxHp && Time.time - hurtAt > 2.5f)
                Hp = Mathf.Min(MaxHp, Hp + (transform.position.z < World.WallZ ? Balance.RegenVillage : Balance.RegenField) * dt);
            if (axe != null && axe.activeSelf && Time.time > axeUntil)
            {
                axe.SetActive(false);
                if (weapon != null) weapon.gameObject.SetActive(true);
            }
            bool show = Hp < MaxHp - 0.5f && !Fainted;
            if (hpBar.gameObject.activeSelf != show) hpBar.gameObject.SetActive(show);
            if (!show) return;
            float k = Hp / MaxHp;
            hpFill.localScale = new Vector3(k, 0.11f, 1f);
            hpFill.localPosition = new Vector3(-0.5f * (1f - k), 0, -0.01f);
            hpMat.SetColor("_BaseColor", Color.Lerp(Art.Hex("#EF5350"), Art.Hex("#66BB6A"), Mathf.InverseLerp(0.25f, 0.7f, k)));
            hpBar.rotation = Game.I.Cam.transform.rotation;
        }
    }
}
