using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DragonKebab.EditorTools
{
    // Animated FBX (Quaternius monsters/knight, Kenney mini characters): Generic rig, looping locomotion clips,
    // URP Lit materials, and one generated AnimatorController per model with a state per clip.
    public sealed class AnimatedImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Game/Resources/Animated";
        private bool IsAnimated => assetPath.StartsWith(Folder + "/") && assetPath.EndsWith(".fbx");

        private static readonly string[] Looping = { "idle", "walk", "run", "fly", "sprint", "static" };

        private void OnPreprocessModel()
        {
            if (!IsAnimated) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.addCollider = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.optimizeGameObjects = false;
        }

        private void OnPreprocessAnimation()
        {
            if (!IsAnimated) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                c.name = ShortName(c.name);
                string lower = c.name.ToLowerInvariant();
                c.loopTime = Looping.Any(lower.Contains) && !lower.Contains("jump");
            }
            importer.clipAnimations = clips;
        }

        // "DragonArmature|Dragon_Flying" -> "Flying"; "Armature|Velociraptor_Run" -> "Run"; "HumanArmature|Idle" -> "Idle".
        public static string ShortName(string clip)
        {
            string n = clip;
            int bar = n.LastIndexOf('|');
            if (bar >= 0) n = n.Substring(bar + 1);
            foreach (var prefix in new[] { "Dragon_", "Velociraptor_", "Trex_", "TRex_", "Apatosaurus_", "Parasaurolophus_", "Stegosaurus_", "Triceratops_", "Bat_" })
                if (n.StartsWith(prefix)) n = n.Substring(prefix.Length);
            return n;
        }

        private void OnPostprocessMaterial(Material material)
        {
            if (!IsAnimated) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            Color color = material.HasProperty("_Color") ? material.color : Color.white;
            Texture texture = material.HasProperty("_MainTex") ? material.mainTexture : null;
            if (texture == null && Path.GetFileName(assetPath).StartsWith("character-"))
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/colormap.png");
            material.shader = shader;
            material.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 1f));
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", 0.15f);
            material.SetFloat("_Metallic", 0f);
        }

        // Builds <model>_ctrl.controller next to every animated FBX and logs clips, bones and materials.
        public static void BuildControllers() => BuildControllers(false);

        // Batch entry: imports new FBX files and builds only the controllers that do not exist yet.
        public static void BuildMissingControllers()
        {
            AssetDatabase.ImportAsset(Folder, ImportAssetOptions.ImportRecursive);
            BuildControllers(true);
        }

        private static void BuildControllers(bool onlyMissing)
        {
            foreach (string path in Directory.GetFiles(Folder, "*.fbx"))
            {
                string assetPath = path.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(assetPath);
                var clips = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
                string ctrlPath = Folder + "/" + name + "_ctrl.controller";
                if (clips.Count == 0) continue;
                if (onlyMissing && File.Exists(ctrlPath)) continue;
                AssetDatabase.DeleteAsset(ctrlPath);
                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                var sm = ctrl.layers[0].stateMachine;
                AnimatorState first = null, idle = null;
                foreach (var clip in clips)
                {
                    var st = sm.AddState(clip.name);
                    st.motion = clip;
                    if (first == null) first = st;
                    if (clip.name == "Idle" || (idle == null && clip.name == "Flying")) idle = st;
                }
                first = idle ?? first;
                sm.defaultState = first;
                EditorUtility.SetDirty(ctrl);

                var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                string bones = string.Join(",", go.GetComponentsInChildren<Transform>(true).Select(t => t.name).Take(70));
                string mats = string.Join(",", go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name + "#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_BaseColor"))).Distinct());
                Debug.Log("[Anim] " + name + " clips=" + string.Join(",", clips.Select(c => c.name + (c.isLooping ? "*" : "") + ":" + c.length.ToString("0.00"))) + " bones=" + bones + " mats=" + mats);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
