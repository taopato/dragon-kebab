using UnityEngine;

namespace DragonKebab
{
    // The "go here" marker: a chunky golden 3D arrow that bounces and turns above the target,
    // with a ring pulsing outwards on the ground so the exact spot reads at a glance.
    public sealed class GuideArrow : MonoBehaviour
    {
        private Transform arrow, ring, ring2;
        private Material ringMat, ring2Mat;
        private bool shown;
        private Vector3 target;

        public static GuideArrow Create()
        {
            var g = new GameObject("GuideArrow").AddComponent<GuideArrow>();
            g.arrow = Art.Empty("Arrow", g.transform).transform;
            // Toon shading that does not depend on the sun: bright face, darker amber sides, a dark rim behind.
            AddPart(g.arrow, "Outline", Mesh(1.18f, 0.06f, true), Art.Unlit(Art.Hex("#5D3208")), new Vector3(0f, 0f, 0.2f));
            AddPart(g.arrow, "Sides", Mesh(1f, 0.34f, false), Art.Unlit(Art.Hex("#D97706")), Vector3.zero);
            AddPart(g.arrow, "Face", Mesh(1f, 0.34f, true), Art.Unlit(Art.Hex("#FFC21A")), Vector3.zero);
            var shine = AddPart(g.arrow, "Shine", Mesh(1f, 0.34f, true), Art.Unlit(Art.Hex("#FFF4C2")), new Vector3(-0.05f, 0.1f, -0.01f));
            shine.localScale = new Vector3(0.42f, 0.55f, 1f);

            var ringObject = Art.Decal(g.transform, Vector3.zero, 1f, Sprites.Ring, Art.Hex("#FFD54F"), Art.DecalTop);
            g.ring = ringObject.transform;
            g.ringMat = ringObject.GetComponent<MeshRenderer>().sharedMaterial;
            var ring2Object = Art.Decal(g.transform, Vector3.zero, 1f, Sprites.Ring, Art.Hex("#FFD54F"), Art.DecalTop);
            g.ring2 = ring2Object.transform;
            g.ring2Mat = ring2Object.GetComponent<MeshRenderer>().sharedMaterial;
            g.gameObject.SetActive(false);
            return g;
        }

        private static Transform AddPart(Transform parent, string name, Mesh mesh, Material material, Vector3 offset)
        {
            var part = Art.Empty(name, parent, offset);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = part.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part.transform;
        }

        // Downward arrow outline in the XY plane, extruded along Z. Local -Z faces the camera.
        // face: only the camera-facing cap; otherwise the side walls and the back cap.
        private static Mesh Mesh(float scale, float depth, bool face)
        {
            Vector2[] outline =
            {
                new Vector2(0f, -0.62f), new Vector2(0.55f, -0.02f), new Vector2(0.21f, -0.02f), new Vector2(0.21f, 0.62f),
                new Vector2(-0.21f, 0.62f), new Vector2(-0.21f, -0.02f), new Vector2(-0.55f, -0.02f)
            };
            int n = outline.Length;
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            float half = depth * 0.5f;
            int[] cap = { 0, 1, 6, 2, 3, 5, 3, 4, 5 };
            // The outline runs counter-clockwise; seen from -Z it must be reversed to face the viewer.
            float z = face ? -half : half;
            foreach (var p in outline) vertices.Add(new Vector3(p.x * scale, p.y * scale, z));
            for (int i = 0; i < cap.Length; i += 3)
            {
                if (face) { triangles.Add(cap[i]); triangles.Add(cap[i + 2]); triangles.Add(cap[i + 1]); }
                else { triangles.Add(cap[i]); triangles.Add(cap[i + 1]); triangles.Add(cap[i + 2]); }
            }
            if (!face)
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = outline[i] * scale, b = outline[(i + 1) % n] * scale;
                    int s = vertices.Count;
                    vertices.Add(new Vector3(a.x, a.y, -half)); vertices.Add(new Vector3(b.x, b.y, -half));
                    vertices.Add(new Vector3(b.x, b.y, half)); vertices.Add(new Vector3(a.x, a.y, half));
                    // Outward-facing walls for a counter-clockwise outline (normal = cross(v1-v0, v2-v0)).
                    triangles.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
                }
            var mesh = new Mesh { name = "GuideArrow" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Show(Vector3? at)
        {
            bool on = at.HasValue;
            if (on != shown)
            {
                shown = on;
                gameObject.SetActive(on);
                if (on) Tween.ScaleIn(arrow, Vector3.one, 0.3f);
            }
            if (on) target = at.Value;
        }

        private void LateUpdate()
        {
            if (!shown) return;
            float t = Time.time;
            Vector3 ground = new Vector3(target.x, 0.03f, target.z);
            transform.position = ground;
            float bounce = Mathf.Abs(Mathf.Sin(t * 3.6f));
            arrow.position = ground + Vector3.up * (2.3f + bounce * 0.55f);
            // Leans toward the camera and sways a little, so both the face and the thickness show.
            var cam = Game.I.Cam.transform;
            Vector3 toCamera = cam.position - arrow.position;
            Vector3 flat = new Vector3(toCamera.x, 0f, toCamera.z);
            float pitch = Vector3.Angle(flat, toCamera) * 0.55f;
            float yaw = Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg + Mathf.Sin(t * 1.7f) * 28f;
            // Local -Z toward the camera: turn 180 degrees from the camera direction, tilt the top back.
            arrow.rotation = Quaternion.Euler(pitch, yaw + 180f, 0f);
            float squash = 1f + (1f - bounce) * 0.12f;
            arrow.localScale = new Vector3(squash, 2f - squash, 1f) * 1.25f;
            Pulse(ring, ringMat, Mathf.Repeat(t * 0.9f, 1f));
            Pulse(ring2, ring2Mat, Mathf.Repeat(t * 0.9f + 0.5f, 1f));
        }

        private static void Pulse(Transform r, Material m, float k)
        {
            float size = Mathf.Lerp(0.8f, 2.6f, k);
            r.localScale = new Vector3(size, size, 1f);
            var c = Art.Hex("#FFD54F");
            c.a = (1f - k) * 0.9f;
            m.SetColor("_BaseColor", c);
        }
    }
}
