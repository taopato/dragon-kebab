using UnityEditor;
using UnityEngine;

namespace DragonKebab.EditorTools
{
    // Kenney FBX files: no colliders/cameras/lights/animation, materials converted to URP Lit with their colours.
    public sealed class KenneyImporter : AssetPostprocessor
    {
        private bool IsKenney => assetPath.StartsWith("Assets/_Game/Resources/Kenney/") || assetPath.StartsWith("Assets/_Game/Resources/Weapons/") || assetPath.StartsWith("Assets/_Game/Resources/Cars/");

        private void OnPreprocessModel()
        {
            if (!IsKenney) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.addCollider = false;
            importer.importCameras = false;
            importer.importLights = false;
            // Runtime static batching needs CPU access only for the small permanent flora.
            importer.isReadable = assetPath.StartsWith("Assets/_Game/Resources/Kenney/Nature/")
                && System.Array.IndexOf(World.GroundFloraModels, System.IO.Path.GetFileNameWithoutExtension(assetPath)) >= 0;
        }

        // Kenney's nature/town palette is teal and orange; this game wants warm greens, browns and greys.
        private static readonly System.Collections.Generic.Dictionary<string, string> Palette = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Nature/leafsgreen", "#62AE4B" }, { "Nature/leafsdark", "#3F8A45" }, { "Nature/grass", "#74B957" },
            { "Nature/stone", "#ABA9A2" }, { "Nature/dirt", "#968672" }, { "Nature/wood", "#B07A4F" },
            { "Nature/woodbark", "#8A5A3B" }, { "Nature/woodbarkdark", "#6E4630" }, { "Nature/wooddark", "#7A4E33" },
            { "Nature/woodinner", "#E9CDA4" }, { "Nature/_defaultmat", "#F2EEE6" },
            { "Town/roof", "#4E6E8E" }, { "Town/stone", "#BDB6A8" }, { "Town/stonedark", "#948D80" },
            { "Town/wood", "#B07A4F" }, { "Town/wooddark", "#7A4E33" }, { "Town/water", "#62C6EE" },
        };

        private void OnPostprocessMaterial(Material material)
        {
            if (!IsKenney) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            Color color = material.HasProperty("_Color") ? material.color : Color.white;
            Texture texture = material.HasProperty("_MainTex") ? material.mainTexture : null;
            if (texture == null)
            {
                // Castle-kit characters reference a PNG next to the FBX with the model's name.
                string folder = System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/');
                string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + name + ".png");
            }
            string folder2 = assetPath.Split('/')[4];
            if (Palette.TryGetValue(folder2 + "/" + material.name.ToLowerInvariant(), out string hex) && ColorUtility.TryParseHtmlString(hex, out Color mapped))
                color = mapped;
            material.shader = shader;
            material.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 1f));
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_Metallic", 0f);
        }
    }
}
