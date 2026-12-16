using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DragonKebab
{
    // Shared shapes and materials for the village's scenery and shop furniture.
    internal static class VillageArt
    {
        private static readonly Color Timber = Art.Hex("#563B2C");
        private static readonly Color HoneyWood = Art.Hex("#996445");
        private static readonly Color Sandstone = Art.Hex("#B69D7E");
        private static readonly Color DarkStone = Art.Hex("#5E5549");
        private static readonly Color Linen = Art.Hex("#E6BC80");
        private const float GroundViewWidth = 92f, GroundViewSouth = -90f, GroundViewNorth = 115f;
        private static Mesh bevel, courtTileMesh;
        private static Material meadow, paving, trail;

        public static void Ground(Transform parent)
        {
            meadow ??= Surface("Meadow", Color.white);
            paving ??= Surface("Sandstone", Art.Hex("#E8DFD0"));
            trail ??= Surface("Sandstone", Art.Hex("#BFA17A"));

            Patch(parent, "Moss and meadow", meadow, -0.012f, 7f, new[]
            {
                new Vector2(-GroundViewWidth, GroundViewSouth), new Vector2(-GroundViewWidth, GroundViewNorth),
                new Vector2(GroundViewWidth, GroundViewNorth), new Vector2(GroundViewWidth, GroundViewSouth)
            });
            var court = Art.Empty("Growing village courtyard", parent).AddComponent<CourtyardTiles>();
            court.Surface = paving;
            court.Initial();
            float market = World.CounterPos.x;
            float marketEntrance = World.CounterPos.z - 2.2f;
            float roadEntrance = market - RegionProfile.Current.RoadSide * 2.1f;
            Patch(parent, "Market approach", trail, 0.019f, 5f, new[]
            {
                new Vector2(roadEntrance - 1.7f, -30f), new Vector2(market - 1.6f, marketEntrance),
                new Vector2(market + 1.6f, marketEntrance), new Vector2(roadEntrance + 1.7f, -30f)
            });

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int sections = 23;
            for (int i = 0; i <= sections; i++)
            {
                float z = 5.8f + i * 0.54f;
                float bend = Mathf.Sin(i * 0.21f) * i * 0.075f;
                float width = 1.55f * Mathf.Clamp01((sections - i) / 5f) + 0.03f;
                float ripple = Mathf.Sin(i * 1.51f) * 0.12f;
                vertices.Add(new Vector3(bend - width - ripple, 0.009f, z));
                vertices.Add(new Vector3(bend + width, 0.009f, z));
                if (i == 0) continue;
                int a = i * 2 - 2;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
            MeshObject("Forest footpath", parent, vertices.ToArray(), triangles.ToArray(), trail, 4.8f);
        }

        public static void CourtyardTile(Transform tile, Material material)
        {
            if (courtTileMesh == null)
            {
                float half = Balance.CourtyardTileSize * 0.5f;
                var points = new[] { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half),
                    new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
                var uv = new Vector2[points.Length];
                for (int i = 0; i < points.Length; i++) uv[i] = new Vector2(points[i].x, points[i].z) / 5f;
                courtTileMesh = new Mesh { name = "Shared courtyard tile", vertices = points, uv = uv,
                    triangles = new[] { 0, 1, 2, 0, 2, 3 } };
                courtTileMesh.RecalculateNormals();
            }
            var surface = Art.Empty("Sandstone paving", tile);
            surface.AddComponent<MeshFilter>().sharedMesh = courtTileMesh;
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void CourtyardProps(Transform parent)
        {
            int bakerySide = RegionProfile.Current.BakerySide;
            Cottage(parent, new Vector3(bakerySide == -1 ? -16.6f : -11.9f, 0, -5.2f), -18f, Art.Hex("#A24D37"));
            Cottage(parent, new Vector3(bakerySide == 1 ? 15.8f : 12.2f, 0, 0.8f), 24f, Art.Hex("#53756C"));
            Cottage(parent, new Vector3(-17.5f, 0, -16.2f), -25f, Art.Hex("#805140"));
            Cottage(parent, new Vector3(17.5f, 0, -16.4f), 22f, Art.Hex("#A45A42"));

            string flag = RegionProfile.Theme == RegionTheme.Forest || RegionProfile.Theme == RegionTheme.Ice
                ? "bannerGreen" : "bannerRed";
            Art.Model("Kenney/Town/" + flag, parent, new Vector3(-8.8f, 0f, 3.1f), 2.1f, -7f);
            Art.Model("Kenney/Town/" + flag, parent, new Vector3(7.8f, 0f, 4.9f), 2.1f, 14f);
            // Props sit along the edges; the village floor belongs to the stations (see Balance.RegionLayouts).
            Art.Model("Kenney/Town/fence", parent, new Vector3(9.8f, 0, 4.6f), 2.8f, 12f, true);
            Art.Model("Kenney/Town/fence", parent, new Vector3(-9.7f, 0, 4.5f), 2.8f, -12f, true);
            // Big rocks stand beyond the side hunting grounds so the way in stays open.
            Art.Model("Kenney/Nature/rock_largeC", parent, new Vector3(-29.0f, 0, 10.5f), 2.8f, 30f);
            Art.Model("Kenney/Nature/rock_largeA", parent, new Vector3(28.8f, 0, 11.5f), 2.3f, 214f);
            Art.Model("Kenney/Nature/rock_largeC", parent, new Vector3(29.4f, 0, 19f), 3.5f, 72f);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 9; i++)
                {
                    float x = side * (10.9f + 0.42f * Mathf.Sin(i * 2.6f));
                    float z = -11.8f + i * 2.1f;
                    if (side == bakerySide && z >= Balance.BakeryCourtSouth - 0.5f
                        && z <= Balance.BakeryCourtNorth + 0.5f) continue;
                    float size = 0.4f + (i % 3) * 0.13f;
                    Art.Model("Kenney/Nature/" + (i % 3 == 0 ? "plant_bush" : "grass_large"),
                        parent, new Vector3(x, 0, z), size, i * 42f);
                }
            }
        }

        private static void Cottage(Transform parent, Vector3 pos, float yaw, Color shingles)
        {
            var house = Art.Empty("Timber cottage", parent, pos).transform;
            house.localRotation = Quaternion.Euler(0, yaw, 0);
            VillageNavigation.Block(house, Balance.CottageFootprint.x, Balance.CottageFootprint.y);
            Box("Stone footings", house, new Vector3(0, 0.25f, 0), new Vector3(3.4f, 0.5f, 2.75f), Sandstone);
            Box("Plaster", house, new Vector3(0, 1.19f, 0), new Vector3(3.1f, 1.9f, 2.48f), Art.Hex("#DAB38B"));
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Corner post", house, new Vector3(side * 1.45f, 1.3f, -1.18f), new Vector3(0.18f, 1.9f, 0.18f), Timber);
                Box("Roof", house, new Vector3(side * 0.90f, 2.60f, 0), new Vector3(2.28f, 0.24f, 3.15f), shingles,
                    Quaternion.Euler(0, 0, -side * 32f));
                for (int i = 1; i < 5; i++)
                {
                    float x = side * (i * 0.37f);
                    Box("Roof seam", house, new Vector3(x, 3.24f - i * 0.23f, 0), new Vector3(0.056f, 0.06f, 3.15f),
                        Color.Lerp(shingles, Timber, 0.34f), Quaternion.Euler(0, 0, -side * 32f));
                }
                Box("Window", house, new Vector3(side * 0.94f, 1.33f, -1.27f), new Vector3(0.6f, 0.67f, 0.16f), Timber);
                Box("Glass", house, new Vector3(side * 0.94f, 1.33f, -1.37f), new Vector3(0.43f, 0.48f, 0.05f), Art.Hex("#F2BD74"));
                Box("Mullion", house, new Vector3(side * 0.94f, 1.33f, -1.4f), new Vector3(0.065f, 0.52f, 0.045f), Timber);
            }
            Box("Window beam", house, new Vector3(0, 1.76f, -1.23f), new Vector3(3.0f, 0.13f, 0.16f), Timber);
            Box("Door", house, new Vector3(0, 0.93f, -1.25f), new Vector3(0.73f, 1.38f, 0.14f), HoneyWood);
            Box("Sill", house, new Vector3(0, 0.22f, -1.33f), new Vector3(0.91f, 0.18f, 0.55f), Sandstone);
            Box("Ridge cap", house, new Vector3(0, 3.28f, 0), new Vector3(0.23f, 0.19f, 3.24f), Color.Lerp(shingles, Timber, 0.23f));
            Box("Chimney", house, new Vector3(0.72f, 3.02f, 0.61f), new Vector3(0.36f, 1.14f, 0.43f), DarkStone);
            Box("Chimney cap", house, new Vector3(0.72f, 3.62f, 0.61f), new Vector3(0.50f, 0.16f, 0.54f), Sandstone);
        }

        public static void MarketStall(Transform parent, string signKey, Color awning, Texture2D signIcon = null)
        {
            Box("Counter stone base", parent, new Vector3(0, 0.22f, 0.08f), new Vector3(2.82f, 0.44f, 1.34f), DarkStone);
            Box("Wooden counter", parent, new Vector3(0, 0.54f, 0.08f), new Vector3(2.80f, 0.63f, 1.30f), HoneyWood);
            Box("Counter top", parent, new Vector3(0, 0.89f, 0.08f), new Vector3(3.10f, 0.16f, 1.58f), Art.Hex("#CC935E"));
            Box("Brass trim", parent, new Vector3(0, 0.78f, -0.63f), new Vector3(2.92f, 0.071f, 0.10f), Art.Hex("#D7AB66"));
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Rear post", parent, new Vector3(side * 1.33f, 1.33f, 0.70f), new Vector3(0.20f, 2.66f, 0.21f), Timber);
                Box("Front post", parent, new Vector3(side * 1.40f, 1.10f, -0.30f), new Vector3(0.15f, 2.20f, 0.17f), Timber);
            }
            Box("Crossbar", parent, new Vector3(0, 2.39f, 0.67f), new Vector3(3.03f, 0.15f, 0.14f), HoneyWood);

            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4) * 0.34f;
                Color cloth = i % 3 == 1 ? Linen : awning;
                Box("Awning canvas", parent, new Vector3(x, 2.42f, 0.26f), new Vector3(0.35f, 0.08f, 1.16f), cloth,
                    Quaternion.Euler(-19f, 0, 0));
                Box("Scalloped valance", parent, new Vector3(x, 2.16f, -0.27f), new Vector3(0.35f, 0.22f, 0.07f), cloth);
            }

            var sign = Ui.WorldCanvas(parent, new Vector3(0, 2.93f, -0.22f), new Vector2(360, 76), 0.0082f);
            sign.gameObject.AddComponent<Billboard>();
            Ui.Image(sign.transform, Sprites.RoundRect, Art.Hex("#D7AB66"), Vector2.zero, new Vector2(354, 66));
            Ui.Image(sign.transform, Sprites.RoundRect, Timber, Vector2.zero, new Vector2(342, 54));
            Ui.Image(sign.transform, Sprites.Of(signIcon != null ? signIcon : Sprites.KebabIcon), Color.white, new Vector2(-132, 0), new Vector2(45, 45));
            Ui.Label(sign.transform, Loc.T(signKey), 29, Art.Hex("#FFF1D2"), new Vector2(21, 0), new Vector2(285, 55));
        }

        public static void ExpandCourtyard(Transform parent)
        {
            int side = RegionProfile.Current.BakerySide;
            float outer = Balance.BakeryCourtEdge;
            float inner = World.MaxX - 0.4f;
            float north = Balance.BakeryCourtNorth;
            float south = Balance.BakeryCourtSouth;
            var edges = new[]
            {
                new Vector2(side * inner, south), new Vector2(side * inner, north), new Vector2(side * outer, north),
                new Vector2(side * (outer + 0.45f), north - 0.45f), new Vector2(side * (outer + 0.45f), south + 0.45f),
                new Vector2(side * outer, south)
            };
            if (side < 0) System.Array.Reverse(edges);
            var court = parent.GetComponentInChildren<CourtyardTiles>();
            Patch(parent, "Bakery courtyard", court != null ? court.Surface : paving, 0.019f, 5f, edges);
            float borderX = side * (outer + 0.32f);
            var trim = Art.Hex("#A58762");
            Box("Outer stone edging", parent, new Vector3(borderX, 0.02f, (north + south) * 0.5f),
                new Vector3(0.23f, 0.10f, north - south - 0.75f), trim);
            float sideWidth = outer - inner;
            float edgeMidpoint = side * (inner + sideWidth * 0.5f);
            Box("North stone edging", parent, new Vector3(edgeMidpoint, 0.02f, north - 0.07f),
                new Vector3(sideWidth, 0.1f, 0.23f), trim);
            Box("South stone edging", parent, new Vector3(edgeMidpoint, 0.02f, south + 0.07f),
                new Vector3(sideWidth, 0.1f, 0.23f), trim);
            Art.Model("Kenney/Town/lantern", parent, new Vector3(side * (outer - 0.55f), 0f, north - 0.8f), 1.9f);
        }

        public static void DoughTable(Transform parent)
        {
            Box("Dough worktop", parent, new Vector3(0f, 0.73f, 0f), new Vector3(1.38f, 0.16f, 0.82f), HoneyWood);
            for (int side = -1; side <= 1; side += 2)
                Box("Bench trestle", parent, new Vector3(side * 0.48f, 0.32f, 0f), new Vector3(0.22f, 0.65f, 0.56f), Timber);
        }

        public static void StoneOven(Transform parent)
        {
            Box("Stone oven plinth", parent, new Vector3(0f, 0.44f, 0f), new Vector3(2.25f, 0.88f, 1.72f), DarkStone);
            Box("Bread shelf", parent, new Vector3(0f, 0.88f, -0.57f), new Vector3(2.23f, 0.15f, 0.59f), Sandstone);
            Art.Prim(PrimitiveType.Sphere, parent, new Vector3(0f, 1.30f, 0.35f), new Vector3(2.15f, 1.15f, 1.25f),
                Art.Hex("#B39075"));
            Box("Mouth shadow", parent, new Vector3(0f, 1.16f, -0.28f), new Vector3(0.94f, 0.43f, 0.18f), Art.Hex("#35251E"));
            Art.Prim(PrimitiveType.Cylinder, parent, new Vector3(0.65f, 1.83f, 0.42f), new Vector3(0.32f, 0.45f, 0.32f),
                DarkStone);
        }

        public static void Hearth(Transform parent, bool adana)
        {
            Color clay = Art.Hex(adana ? "#A14436" : "#9B5948");
            Box("Stone plinth", parent, new Vector3(0, 0.15f, 0), new Vector3(2.34f, 0.30f, 1.22f), DarkStone);
            Box("Oven masonry", parent, new Vector3(0, 0.46f, 0), new Vector3(2.12f, 0.57f, 1.06f), clay);
            Box("Front rim", parent, new Vector3(0, 0.83f, -0.51f), new Vector3(2.30f, 0.17f, 0.20f), Sandstone);
            Box("Rear rim", parent, new Vector3(0, 0.83f, 0.51f), new Vector3(2.30f, 0.17f, 0.20f), Sandstone);
            Box("Firebox", parent, new Vector3(0, 0.52f, -0.56f), new Vector3(0.77f, 0.43f, 0.14f), Art.Hex("#3D2C27"));
            Box("Firebox ember", parent, new Vector3(0, 0.39f, -0.64f), new Vector3(0.54f, 0.09f, 0.07f), Art.Hex("#C4693D"));
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Side rim", parent, new Vector3(side * 1.05f, 0.83f, 0), new Vector3(0.20f, 0.17f, 0.92f), Sandstone);
                Color brick = Color.Lerp(clay, Sandstone, 0.24f);
                Box("Brick corner", parent, new Vector3(side * 0.83f, 0.47f, -0.54f), new Vector3(0.38f, 0.18f, 0.08f), brick);
                Box("Side brick", parent, new Vector3(side * 1.06f, 0.57f, 0.05f), new Vector3(0.11f, 0.16f, 0.51f), brick);
                Box("Serving ledge", parent, new Vector3(0, 0.85f, side * 0.73f), new Vector3(2.12f, 0.13f, 0.47f), HoneyWood);
            }

            Art.Prim(PrimitiveType.Cylinder, parent, new Vector3(0.86f, 1.24f, 0.25f), new Vector3(0.32f, 0.32f, 0.32f), DarkStone);
            Art.Prim(PrimitiveType.Cylinder, parent, new Vector3(0.86f, 1.80f, 0.25f), new Vector3(0.21f, 0.54f, 0.21f), Art.Hex("#513B35"));
            Art.Prim(PrimitiveType.Cylinder, parent, new Vector3(0.86f, 2.24f, 0.25f), new Vector3(0.28f, 0.05f, 0.28f), Art.Hex("#A87353"));
        }

        private static void Box(string name, Transform parent, Vector3 pos, Vector3 size, Color color, Quaternion? rotation = null)
        {
            var go = Art.Empty(name, parent, pos);
            go.transform.localScale = size;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = bevel != null ? bevel : bevel = BeveledBox();
            go.AddComponent<MeshRenderer>().sharedMaterial = Art.Lit(color);
        }

        private static Material Surface(string name, Color tint)
        {
            var material = Art.LitInstance(tint);
            material.name = name + " ground";
            material.SetFloat("_Smoothness", 0f);
            var texture = Resources.Load<Texture2D>("Village/" + name);
            if (texture != null)
            {
                texture.wrapMode = TextureWrapMode.Repeat;
                texture.anisoLevel = 4;
                material.SetTexture("_BaseMap", texture);
            }
            return material;
        }

        private static void Patch(Transform parent, string name, Material material, float height, float tile, Vector2[] points)
        {
            var vertices = new Vector3[points.Length];
            var triangles = new List<int>();
            for (int i = 0; i < points.Length; i++)
            {
                vertices[i] = new Vector3(points[i].x, height, points[i].y);
                if (i > 1) triangles.AddRange(new[] { 0, i - 1, i });
            }
            MeshObject(name, parent, vertices, triangles.ToArray(), material, tile);
        }

        private static void MeshObject(string name, Transform parent, Vector3[] vertices, int[] triangles, Material material, float tile)
        {
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) uv[i] = new Vector2(vertices[i].x, vertices[i].z) / tile;
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles, uv = uv };
            mesh.RecalculateNormals();
            var go = Art.Empty(name, parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Mesh BeveledBox()
        {
            // Adjacent faces have separate normals so the chamfer catches light like a carved edge.
            Vector2[] outline =
            {
                new Vector2(-0.38f, -0.50f), new Vector2(-0.50f, -0.38f), new Vector2(-0.50f, 0.38f),
                new Vector2(-0.38f, 0.50f), new Vector2(0.38f, 0.50f), new Vector2(0.50f, 0.38f),
                new Vector2(0.50f, -0.38f), new Vector2(0.38f, -0.50f)
            };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float[] levels = { -0.5f, -0.38f, 0.38f, 0.5f };
            float[] widths = { 0.79f, 1f, 1f, 0.79f };
            Vector3 At(int corner, int ring)
            {
                Vector2 p = outline[corner] * widths[ring];
                return new Vector3(p.x, levels[ring], p.y);
            }
            for (int ring = 0; ring < levels.Length - 1; ring++)
            {
                for (int i = 0; i < outline.Length; i++)
                {
                    int next = (i + 1) % outline.Length;
                    int offset = vertices.Count;
                    vertices.Add(At(i, ring));
                    vertices.Add(At(next, ring));
                    vertices.Add(At(next, ring + 1));
                    vertices.Add(At(i, ring + 1));
                    triangles.AddRange(new[] { offset, offset + 1, offset + 2, offset, offset + 2, offset + 3 });
                }
            }
            for (int ring = 0; ring < levels.Length; ring += levels.Length - 1)
            {
                int offset = vertices.Count;
                for (int i = 0; i < outline.Length; i++) vertices.Add(At(i, ring));
                for (int i = 1; i < outline.Length - 1; i++)
                    triangles.AddRange(ring == 0 ? new[] { offset, offset + i + 1, offset + i } : new[] { offset, offset + i, offset + i + 1 });
            }
            var mesh = new Mesh { name = "Carved bevel" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }

    internal sealed class CourtyardTiles : MonoBehaviour
    {
        public Material Surface;
        private readonly HashSet<Vector2Int> placed = new HashSet<Vector2Int>();

        public void Initial()
        {
            Reveal(World.CounterPos, false);
            Reveal(World.GrillPos[0], false);
        }

        public void MatchRegionalSurface()
        {
            var tile = GetComponentInChildren<MeshRenderer>();
            if (tile != null) Surface = tile.sharedMaterial;
        }

        public void Reveal(Vector3 location, bool animate)
        {
            float size = Balance.CourtyardTileSize;
            int cx = Mathf.RoundToInt(location.x / size);
            int cz = Mathf.RoundToInt(location.z / size);
            int sequence = 0;
            for (int z = cz - 1; z <= cz + 1; z++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var point = new Vector2Int(x, z);
                if (Mathf.Abs(x * size) > World.MaxX || z * size < World.MinZ || z * size >= World.WallZ || !placed.Add(point))
                    continue;
                var tile = Art.Empty("Courtyard tile", transform, new Vector3(x * size, 0.006f, z * size)).transform;
                VillageArt.CourtyardTile(tile, Surface);
                if (animate) Tween.ScaleIn(tile, Vector3.one, 0.36f, 0.045f * sequence++);
            }
        }
    }

    internal sealed class CourtyardLocal : MonoBehaviour
    {
        private static readonly Vector3[] Stops =
        {
            new Vector3(-8.4f, 0f, 2.5f), new Vector3(-4.5f, 0f, 2f), new Vector3(2.15f, 0f, 2.65f),
            new Vector3(6.7f, 0f, 3.7f), new Vector3(8f, 0f, -5.5f), new Vector3(2.0f, 0f, -10.5f)
        };
        private Walker walk;
        private float next;
        private int stop;

        public static void Populate(Transform parent)
        {
            for (int i = 0; i < Balance.CourtyardLocals; i++)
            {
                int index = i * 2 % Stops.Length;
                var local = Art.Empty("Village local", parent, Stops[index]).AddComponent<CourtyardLocal>();
                local.stop = index;
                local.next = Time.time + 1f + i * 1.65f;
                local.walk = local.gameObject.AddComponent<Walker>();
                local.walk.Speed = Balance.CourtyardLocalSpeed;
                local.walk.Rig = Rig.Character(local.transform, RegionProfile.Current.Local(i), 1.44f, i == 0 ? Hat.Cap : Hat.None);
            }
        }

        private void Update()
        {
            if (Time.time < next || !walk.Arrived) return;
            var player = Game.I.Player.transform.position;
            if ((transform.position - player).sqrMagnitude < 12f)
            {
                walk.Face(player);
                walk.Rig.Act("interact-right");
            }
            stop = (stop + 1) % Stops.Length;
            walk.GoTo(Stops[stop], 0.3f);
            next = Time.time + Balance.CourtyardLocalPause;
        }
    }
}
