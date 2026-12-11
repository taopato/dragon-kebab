using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DragonKebab
{
    // An animated CC0 model (Resources/Animated/<name>.fbx + generated <name>_ctrl controller).
    // Loop() sets the locomotion state; Shot() plays a one-shot clip and falls back to the loop.
    public sealed class Puppet : MonoBehaviour
    {
        public Animator Animator;
        public Transform Model;
        public float Height;

        private readonly Dictionary<string, float> lengths = new Dictionary<string, float>();
        private readonly List<(Renderer r, Material[] m)> originals = new List<(Renderer, Material[])>();
        private string loop = "", playing = "";
        private float loopSpeed = 1f;
        private float shotUntil = -1f;
        private bool flashing, frozen;

        public static Puppet Create(Transform parent, string name, float height, float yaw = 0f)
        {
            var root = Art.Empty("Puppet " + name, parent);
            var p = root.AddComponent<Puppet>();
            p.Height = height;
            var prefab = Resources.Load<GameObject>("Animated/" + name);
            if (prefab == null)
            {
                Debug.LogWarning("[Puppet] Missing model " + name);
                Art.Prim(PrimitiveType.Capsule, root.transform, new Vector3(0, height * 0.5f, 0), new Vector3(0.6f, height * 0.5f, 0.6f), Color.magenta);
                return p;
            }
            var inst = Instantiate(prefab, root.transform, false);
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            p.Model = inst.transform;
            Bounds b = Art.Bounds(inst);
            if (b.size.y > 0.0001f) inst.transform.localScale *= height / b.size.y;
            b = Art.Bounds(inst);
            inst.transform.position -= new Vector3(b.center.x - root.transform.position.x, b.min.y - root.transform.position.y, b.center.z - root.transform.position.z);
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = false;
            }
            p.Animator = inst.GetComponent<Animator>();
            if (p.Animator == null) p.Animator = inst.AddComponent<Animator>();
            p.Animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Animated/" + name + "_ctrl");
            p.Animator.applyRootMotion = false;
            p.Animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            if (p.Animator.runtimeAnimatorController != null)
                foreach (var clip in p.Animator.runtimeAnimatorController.animationClips) p.lengths[clip.name] = clip.length;
            return p;
        }

        public bool Has(string state) => lengths.ContainsKey(state);
        public float Length(string state) => lengths.TryGetValue(state, out float l) ? l : 0f;
        public bool InShot => Time.time < shotUntil;

        public void Loop(string state, float speed = 1f)
        {
            if (!Has(state)) return;
            loop = state;
            loopSpeed = speed;
            if (InShot || frozen) return;
            Animator.speed = speed;
            if (playing == state) return;
            playing = state;
            Animator.CrossFadeInFixedTime(state, 0.15f);
        }

        public void Shot(string state, float speed = 1f, float fade = 0.06f)
        {
            if (!Has(state) || frozen) return;
            playing = state;
            Animator.speed = speed;
            Animator.CrossFadeInFixedTime(state, fade, 0, 0f);
            shotUntil = Time.time + Length(state) / Mathf.Max(0.05f, speed) * 0.92f;
        }

        // Plays a clip and holds its last frame (death).
        public void Final(string state, float speed = 1f)
        {
            if (!Has(state)) return;
            Shot(state, speed);
            frozen = true;
            shotUntil = float.MaxValue;
        }

        public void Unfreeze()
        {
            frozen = false;
            shotUntil = -1f;
            playing = "";
        }

        public Transform Bone(string name)
        {
            if (Model == null) return transform;
            foreach (var t in Model.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return transform;
        }

        // Recolours materials by their imported name (Quaternius models carry flat colours per material).
        public void Paint(Dictionary<string, Color> colors)
        {
            if (Model == null) return;
            foreach (var r in Model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.Replace(" (Instance)", "");
                    if (colors.TryGetValue(n, out Color c)) mats[i] = Art.Lit(c);
                }
                r.sharedMaterials = mats;
            }
        }

        public void Flash(bool on, Color color)
        {
            if (Model == null || on == flashing) return;
            flashing = on;
            if (on)
            {
                originals.Clear();
                foreach (var r in Model.GetComponentsInChildren<Renderer>())
                {
                    originals.Add((r, r.sharedMaterials));
                    var m = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < m.Length; i++) m[i] = Art.Unlit(color);
                    r.sharedMaterials = m;
                }
            }
            else
            {
                foreach (var (r, m) in originals) if (r != null) r.sharedMaterials = m;
                originals.Clear();
            }
        }

        private void Update()
        {
            if (Animator == null || frozen) return;
            if (shotUntil > 0f && Time.time >= shotUntil)
            {
                shotUntil = -1f;
                playing = "";
                if (loop != "") Loop(loop, loopSpeed);
            }
        }
    }
}
