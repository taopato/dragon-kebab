using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum Hat { None, Chef, Fez, Cap, Crown }

    // Animated character body: Kenney Mini Characters for villagers, the Quaternius knight for soldiers.
    // Walkers set Speed01; Swing() plays the attack clip.
    public sealed class Rig : MonoBehaviour
    {
        public Puppet Puppet;
        public Transform Hand, Head;
        public Transform HatRoot { get; private set; }
        public float Speed01;
        public bool Carrying;
        public bool Dead;

        private string idle = "idle", walk = "walk", run = "sprint", attack = "attack-melee-right", carry = "holding-both", die = "die";

        public static readonly string[] Villagers =
        {
            "character-male-a", "character-male-b", "character-male-c", "character-male-d", "character-male-e", "character-male-f",
            "character-female-a", "character-female-b", "character-female-c", "character-female-d", "character-female-e", "character-female-f"
        };

        public static Rig Character(Transform parent, string model, float height, Hat hat = Hat.None)
        {
            var root = Art.Empty("Rig", parent);
            var rig = root.AddComponent<Rig>();
            Art.Decal(root.transform, Vector3.zero, 1.1f, Sprites.SoftShadow, Color.white);
            rig.Puppet = Puppet.Create(root.transform, model, height);
            rig.Head = rig.Puppet.Bone("head");
            var arm = rig.Puppet.Bone("arm-right");
            // The mini characters have no hand bone: the hand sits at the end of the right arm.
            rig.Hand = Art.Empty("Hand", arm).transform;
            rig.Hand.position = arm.position + Vector3.down * height * 0.2f + root.transform.forward * height * 0.02f;
            rig.Hand.rotation = root.transform.rotation;
            WorldScale(rig.Hand);
            if (hat != Hat.None) rig.AddHat(hat, height);
            rig.Puppet.Loop(rig.idle);
            return rig;
        }

        // Bones carry the model's import scale; undo it so props hung on the hand are sized in metres.
        private static void WorldScale(Transform t)
        {
            float s = t.parent != null ? t.parent.lossyScale.x : 1f;
            if (s > 0.0001f) t.localScale = Vector3.one / s;
        }

        public static Rig Knight(Transform parent, float height)
        {
            var root = Art.Empty("Rig", parent);
            var rig = root.AddComponent<Rig>();
            Art.Decal(root.transform, Vector3.zero, 1.2f, Sprites.SoftShadow, Color.white);
            rig.Puppet = Puppet.Create(root.transform, "KnightCharacter", height);
            rig.Puppet.Paint(new Dictionary<string, Color>
            {
                { "Armor", Color.Lerp(Art.Hex("#8FA9C2"), Art.Hex(RegionProfile.Current.Dye), 0.52f) }, { "Boots", Art.Hex("#5D4037") }, { "Skin", Art.Hex("#F1C27D") },
            });
            rig.idle = "Idle_swordRight"; rig.walk = "Walking"; rig.run = "Run_swordRight"; rig.attack = "Run_swordAttack"; rig.carry = "Idle_swordRight"; rig.die = "Death";
            rig.Head = rig.Puppet.Bone("Head");
            rig.Hand = Art.Empty("Hand", rig.Puppet.Bone("MiddleHand.R")).transform;
            WorldScale(rig.Hand);
            rig.Puppet.Loop(rig.idle);
            return rig;
        }

        private void AddHat(Hat hat, float height)
        {
            // Put the hat on top of the head mesh as it stands in the bind pose.
            float top = transform.position.y + height;
            foreach (var r in Puppet.GetComponentsInChildren<Renderer>())
                if (r.name.Contains("head")) top = r.bounds.max.y;
            var h = HatRoot = Art.Empty("Hat", Head).transform;
            h.position = new Vector3(Head.position.x, top - height * 0.04f, Head.position.z);
            h.rotation = transform.rotation;
            h.localScale = Vector3.one * (height / 1.6f) / Mathf.Max(0.0001f, Head.lossyScale.x);
            switch (hat)
            {
                case Hat.Chef:
                    Art.Prim(PrimitiveType.Cylinder, h, new Vector3(0, 0.07f, 0), new Vector3(0.56f, 0.08f, 0.56f), Color.white);
                    Art.Prim(PrimitiveType.Sphere, h, new Vector3(0, 0.27f, 0), new Vector3(0.66f, 0.38f, 0.66f), Color.white);
                    Art.Prim(PrimitiveType.Sphere, h, new Vector3(0.17f, 0.25f, 0.05f), new Vector3(0.38f, 0.32f, 0.38f), Color.white);
                    Art.Prim(PrimitiveType.Sphere, h, new Vector3(-0.17f, 0.25f, -0.04f), new Vector3(0.38f, 0.32f, 0.38f), Color.white);
                    break;
                case Hat.Fez:
                    Art.Prim(PrimitiveType.Cylinder, h, new Vector3(0, 0.1f, 0), new Vector3(0.38f, 0.12f, 0.38f), Art.Hex("#C62828"));
                    Art.Prim(PrimitiveType.Cylinder, h, new Vector3(0.12f, 0.17f, 0), new Vector3(0.03f, 0.08f, 0.03f), Art.Hex("#212121"), new Vector3(0, 0, 40));
                    break;
                case Hat.Crown:
                    Color gold = Art.Hex("#F5B335");
                    Art.Prim(PrimitiveType.Cylinder, h, new Vector3(0f, 0.08f, 0f), new Vector3(0.56f, 0.08f, 0.56f), gold);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * 0.4f;
                        Art.Prim(PrimitiveType.Cube, h, new Vector3(Mathf.Cos(a) * 0.23f, 0.20f, Mathf.Sin(a) * 0.23f),
                            new Vector3(0.14f, 0.25f, 0.13f), gold, new Vector3(0f, i * 72f, 16f));
                    }
                    Art.Prim(PrimitiveType.Sphere, h, new Vector3(0f, 0.12f, 0.28f), new Vector3(0.14f, 0.16f, 0.08f), Art.Hex("#B7489E"));
                    break;
                case Hat.Cap:
                    Art.Prim(PrimitiveType.Sphere, h, new Vector3(0, 0.02f, 0), new Vector3(0.58f, 0.3f, 0.58f), Art.Hex("#E53935"));
                    Art.Prim(PrimitiveType.Cylinder, h, new Vector3(0, 0f, 0.25f), new Vector3(0.36f, 0.015f, 0.26f), Art.Hex("#C62828"));
                    break;
            }
        }

        public void Swing(float speed = 1.6f) => Puppet.Shot(attack, speed);
        public void Act(string state, float speed = 1f) => Puppet.Shot(state, speed);

        public void Die()
        {
            Dead = true;
            Puppet.Final(die, 1.2f);
        }

        public void Revive()
        {
            Dead = false;
            Puppet.Unfreeze();
            Puppet.Loop(idle);
        }

        private void Update()
        {
            if (Dead || Puppet == null) return;
            if (Speed01 > 0.05f) Puppet.Loop(Speed01 > 0.8f && Puppet.Has(run) ? run : walk, Mathf.Lerp(0.6f, 1.15f, Speed01));
            else Puppet.Loop(Carrying && Puppet.Has(carry) ? carry : idle);
        }
    }
}
