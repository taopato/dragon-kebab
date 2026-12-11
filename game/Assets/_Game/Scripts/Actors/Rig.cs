using UnityEngine;

namespace DragonKebab
{
    public enum Hat { None, Chef, Fez, Cap, Hood }

    // Procedural chunky character (legs, body, arms, head, hat) with a walk cycle.
    public sealed class Rig : MonoBehaviour
    {
        public Transform Body, Head, LegL, LegR, ArmL, ArmR, Hand;
        public float Speed01;
        public bool Carrying;
        public float SwingT = -1f;

        private float cycle;
        private Vector3 bodyBase;
        private Transform kenney;
        private Vector3 kenneyBase;

        public static Rig Human(Transform parent, Color shirt, Color pants, Color skin, Hat hat, bool mustache = false, float scale = 1f)
        {
            var root = Art.Empty("Rig", parent, Vector3.zero);
            root.transform.localScale = Vector3.one * scale;
            var rig = root.AddComponent<Rig>();
            Transform t = root.transform;
            Art.Decal(t, Vector3.zero, 1.1f, Sprites.SoftShadow, Color.white);

            rig.LegL = Pivot(t, new Vector3(-0.15f, 0.55f, 0));
            rig.LegR = Pivot(t, new Vector3(0.15f, 0.55f, 0));
            Art.Prim(PrimitiveType.Capsule, rig.LegL, new Vector3(0, -0.28f, 0), new Vector3(0.22f, 0.3f, 0.22f), pants);
            Art.Prim(PrimitiveType.Capsule, rig.LegR, new Vector3(0, -0.28f, 0), new Vector3(0.22f, 0.3f, 0.22f), pants);
            Art.Prim(PrimitiveType.Cube, rig.LegL, new Vector3(0, -0.52f, 0.05f), new Vector3(0.22f, 0.1f, 0.3f), Art.Hex("#4E342E"));
            Art.Prim(PrimitiveType.Cube, rig.LegR, new Vector3(0, -0.52f, 0.05f), new Vector3(0.22f, 0.1f, 0.3f), Art.Hex("#4E342E"));

            rig.Body = Art.Empty("Body", t, new Vector3(0, 0.55f, 0)).transform;
            Art.Prim(PrimitiveType.Capsule, rig.Body, new Vector3(0, 0.38f, 0), new Vector3(0.62f, 0.42f, 0.5f), shirt);
            Art.Prim(PrimitiveType.Cube, rig.Body, new Vector3(0, 0.12f, 0), new Vector3(0.6f, 0.08f, 0.5f), Art.Hex("#5D4037"));

            rig.ArmL = Pivot(rig.Body, new Vector3(-0.38f, 0.62f, 0));
            rig.ArmR = Pivot(rig.Body, new Vector3(0.38f, 0.62f, 0));
            Art.Prim(PrimitiveType.Capsule, rig.ArmL, new Vector3(0, -0.22f, 0), new Vector3(0.17f, 0.24f, 0.17f), shirt);
            Art.Prim(PrimitiveType.Capsule, rig.ArmR, new Vector3(0, -0.22f, 0), new Vector3(0.17f, 0.24f, 0.17f), shirt);
            Art.Prim(PrimitiveType.Sphere, rig.ArmL, new Vector3(0, -0.45f, 0), Vector3.one * 0.16f, skin);
            Art.Prim(PrimitiveType.Sphere, rig.ArmR, new Vector3(0, -0.45f, 0), Vector3.one * 0.16f, skin);
            rig.Hand = Art.Empty("Hand", rig.ArmR, new Vector3(0, -0.48f, 0.04f)).transform;

            rig.Head = Art.Empty("Head", rig.Body, new Vector3(0, 0.98f, 0)).transform;
            Art.Prim(PrimitiveType.Sphere, rig.Head, Vector3.zero, new Vector3(0.52f, 0.5f, 0.5f), skin);
            Art.Prim(PrimitiveType.Sphere, rig.Head, new Vector3(-0.1f, 0.04f, 0.23f), Vector3.one * 0.075f, Art.Hex("#212121"));
            Art.Prim(PrimitiveType.Sphere, rig.Head, new Vector3(0.1f, 0.04f, 0.23f), Vector3.one * 0.075f, Art.Hex("#212121"));
            Art.Prim(PrimitiveType.Sphere, rig.Head, new Vector3(0, -0.04f, 0.25f), new Vector3(0.09f, 0.08f, 0.08f), skin * 0.92f);
            if (mustache)
                Art.Prim(PrimitiveType.Capsule, rig.Head, new Vector3(0, -0.1f, 0.24f), new Vector3(0.08f, 0.13f, 0.06f), Art.Hex("#3E2723"), new Vector3(0, 0, 90));
            switch (hat)
            {
                case Hat.Chef:
                    Art.Prim(PrimitiveType.Cylinder, rig.Head, new Vector3(0, 0.3f, 0), new Vector3(0.46f, 0.12f, 0.46f), Color.white);
                    Art.Prim(PrimitiveType.Sphere, rig.Head, new Vector3(0, 0.5f, 0), new Vector3(0.6f, 0.36f, 0.6f), Color.white);
                    break;
                case Hat.Fez:
                    Art.Prim(PrimitiveType.Cylinder, rig.Head, new Vector3(0, 0.3f, 0), new Vector3(0.34f, 0.14f, 0.34f), Art.Hex("#C62828"));
                    Art.Prim(PrimitiveType.Cylinder, rig.Head, new Vector3(0.12f, 0.36f, 0), new Vector3(0.03f, 0.08f, 0.03f), Art.Hex("#212121"), new Vector3(0, 0, 40));
                    break;
                case Hat.Cap:
                    Art.Prim(PrimitiveType.Sphere, rig.Head, new Vector3(0, 0.14f, 0), new Vector3(0.55f, 0.34f, 0.55f), shirt * 0.8f);
                    Art.Prim(PrimitiveType.Cube, rig.Head, new Vector3(0, 0.14f, 0.26f), new Vector3(0.4f, 0.04f, 0.22f), shirt * 0.8f);
                    break;
                case Hat.Hood:
                    Art.Prim(PrimitiveType.Sphere, rig.Head, new Vector3(0, 0.07f, -0.03f), new Vector3(0.6f, 0.58f, 0.58f), shirt * 0.75f);
                    Art.Prim(PrimitiveType.Sphere, rig.Head, new Vector3(0, 0.0f, 0.06f), new Vector3(0.5f, 0.48f, 0.5f), skin);
                    break;
            }
            rig.bodyBase = rig.Body.localPosition;
            return rig;
        }

        // Static Kenney model (knights, king) animated with a hop.
        public static Rig Model(Transform parent, string path, float height)
        {
            var root = Art.Empty("Rig", parent, Vector3.zero);
            var rig = root.AddComponent<Rig>();
            Art.Decal(root.transform, Vector3.zero, 1.1f, Sprites.SoftShadow, Color.white);
            rig.kenney = Art.Model(path, root.transform, Vector3.zero, height, 180f).transform;
            rig.kenneyBase = rig.kenney.localPosition;
            rig.Body = rig.kenney;
            rig.Hand = Art.Empty("Hand", rig.kenney, new Vector3(0.35f, height * 0.45f, 0.2f)).transform;
            return rig;
        }

        private static Transform Pivot(Transform parent, Vector3 pos) => Art.Empty("Pivot", parent, pos).transform;

        public void Swing() => SwingT = 0f;

        private void Update()
        {
            float dt = Time.deltaTime;
            cycle += dt * Mathf.Lerp(2f, 11f, Speed01);
            float walk = Speed01;
            float s = Mathf.Sin(cycle);
            if (kenney != null)
            {
                kenney.localPosition = kenneyBase + Vector3.up * Mathf.Abs(s) * 0.18f * walk;
                kenney.localRotation = Quaternion.Euler(0, 180f, s * 6f * walk);
                return;
            }
            LegL.localRotation = Quaternion.Euler(s * 40f * walk, 0, 0);
            LegR.localRotation = Quaternion.Euler(-s * 40f * walk, 0, 0);
            Body.localPosition = bodyBase + Vector3.up * (Mathf.Abs(s) * 0.06f * walk + Mathf.Sin(Time.time * 2f) * 0.01f);
            Body.localRotation = Quaternion.Euler(walk * 6f, 0, 0);
            float armSwing = Carrying ? 0f : s * 35f * walk;
            float carryLift = Carrying ? -70f : 0f;
            ArmL.localRotation = Quaternion.Euler(carryLift - armSwing, 0, Carrying ? 0 : -6f);
            float right = carryLift + armSwing;
            if (SwingT >= 0f)
            {
                SwingT += dt / 0.22f;
                right = Mathf.Lerp(-150f, 20f, Mathf.Clamp01(SwingT));
                if (SwingT >= 1f) SwingT = -1f;
            }
            ArmR.localRotation = Quaternion.Euler(right, 0, 6f);
        }
    }
}
