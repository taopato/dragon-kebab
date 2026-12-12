using UnityEngine;

namespace DragonKebab
{
    // Dragon Peak, the final region (ANALIZ §4.4): a defence region. Waves are bigger and come more often;
    // a heavy ballista behind the wall can be built here. Conquering it earns the Golden Hearth:
    // +10 % kebab price in every region for good.
    public sealed class Peak : MonoBehaviour
    {
        public static Peak I;
        public static bool Active => I != null && I.isActiveAndEnabled;
        public static float WaveTime => Active ? Balance.PeakWaveTime : 1f;
        public static float WavePower => Active ? Balance.PeakWavePower : 1f;
        public static bool HasHearth => Regions.IsDone("peak");
        public static float HearthBonus => HasHearth ? Balance.HearthBonus : 1f;

        public static void Build(Transform root)
        {
            I = new GameObject("Peak").AddComponent<Peak>();
            var save = Game.I.Save;
            if (save.unlocked.Count == 0 && save.wave == 0)
                Tween.Delay(1.2f, () => Game.I.Hud.Banner(Loc.T("peak.hint"), Art.Hex("#7E57C2")));
        }

        private void OnDestroy() { if (I == this) I = null; }
    }

    // A siege ballista on a stone platform: slow, long reach, hits hard.
    public sealed class Ballista : MonoBehaviour
    {
        private Transform head;
        private float cooldown;

        public static Ballista Create(Transform parent, Vector3 pos, bool animate)
        {
            var g = Art.Empty("Ballista", parent, pos);
            var b = g.AddComponent<Ballista>();
            VillageNavigation.Block(g.transform, 1.5f, 1.5f);
            Art.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.6f, 1.6f), Art.Hex("#8E8A96"));
            Art.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0.62f, 0), new Vector3(1.7f, 0.06f, 1.7f), Art.Hex("#6E6A78"));
            b.head = Art.Empty("Head", g.transform, new Vector3(0, 0.65f, 0)).transform;
            Art.Model("Kenney/Castle/siegeBallista", b.head, Vector3.zero, 1.5f, 180f, true);
            Art.Decal(g.transform, Vector3.zero, 2f, Sprites.Ring, new Color(0.6f, 0.4f, 1f, 0.08f), Art.DecalArea).transform.localScale
                = new Vector3(Balance.BallistaRange * 2f, Balance.BallistaRange * 2f, 1f);
            if (animate) Tween.ScaleIn(g.transform, Vector3.one, 0.5f);
            return b;
        }

        private void Update()
        {
            cooldown -= Time.deltaTime;
            Dragon target = Fighter.Nearest(transform.position, Balance.BallistaRange);
            if (target == null) return;
            Vector3 look = target.transform.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(look), Time.deltaTime * 6f);
            if (cooldown > 0f) return;
            cooldown = Balance.BallistaInterval / Tower.Rate;
            Arrow.Fire(head.position + Vector3.up * 0.5f + head.forward * 0.6f, target, Tower.Damage * Balance.BallistaDamage);
            Sfx.PlayAt(transform.position, Sfx.BowShot, 0.6f, 0.55f);
            Tween.Pop(head, 0.12f, 0.2f, Vector3.one);
        }
    }

    // Low mist drifting through the mountain village.
    public sealed class Mist : MonoBehaviour
    {
        public static Mist Create()
        {
            var g = new GameObject("Mist");
            var m = g.AddComponent<Mist>();
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startColor = new Color(0.93f, 0.9f, 1f, 0.09f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 0.6f, 34f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Art.ParticleBase;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return m;
        }

        private void LateUpdate()
        {
            var game = Game.I;
            if (game == null || game.Player == null) return;
            Vector3 p = game.Player.transform.position;
            transform.position = new Vector3(p.x, 0.6f, p.z + 3f);
        }
    }
}
