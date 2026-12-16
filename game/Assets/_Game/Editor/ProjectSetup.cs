using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DragonKebab.EditorTools
{
    // One-shot project configuration, safe to run again:
    //   Unity.exe -batchmode -quit -projectPath game -executeMethod DragonKebab.EditorTools.ProjectSetup.Run
    public static class ProjectSetup
    {
        public const string BundleId = "com.taopato.dragonkebab";
        public const string ProductName = "Dragon Kebab";
        public const string Version = "1.0.0";
        public const int AndroidVersionCode = 2;
        public const string ScenePath = "Assets/_Game/Scenes/Main.unity";
        private const string RenderFolder = "Assets/_Game/Rendering";
        private const string MaterialFolder = "Assets/_Game/Resources/Materials";

        [MenuItem("Ejderha/Kurulum (URP, oyuncu ayarları, sahne)")]
        public static void Run()
        {
            ConfigureUrp();
            CreateMaterials();
            ConfigurePlayer();
            ApplyIcon();
            EnsureScene();
            foreach (var folder in new[] { "Kenney", "Weapons", "Cars", "Animated" })
                if (AssetDatabase.IsValidFolder("Assets/_Game/Resources/" + folder))
                    AssetDatabase.ImportAsset("Assets/_Game/Resources/" + folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AnimatedImporter.BuildControllers();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Dragon Kebab projesi hazır.");
        }

        // Game font: Titan One (SIL OFL) in Resources/Fonts. Its .meta lists Inter Black (SIL OFL) as the
        // fallback font, which draws the glyphs Titan One lacks (capital dotted I, arrows).

        private static void ConfigureUrp()
        {
            Directory.CreateDirectory(RenderFolder);
            AssetDatabase.Refresh();
            string rendererPath = RenderFolder + "/DragonRenderer.asset";
            string pipelinePath = RenderFolder + "/DragonURP.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 4;
            pipeline.renderScale = 1f;
            pipeline.mainLightShadowmapResolution = 2048;
            pipeline.shadowDistance = 45f;
            pipeline.shadowCascadeCount = 1;
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            string volumePath = "Assets/_Game/Resources/DragonVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, volumePath);
            }
            if (!profile.TryGet(out ColorAdjustments color))
            {
                color = profile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(color, profile);
            }
            color.postExposure.Override(0f);
            color.saturation.Override(0f);
            color.contrast.Override(4f);
            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(true);
                AssetDatabase.AddObjectToAsset(vignette, profile);
            }
            vignette.intensity.Override(0.18f);
            EditorUtility.SetDirty(profile);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
        }

        private static void CreateMaterials()
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader particle = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            var litMat = MakeMaterial("Lit", lit);
            litMat.SetFloat("_Smoothness", 0.15f);
            BaseShaderGUI.SetMaterialKeywords(litMat);

            MakeMaterial("Unlit", unlit);

            var transparent = MakeMaterial("UnlitTransparent", unlit);
            SetTransparent(transparent);

            Texture2D soft = SoftCircleTexture();
            var particles = MakeMaterial("Particle", particle);
            particles.SetTexture("_BaseMap", soft);
            SetTransparent(particles);
            AssetDatabase.SaveAssets();
        }

        private static Material MakeMaterial(string name, Shader shader)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            BaseShaderGUI.SetMaterialKeywords(m);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        private static Texture2D SoftCircleTexture()
        {
            string path = "Assets/_Game/Resources/Materials/soft.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Taopato";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 1170;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = true;
        }

        public const string IconPath = "Assets/_Game/Icon/icon.png";

        // Procedural 1024 icon: warm gradient, a fat kebab skewer and a little dragon flame.
        public static void ApplyIcon()
        {
            if (!File.Exists(IconPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
                const int n = 1024;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var px = new Color[n * n];
                Color top = new Color(1f, 0.62f, 0.22f), bottom = new Color(0.86f, 0.2f, 0.16f);
                Vector2 dir = new Vector2(0.707f, 0.707f), perp = new Vector2(-0.707f, 0.707f);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2(x / (float)n - 0.5f, y / (float)n - 0.5f);
                    Color c = Color.Lerp(bottom, top, y / (float)n);
                    float glow = Mathf.Clamp01(1f - p.magnitude * 1.6f);
                    c = Color.Lerp(c, new Color(1f, 0.85f, 0.45f), glow * 0.45f);
                    // Flame behind the skewer.
                    Vector2 f = p - new Vector2(0.0f, -0.08f);
                    float flame = f.x * f.x * 9f + Mathf.Max(0f, -f.y) * 1.2f - Mathf.Max(0f, f.y) * 0.25f;
                    if (flame < 0.09f && f.y > -0.42f) c = Color.Lerp(c, new Color(1f, 0.95f, 0.55f), 0.7f);
                    float along = Vector2.Dot(p, dir), across = Mathf.Abs(Vector2.Dot(p, perp));
                    if (across < 0.022f && Mathf.Abs(along) < 0.44f) c = new Color(0.55f, 0.38f, 0.22f);
                    float[] centers = { -0.22f, -0.02f, 0.18f };
                    for (int i = 0; i < 3; i++)
                    {
                        float d = Vector2.Distance(new Vector2(along, across), new Vector2(centers[i], 0f));
                        if (d < 0.105f) c = d < 0.085f ? new Color(0.62f, 0.27f, 0.12f) : new Color(0.32f, 0.12f, 0.06f);
                        if (d < 0.045f && d > 0.02f) c = new Color(0.78f, 0.4f, 0.2f);
                    }
                    float pep = Vector2.Distance(new Vector2(along, across), new Vector2(0.34f, 0f));
                    if (pep < 0.06f) c = new Color(0.25f, 0.65f, 0.18f);
                    float tom = Vector2.Distance(new Vector2(along, across), new Vector2(-0.38f, 0f));
                    if (tom < 0.055f) c = new Color(0.9f, 0.15f, 0.12f);
                    c.a = 1f;
                    px[y * n + x] = c;
                }
                tex.SetPixels(px);
                tex.Apply();
                File.WriteAllBytes(IconPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(IconPath);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            if (importer != null && (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None))
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
