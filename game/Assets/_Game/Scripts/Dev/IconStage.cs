using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DragonKebab
{
    // Dev tool (--icon <png>): stages the game's own models far from the village and renders the app icon:
    // a blue dragon breathing fire on the kebab skewer the chef holds out, on a hot sunburst.
    public sealed class IconStage : MonoBehaviour
    {
        private static readonly Vector3 O = new Vector3(400f, 0f, 400f);
        private string path;
        private Camera cam;
        private Transform hand, skewer;
        private Vector3 meat;

        public static void Run(string path)
        {
            var s = new GameObject("IconStage").AddComponent<IconStage>();
            s.path = path;
            s.Build();
            s.StartCoroutine(s.Capture());
        }

        private void Build()
        {
            transform.position = O;
            // Backdrop: sunburst, warm centre behind the flame.
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(transform, false);
            bg.transform.localPosition = new Vector3(0f, 1.6f, 5f);
            bg.transform.localScale = new Vector3(14f, 14f, 1f);
            var bgMat = Art.Unlit(Color.white);
            bgMat = new Material(bgMat);
            bgMat.SetTexture("_BaseMap", Sunburst());
            bg.GetComponent<MeshRenderer>().sharedMaterial = bgMat;

            // Dragon, left, mouth open toward the skewer.
            var dragonRoot = Art.Empty("Dragon", transform, new Vector3(-1.35f, 0.35f, 1.0f)).transform;
            dragonRoot.localRotation = Quaternion.Euler(0f, 108f, 0f);
            var dragon = Puppet.Create(dragonRoot, "Dragon", 2.5f);
            dragon.Paint(new System.Collections.Generic.Dictionary<string, Color>
            {
                { "Main", Art.Hex("#2F8FE8") }, { "Belly", Art.Hex("#FFE08A") }, { "Wings", Art.Hex("#1B4F9C") },
                { "Claws", Art.Hex("#1B2A4A") }, { "Eyes", Art.Hex("#141414") }
            });
            dragon.Loop("Flying", 0.8f);

            // Chef, right, holding the skewer out.
            var chefRoot = Art.Empty("Chef", transform, new Vector3(1.3f, 0f, 0.35f)).transform;
            chefRoot.localRotation = Quaternion.Euler(0f, 238f, 0f);
            var rig = Rig.Character(chefRoot, "character-male-b", 2.2f, Hat.Chef);
            rig.enabled = false;
            rig.Puppet.Loop("holding-right");
            hand = rig.Hand;
            skewer = Art.Model("Kenney/Food/skewer", transform, Vector3.zero, 2.0f, 0f, true).transform;

            // Flame: stacked glowing blobs from the mouth to the meat.
            Vector3 mouth = new Vector3(-0.55f, 1.85f, 0.55f); meat = new Vector3(0.05f, 1.3f, 0.25f);
            // Layered cone of fire, mouth to meat: red outside, then orange, yellow and a white core.
            Vector3 axis = (meat - mouth).normalized;
            Quaternion along = Quaternion.FromToRotation(Vector3.forward, axis);
            float length = Vector3.Distance(mouth, meat) + 0.5f;
            (string color, float width, float lift)[] layers =
                { ("#E8361F", 0.66f, 0f), ("#FF7A1A", 0.5f, 0.18f), ("#FFC232", 0.34f, 0.34f), ("#FFF6C8", 0.17f, 0.48f) };
            foreach (var l in layers)
                for (int k = 0; k < 4; k++)
                {
                    float t = (k + 0.5f) / 4f;
                    float w = l.width * Mathf.Lerp(0.45f, 1f, t);
                    Vector3 p = Vector3.Lerp(mouth, meat + axis * 0.25f, t) - new Vector3(0f, 0f, l.lift) + Vector3.up * l.lift * 0.08f;
                    var blob = Art.Prim(PrimitiveType.Sphere, transform, p, new Vector3(w, w, length / 2.6f), Color.white, along.eulerAngles, false);
                    blob.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex(l.color));
                }
            Art.Particles(transform, meat, Art.Hex("#FFB300"), 40f, 0.12f, 2.2f, 0.7f, -0.6f);

            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = meat + new Vector3(-0.4f, 0.1f, -0.6f);
            glow.type = LightType.Point;
            glow.color = Art.Hex("#FFB347");
            glow.intensity = 2.2f;
            glow.range = 3.5f;

            cam = new GameObject("IconCamera").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.9f, -7.2f);
            cam.transform.LookAt(O + new Vector3(0f, 1.35f, 0f));
            cam.fieldOfView = 34f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Art.Hex("#E0482A");
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.targetTexture = new RenderTexture(1024, 1024, 24) { antiAliasing = 8 };
            cam.depth = -10;
        }

        private static Texture2D Sunburst()
        {
            const int n = 512;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            var px = new Color[n * n];
            Color centre = Art.Hex("#FFD45A"), mid = Art.Hex("#FF8A2A"), edge = Art.Hex("#C9261C");
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n - 0.5f, v = y / (float)n - 0.47f;
                float d = Mathf.Sqrt(u * u + v * v) * 2.2f;
                Color c = d < 0.5f ? Color.Lerp(centre, mid, d / 0.5f) : Color.Lerp(mid, edge, Mathf.Clamp01((d - 0.5f) / 0.6f));
                float ray = Mathf.Repeat(Mathf.Atan2(v, u) / (Mathf.PI * 2f) * 16f, 1f) < 0.5f ? 1f : 0f;
                c = Color.Lerp(c, Color.Lerp(c, Color.white, 0.25f), ray * Mathf.Clamp01(1f - d) * 0.6f);
                c = Color.Lerp(c, Art.Hex("#6E1410"), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.85f) / 0.5f)) * 0.6f);
                c.a = 1f;
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        // Several frames across the attack loop; the best pose is picked by eye. path may hold {0}.
        private IEnumerator Capture()
        {
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSeconds(0.17f);
                PlaceSkewer(i);
                Save(string.Format(path, i));
            }
        }

        // Skewer from the chef's hand into the flame; the model's long axis is tried both ways.
        private void PlaceSkewer(int i)
        {
            skewer.position = O + meat + new Vector3(-0.05f + i * 0.05f, -0.2f, -0.6f);
            skewer.rotation = Quaternion.Euler(0f, 0f, 10f + i * 3f);
        }

        private void Save(string file)
        {
            cam.Render();
            var rt = cam.targetTexture;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Debug.Log("[Dev] icon " + file);
        }
    }
}
