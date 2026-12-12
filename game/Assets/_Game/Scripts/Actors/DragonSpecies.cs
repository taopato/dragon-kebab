using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Each region breeds its own dragon species: a palette, a body shape and horns/spikes/sails fixed to the bones.
    //   Frost Pass  - Frost wyrms: pale ice blue, lean and long, crystal shards down the back, swept-back horns.
    //   Ember Gorge - Cinder drakes: charcoal with lava-orange glow, bulky, glowing back plates, heavy horns.
    //   Dune Sea    - Sand sailbacks: ochre, low and long, a red sail fin along the back, ear frills.
    //   Crown Peak  - Crown dragons: royal purple and gold, tall, a gold crown and a bladed tail.
    // The forest keeps the classic look.
    public static class DragonSpecies
    {
        private struct Palette { public Color Main, Light, Dark, Accent; }

        private static Palette Of(RegionTheme theme)
        {
            switch (theme)
            {
                case RegionTheme.Ice: return new Palette { Main = Art.Hex("#7CC6EE"), Light = Art.Hex("#EAF8FF"), Dark = Art.Hex("#2C5D8A"), Accent = Art.Hex("#29A8E0") };
                case RegionTheme.Fire: return new Palette { Main = Art.Hex("#433232"), Light = Art.Hex("#FF8A3D"), Dark = Art.Hex("#1E1414"), Accent = Art.Hex("#FF6A1A") };
                case RegionTheme.Desert: return new Palette { Main = Art.Hex("#D9A55B"), Light = Art.Hex("#F6E0B0"), Dark = Art.Hex("#8A4B2A"), Accent = Art.Hex("#C8553D") };
                default: return new Palette { Main = Art.Hex("#6A4C93"), Light = Art.Hex("#D8C8F0"), Dark = Art.Hex("#2E1F4F"), Accent = Art.Hex("#F2C14E") };
            }
        }

        // Body shapes per region (Quaternius CC0 models): the brute and some whelps change species entirely.
        public static string ModelFor(DragonKind kind, string model)
        {
            switch (RegionProfile.Theme)
            {
                case RegionTheme.Ice: return kind == DragonKind.Brute ? "Triceratops" : model;
                case RegionTheme.Fire: return kind == DragonKind.Brute ? "Stegosaurus" : kind == DragonKind.Whelp ? "Bat" : model;
                case RegionTheme.Desert: return kind == DragonKind.Brute ? "Parasaurolophus" : kind == DragonKind.Lizard ? "Trex" : model;
                case RegionTheme.Peak: return kind == DragonKind.Brute ? "Apatosaurus" : kind == DragonKind.Whelp ? "Bat" : model;
                default: return model;
            }
        }

        // Long, low quadrupeds look far bigger than a raptor of the same height.
        public static float HeightFactor(string model) => model == "Triceratops" || model == "Stegosaurus" ? 0.74f : 1f;

        public static bool Applies => Regions.PlayingIndex > 0 && RegionProfile.Theme != RegionTheme.Forest;

        // Repaints the model's materials with the species palette. Returns the colour used for hit flashes/bars.
        public static Color Recolor(DragonKind kind, string model, Dictionary<string, Color> paint, Color body)
        {
            var p = Of(RegionProfile.Theme);
            Color main = kind == DragonKind.Brute ? Color.Lerp(p.Main, p.Dark, 0.3f)
                : kind == DragonKind.FireDrake ? Color.Lerp(p.Main, p.Dark, 0.18f) : p.Main;
            var next = new Dictionary<string, Color>();
            switch (model)
            {
                case "Dragon":
                    next["Main"] = main; next["Belly"] = p.Light; next["Wings"] = p.Dark; next["Claws"] = Color.Lerp(p.Dark, Color.black, 0.5f);
                    break;
                case "Bat":
                    next["Main"] = main; next["Belly"] = p.Light; next["Black"] = p.Dark; next["Nose"] = p.Dark;
                    break;
                case "Velociraptor":
                case "Apatosaurus":
                    next["Brown"] = main; next["LightBrown"] = p.Light; next["Black"] = p.Dark; next["Material"] = p.Dark;
                    break;
                case "Stegosaurus":
                    next["Brown"] = main; next["LightBrown"] = p.Light; next["DarkBrown"] = p.Accent;
                    break;
                case "Triceratops":
                    next["Brown"] = main; next["LightBrown"] = p.Light; next["Purple"] = p.Accent;
                    break;
                default:
                    next["Green"] = main; next["LightGreen"] = Color.Lerp(main, p.Light, 0.4f); next["LightYellow"] = p.Light;
                    next["Red"] = p.Accent; next["Black"] = p.Dark;
                    break;
            }
            // The Elder (the King) keeps some of his gold so he still reads as the boss.
            float blend = kind == DragonKind.Elder ? 0.5f : 1f;
            foreach (var kv in next)
                paint[kv.Key] = paint.TryGetValue(kv.Key, out Color old) ? Color.Lerp(old, kv.Value, blend) : kv.Value;
            return Color.Lerp(body, main, blend);
        }

        public static Vector3 Proportions
        {
            get
            {
                switch (RegionProfile.Theme)
                {
                    case RegionTheme.Ice: return new Vector3(0.9f, 1f, 1.14f);
                    case RegionTheme.Fire: return new Vector3(1.16f, 1.04f, 0.94f);
                    case RegionTheme.Desert: return new Vector3(1.04f, 0.88f, 1.16f);
                    default: return new Vector3(1f, 1.1f, 1.04f);
                }
            }
        }

        // Shapes the body and fixes the species' horns, spikes, sails or crown to the bones (in the rest pose,
        // before the dragon scales in), so they move with the animation.
        public static void Decorate(Puppet puppet, string model, float h)
        {
            if (puppet.Model == null) return;
            puppet.transform.localScale = Vector3.Scale(puppet.transform.localScale, Proportions);
            bool dragon = model == "Dragon" || model == "Bat";
            var p = Of(RegionProfile.Theme);
            Transform head = puppet.Bone("Head");
            Transform[] back = dragon
                ? new[] { puppet.Bone("Neck"), puppet.Bone("BodyRoot"), puppet.Bone("Tail1"), puppet.Bone("Tail2"), puppet.Bone("Tail3") }
                : new[] { puppet.Bone("Neck"), puppet.Bone("Shoulders"), puppet.Bone("Back"), puppet.Bone("Hips"), puppet.Bone("Tail1"), puppet.Bone("Tail2"), puppet.Bone("Tail3") };
            Transform tailEnd = puppet.Bone(dragon ? "Tail4_end" : "Tail5_end");
            float lift = dragon ? 0.16f : 0.12f;

            switch (RegionProfile.Theme)
            {
                case RegionTheme.Ice:
                    for (int s = -1; s <= 1; s += 2)
                        Piece(puppet, head, new Vector3(s * 0.07f, 0.13f, -0.12f) * h, new Vector3(0.05f, 0.05f, 0.3f) * h, new Vector3(38f, s * 14f, 0f), p.Light, false);
                    for (int i = 0; i < back.Length; i++)
                    {
                        float size = Mathf.Lerp(1f, 0.55f, i / (float)back.Length);
                        Piece(puppet, back[i], new Vector3(0f, lift * h, 0f), new Vector3(0.09f, 0.3f, 0.09f) * h * size, new Vector3(i % 2 == 0 ? -12f : 12f, 45f, 0f), p.Accent, true);
                    }
                    break;
                case RegionTheme.Fire:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Piece(puppet, head, new Vector3(s * 0.09f, 0.14f, -0.1f) * h, new Vector3(0.07f, 0.07f, 0.34f) * h, new Vector3(44f, s * 20f, 0f), p.Dark, false);
                        Piece(puppet, head, new Vector3(s * 0.12f, 0.27f, -0.24f) * h, new Vector3(0.05f, 0.05f, 0.1f) * h, new Vector3(70f, s * 20f, 0f), p.Accent, true);
                    }
                    for (int i = 0; i < back.Length; i++)
                    {
                        float size = Mathf.Lerp(1f, 0.5f, i / (float)back.Length);
                        Piece(puppet, back[i], new Vector3(0f, lift * h * 0.8f, 0f), new Vector3(0.03f, 0.17f, 0.17f) * h * size, new Vector3(45f, 0f, 0f), p.Accent, true);
                    }
                    break;
                case RegionTheme.Desert:
                    for (int s = -1; s <= 1; s += 2)
                        Piece(puppet, head, new Vector3(s * 0.12f, 0.07f, -0.06f) * h, new Vector3(0.02f, 0.16f, 0.2f) * h, new Vector3(0f, s * 30f, s * -25f), p.Accent, false);
                    for (int i = 1; i < back.Length - 1; i++)
                    {
                        float t = (i - 1) / (float)Mathf.Max(1, back.Length - 3);
                        float tall = Mathf.Lerp(0.34f, 0.16f, Mathf.Abs(t - 0.35f) * 1.5f);
                        Piece(puppet, back[i], new Vector3(0f, (lift + tall * 0.45f) * h, 0f), new Vector3(0.02f, tall, 0.2f) * h, Vector3.zero, p.Accent, false);
                    }
                    break;
                default:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i - 2) * 32f * Mathf.Deg2Rad;
                        Piece(puppet, head, new Vector3(Mathf.Sin(a) * 0.1f, 0.16f + (i == 2 ? 0.03f : 0f), -0.04f - Mathf.Cos(a) * 0.04f) * h,
                            new Vector3(0.04f, i == 2 ? 0.17f : 0.12f, 0.04f) * h, new Vector3(0f, 45f, -(i - 2) * 12f), p.Accent, false);
                    }
                    Piece(puppet, tailEnd, Vector3.zero, new Vector3(0.025f, 0.17f, 0.17f) * h, new Vector3(45f, 0f, 0f), p.Accent, false);
                    for (int i = 1; i < back.Length; i++)
                        Piece(puppet, back[i], new Vector3(0f, lift * h, 0f), new Vector3(0.05f, 0.12f, 0.05f) * h * 0.8f, new Vector3(0f, 45f, 0f), p.Dark, false);
                    break;
            }
        }

        // A box placed at the bone (offset in the dragon's own frame) and then fixed to that bone.
        private static void Piece(Puppet puppet, Transform bone, Vector3 offset, Vector3 size, Vector3 euler, Color c, bool glow)
        {
            var root = puppet.transform;
            if (bone == null || bone == root) return;   // the model has no such bone (the bat has no tail)
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = "Species";
            g.transform.SetParent(root, false);
            g.transform.position = bone.position + root.rotation * Vector3.Scale(offset, root.lossyScale);
            g.transform.rotation = root.rotation * Quaternion.Euler(euler);
            g.transform.localScale = Vector3.Scale(size, new Vector3(1f / root.localScale.x, 1f / root.localScale.y, 1f / root.localScale.z));
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = glow ? Art.Unlit(c) : Art.Lit(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (bone != root) g.transform.SetParent(bone, true);
        }
    }
}
