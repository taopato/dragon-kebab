using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DragonKebab
{
    // Boots the whole game from code into the empty Main scene.
    public sealed class Game : MonoBehaviour
    {
        public static Game I;
        public static DevArgs Dev;

        public Economy Economy;
        public SaveData Save;
        public Player Player;
        public Counter Counter;
        public readonly List<Grill> Grills = new List<Grill>();
        public UnlockManager Unlocks;
        public WaveManager Waves;
        public ForestSpawner Forest;
        public Gate Gate;
        public Barracks Barracks;
        public Hud Hud;
        public Camera Cam;
        public Tutorial Tutorial;

        private float saveTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (I != null || SceneManager.GetActiveScene().name != "Main") return;
            new GameObject("Game").AddComponent<Game>();
        }

        private void Awake()
        {
            I = this;
            Dev = DevArgs.Parse();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = Dev.TimeScale;
            Save = Dev.Fresh ? new SaveData() : SaveData.Load();
            if (Dev.Money > 0) Save.money = Dev.Money;
            Economy = new Economy(Save.money);
            Sfx.Init(gameObject);
            Sfx.Muted = Dev.Mute;

            SetupCameraAndLight();
            var root = new GameObject("World").transform;
            World.BuildScenery(root);

            Counter = Counter.Create(root, World.CounterPos);
            for (int i = 0; i < World.GrillPos.Length; i++)
            {
                var g = Grill.Create(root, World.GrillPos[i]);
                Grills.Add(g);
                if (i > 0) g.gameObject.SetActive(false);
            }
            Gate = Gate.Create(root, World.GatePos);
            Barracks = Barracks.Create(root, World.BarracksPos);
            Barracks.gameObject.SetActive(false);

            Player = Player.Create(World.PlayerStart);
            Forest = new GameObject("Forest").AddComponent<ForestSpawner>();
            Waves = new GameObject("Waves").AddComponent<WaveManager>();
            Hud = Hud.Create();
            Unlocks = new GameObject("Unlocks").AddComponent<UnlockManager>();
            DefineUnlocks(root);
            Unlocks.RestoreAll();
            Tutorial = Tutorial.Create();
            Economy.Changed += m => Save.money = m;
            if (Dev.Autoplay) gameObject.AddComponent<AutoPilot>();
            if (Dev.UnlockAll) Tween.Delay(0.2f, () => { foreach (var d in Unlocks.Defs) if (!Unlocks.IsUnlocked(d.Id)) Unlocks.Complete(d); });
            gameObject.AddComponent<DevRunner>();
        }

        private void DefineUnlocks(Transform root)
        {
            var u = Unlocks;
            u.Add("grill2", "2. Izgara", 30, World.GrillPos[1], a => Show(Grills[1].gameObject, a));
            u.Add("tower1", "Okçu Kulesi", 60, World.TowerPos[0] + new Vector3(0, 0, -1.6f), a =>
            {
                Show(Tower.Create(root, World.TowerPos[0]).gameObject, a);
                Waves.Enable(a);
                Forest.Whelps = Balance.ForestWhelps;
            });
            u.Add("bag1", "Büyük Sırt Sepeti", 50, new Vector3(-8.6f, 0, -2.6f), a => Player.Capacity = 10);
            u.Add("cashier", "Kasiyer", 80, World.CounterPos + new Vector3(2.4f, 0, 1.8f), a =>
            {
                Counter.CashierHired = true;
                var g = new GameObject("Cashier");
                g.transform.position = World.CounterPos + new Vector3(0.6f, 0, 1.15f);
                g.transform.rotation = Quaternion.Euler(0, 180f, 0);
                Rig.Human(g.transform, Art.Hex("#FFFFFF"), Art.Hex("#263238"), Art.Hex("#E0AC69"), Hat.Fez, true, 0.95f);
                if (a) Tween.ScaleIn(g.transform, Vector3.one);
            });
            u.Add("wall", "Sur ve Kapı", 120, new Vector3(0, 0, World.WallZ - 2.2f), a =>
            {
                Show(World.BuildWall(root), a);
                Gate.Build(a);
            });
            u.Add("cook", "Aşçı", 150, new Vector3(1.0f, 0, -6.4f), a => Cook.Create(new Vector3(1.0f, 0, -5.2f)));
            u.Add("barracks", "Kışla", 250, World.BarracksPos + new Vector3(0, 0, -2.6f), a =>
            {
                Show(Barracks.gameObject, a);
                Barracks.Recruit(a);
            });
            u.Add("tower2", "2. Okçu Kulesi", 200, World.TowerPos[1] + new Vector3(0, 0, -1.6f), a => Show(Tower.Create(root, World.TowerPos[1]).gameObject, a));
            u.Add("grill3", "3. Izgara", 300, World.GrillPos[2], a => Show(Grills[2].gameObject, a));
            u.Add("soldier2", "Savaşçı +1", 220, World.BarracksPos + new Vector3(2.4f, 0, -2.6f), a => Barracks.Recruit(a));
            u.Add("bag2", "Dev Sırt Sepeti", 280, new Vector3(-8.6f, 0, -2.6f), a => Player.Capacity = 14);
            u.Add("grillspeed", "Hızlı Kömür", 350, new Vector3(4.4f, 0, 1.2f), a => { foreach (var g in Grills) g.Speed = 1.5f; });
            u.Add("soldier3", "Savaşçı +1", 400, World.BarracksPos + new Vector3(2.4f, 0, -2.6f), a => Barracks.Recruit(a));
        }

        private static void Show(GameObject g, bool animate)
        {
            Vector3 scale = g.transform.localScale;
            g.SetActive(true);
            if (animate) Tween.ScaleIn(g.transform, scale, 0.5f);
        }

        private void SetupCameraAndLight()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Art.Hex("#9ED7F0");
            Cam.nearClipPlane = 0.3f;
            Cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            camGo.AddComponent<CameraFollow>();

            var profile = Resources.Load<VolumeProfile>("DragonVolume");
            if (profile != null)
            {
                var vol = new GameObject("Volume").AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = profile;
            }

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Art.Hex("#FFF1D8");
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Art.Hex("#9FB8CC");
            RenderSettings.ambientEquatorColor = Art.Hex("#A8A290");
            RenderSettings.ambientGroundColor = Art.Hex("#5E6B50");
        }

        public Grill EmptiestGrill()
        {
            Grill best = null;
            int least = int.MaxValue;
            foreach (var g in Grills)
                if (g.isActiveAndEnabled && !g.Input.IsFull && g.Input.Count < least) { least = g.Input.Count; best = g; }
            return best;
        }

        public void SaveNow()
        {
            if (Dev.Fresh) return;
            Save.money = Economy.Money;
            try { Save.Write(); } catch (System.Exception e) { Debug.LogWarning("[Save] " + e.Message); }
        }

        public void ResetProgress()
        {
            if (!Dev.Fresh) new SaveData().Write();
            SceneManager.sceneLoaded += Reboot;
            SceneManager.LoadScene(0);
        }

        private static void Reboot(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Reboot;
            new GameObject("Game").AddComponent<Game>();
        }

        private void Update()
        {
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer > 5f) { saveTimer = 0f; SaveNow(); }
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveNow(); }
        private void OnApplicationQuit() => SaveNow();
        private void OnDestroy() { if (I == this) I = null; }
    }
}
