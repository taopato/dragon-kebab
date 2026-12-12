using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace DragonKebab
{
    // Command-line switches for automated test runs and screenshots (Windows build):
    //   --fresh --autoplay --mute --unlock-all --timescale 3 --money 500 --shot path.png@12 --quit-after 40 --player x,z
    //   --lang tr|en --weapon 2 --wave-at 5 --boss --spawn Brute,0,14 --hurt 60
    //   --record dir@0.5 (a frame every 0.5 real seconds, for a video)  --walk "x,z;x,z" (holds the stick straight at
    //   each point like a thumb would and logs where the player gets stuck)
    public sealed class DevArgs
    {
        public bool Fresh, Autoplay, Mute, UnlockAll, SkipTutorial, ExportStoreShots, Profile;
        public float TimeScale = 1f, QuitAfter = -1f;
        public int Money;
        public Vector3? PlayerPos;
        public string Lang;
        public int Weapon = -1, Hurt;
        public float WaveAt = -1f, Zoom;
        public bool Boss, Map;
        public int RegionsDone, ChestsClaimed, MapFocus = -1;
        public readonly List<(DragonKind kind, Vector3 pos)> Spawns = new List<(DragonKind, Vector3)>();
        public readonly List<(string path, float time)> Shots = new List<(string, float)>();
        public float SettingsAt = -1f;
        public int UpgradeTab = -1;
        public string Icon, Region;
        public float CompleteAt = -1f;
        public string RecordDir;
        public float RecordEvery = 0.5f;
        public readonly List<Vector3> Walk = new List<Vector3>();

        public float MarketAt = -1f, TravelNextAt = -1f, BuyEmblemAt = -1f, KingAt = -1f;
        public int OfflineTestCoins;
        public float DailyAt = -1f, RevisitAt = -1f;
        public float OfflineDoubleAt = -1f;

        public static DevArgs Parse()
        {
            var a = new DevArgs();
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : "";
                switch (args[i])
                {
                    case "--fresh": a.Fresh = true; break;
                    case "--store-shots": a.ExportStoreShots = true; break;
                    case "--profile": a.Profile = true; break;
                    case "--autoplay": a.Autoplay = true; break;
                    case "--mute": a.Mute = true; break;
                    case "--unlock-all": a.UnlockAll = true; break;
                    case "--skip-tutorial": a.SkipTutorial = true; break;
                    case "--timescale": a.TimeScale = F(next); break;
                    case "--quit-after": a.QuitAfter = F(next); break;
                    case "--money": a.Money = (int)F(next); break;
                    case "--player":
                        var xz = next.Split(',');
                        if (xz.Length == 2) a.PlayerPos = new Vector3(F(xz[0]), 0, F(xz[1]));
                        break;
                    case "--lang": a.Lang = next; break;
                    case "--weapon": a.Weapon = (int)F(next); break;
                    case "--hurt": a.Hurt = (int)F(next); break;
                    case "--wave-at": a.WaveAt = F(next); break;
                    case "--boss": a.Boss = true; break;
                    case "--king-at": a.KingAt = F(next); break;
                    case "--offline-coins": a.OfflineTestCoins = (int)F(next); break;
                    case "--daily-at": a.DailyAt = F(next); break;
                    case "--offline-double-at": a.OfflineDoubleAt = F(next); break;
                    case "--map": a.Map = true; break;
                    case "--gems-at": a.MarketAt = F(next); break;
                    case "--buy-emblem-at": a.BuyEmblemAt = F(next); break;
                    case "--travel-next-at": a.TravelNextAt = F(next); break;
                    case "--revisit-at": a.RevisitAt = F(next); break;
                    case "--map-focus": a.MapFocus = (int)F(next); break;
                    case "--regions-done": a.RegionsDone = (int)F(next); break;
                    case "--chests-claimed": a.ChestsClaimed = (int)F(next); break;
                    case "--zoom": a.Zoom = F(next); break;
                    case "--look":
                        var lk = next.Split(',');
                        if (lk.Length == 2) CameraFollow.DevLook = new Vector3(F(lk[0]), 0, F(lk[1]));
                        break;
                    case "--spawn":
                        var sp = next.Split(',');
                        if (sp.Length == 3 && Enum.TryParse(sp[0], out DragonKind kind)) a.Spawns.Add((kind, new Vector3(F(sp[1]), 0, F(sp[2]))));
                        break;
                    case "--settings-at": a.SettingsAt = F(next); break;
                    case "--up-tab": a.UpgradeTab = (int)F(next); break;
                    case "--icon": a.Icon = next; break;
                    case "--region": a.Region = next; break;
                    case "--complete-at": a.CompleteAt = F(next); break;
                    case "--record":
                        int every = next.LastIndexOf('@');
                        a.RecordDir = every > 0 ? next.Substring(0, every) : next;
                        if (every > 0) a.RecordEvery = Mathf.Max(0.05f, F(next.Substring(every + 1)));
                        break;
                    case "--walk":
                        foreach (var point in next.Split(';'))
                        {
                            var w = point.Split(',');
                            if (w.Length == 2) a.Walk.Add(new Vector3(F(w[0]), 0, F(w[1])));
                        }
                        break;
                    case "--shot":
                        int at = next.LastIndexOf('@');
                        if (at > 0) a.Shots.Add((next.Substring(0, at), F(next.Substring(at + 1))));
                        break;
                }
            }
            return a;
        }

        private static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
    }

    public sealed class DevRunner : MonoBehaviour
    {
        private int shot, collisionSamples, insideSolidFrames, meatSamples, meatMismatches;
        private Unity.Profiling.ProfilerRecorder drawCalls, allocations;
        private long totalDrawCalls, totalAllocated;
        private int profileFrames;
        private double profileSeconds;

        private void SampleProfile()
        {
            if (Time.unscaledTime < 3f) return;
            profileFrames++;
            profileSeconds += Time.unscaledDeltaTime;
            if (drawCalls.Valid) totalDrawCalls += drawCalls.LastValue;
            if (allocations.Valid) totalAllocated += allocations.LastValue;
        }

        private void OnDestroy()
        {
            if (drawCalls.Valid) drawCalls.Dispose();
            if (allocations.Valid) allocations.Dispose();
        }
        private float nextMeatSample;
        private int frame, stuckEvents, walkIndex;
        private float nextFrame, pushTime, moved, walkStarted;
        private Vector3 lastPos;

        public bool Recording => !string.IsNullOrEmpty(Game.Dev.RecordDir);

        // Records frames on real time and watches for the moments a held stick does not move the player.
        private void Observe()
        {
            var dev = Game.Dev;
            if (Recording && Time.unscaledTime >= nextFrame)
            {
                nextFrame = Time.unscaledTime + dev.RecordEvery;
                System.IO.Directory.CreateDirectory(dev.RecordDir);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dev.RecordDir, $"f{frame++:00000}.png"));
            }

            var player = Game.I.Player;
            Vector2 input = player.AutoInput ?? Joystick.Value;
            Vector3 pos = player.transform.position;
            float step = new Vector2(pos.x - lastPos.x, pos.z - lastPos.z).magnitude;
            lastPos = pos;
            if (player.Fainted || input.magnitude < 0.6f || Time.deltaTime <= 0f) { pushTime = moved = 0f; return; }
            pushTime += Time.deltaTime;
            moved += step;
            if (pushTime < 0.6f) return;
            float expected = Balance.PlayerSpeed * player.SpeedMul * pushTime;
            if (moved < expected * 0.3f)
            {
                stuckEvents++;
                Debug.Log($"[Dev] stuck t={Time.time:F1} at ({pos.x:F2},{pos.z:F2}) input=({input.x:F2},{input.y:F2}) moved={moved:F2}/{expected:F2} near={Nearest(pos)}");
            }
            pushTime = moved = 0f;
        }

        private static string Nearest(Vector3 pos)
        {
            var hits = Physics.OverlapSphere(pos + Vector3.up * 0.5f, 0.9f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            string best = "-";
            float bestD = float.MaxValue;
            foreach (var h in hits)
            {
                float d = (h.ClosestPoint(pos) - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = h.transform.parent != null ? h.transform.parent.name + "/" + h.name : h.name; }
            }
            return best;
        }

        // Holds the stick straight at each waypoint (no path finding), the way a player's thumb steers.
        private void WalkRoute()
        {
            var dev = Game.Dev;
            var player = Game.I.Player;
            if (walkIndex >= dev.Walk.Count) { if (dev.Walk.Count > 0) player.AutoInput = Vector2.zero; return; }
            if (walkStarted <= 0f) walkStarted = Time.time;
            Vector3 to = dev.Walk[walkIndex] - player.transform.position;
            to.y = 0f;
            if (to.magnitude < 0.35f || Time.time - walkStarted > 8f)
            {
                Debug.Log($"[Dev] walk {walkIndex} {(to.magnitude < 0.35f ? "reached" : "BLOCKED")} {dev.Walk[walkIndex]} t={Time.time:F1} left={to.magnitude:F2}");
                walkIndex++;
                walkStarted = Time.time;
                return;
            }
            player.AutoInput = new Vector2(to.x, to.z).normalized;
        }

        private void Start()
        {
            if (Debug.isDebugBuild && Game.Dev.Profile)
            {
                drawCalls = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count", 1);
                allocations = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            }
            if (Game.Dev.PlayerPos.HasValue)
            {
                Game.I.Player.Warp(Game.Dev.PlayerPos.Value);
            }
            var dev = Game.Dev;
            if (dev.Zoom > 0f) Game.I.Cam.GetComponent<CameraFollow>().Distance = dev.Zoom;
            if (dev.Weapon >= 0) Game.I.Player.SetWeapon(dev.Weapon, false);
            foreach (var (kind, pos) in dev.Spawns) Dragon.Spawn(kind, pos, false);
            if (dev.Hurt > 0) Game.I.Player.Hp = Mathf.Max(1, Game.I.Player.MaxHp - dev.Hurt);
            for (int i = 0; i < dev.RegionsDone && i < Regions.All.Length; i++)
                if (!Game.I.Save.regionsDone.Contains(Regions.All[i].Id)) Game.I.Save.regionsDone.Add(Regions.All[i].Id);
            for (int i = 0; i < dev.ChestsClaimed; i++)
                if (!Game.I.Save.chestsClaimed.Contains(Regions.ChestId(i))) Game.I.Save.chestsClaimed.Add(Regions.ChestId(i));
            if (dev.Map) WorldMap.Open();
            if (dev.MapFocus >= 0) WorldMap.Focus(dev.MapFocus);
        }

        private System.Collections.IEnumerator StoreShots(string path)
        {
            yield return new WaitForEndOfFrame();
            Camera camera = null;
            foreach (var candidate in Camera.allCameras)
                if (candidate.enabled && (camera == null || candidate.depth > camera.depth)) camera = candidate;
            if (camera == null) yield break;
            string stem = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path),
                System.IO.Path.GetFileNameWithoutExtension(path));
            foreach (var size in new[] { (540, 1170), (1290, 2796), (1320, 2868), (1284, 2778), (1080, 1920) })
                StoreShot(camera, stem + "-" + size.Item1 + "x" + size.Item2 + ".png", size.Item1, size.Item2);
        }

        private static void StoreShot(Camera camera, string path, int width, int height)
        {
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var swapped = new System.Collections.Generic.List<(Canvas canvas, UnityEngine.UI.CanvasScaler scaler, float scale, bool scalerEnabled)>();
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            float previousAspect = camera.aspect, previousFov = camera.fieldOfView;
            Texture2D frame = null;
            try
            {
                camera.targetTexture = target;
                camera.aspect = width / (float)height;
                if (!camera.orthographic)
                    camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(
                        Camera.VerticalToHorizontalFieldOfView(previousFov, previousAspect), camera.aspect);
                foreach (var canvas in canvases)
                {
                    if (canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.isRootCanvas) continue;
                    var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                    swapped.Add((canvas, scaler, canvas.scaleFactor, scaler != null && scaler.enabled));
                    if (scaler != null) scaler.enabled = false;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = camera.nearClipPlane + 0.1f;
                    if (scaler != null) canvas.scaleFactor = width / scaler.referenceResolution.x;
                }
                Canvas.ForceUpdateCanvases();
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
                if (!UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request)) return;
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                frame = new Texture2D(width, height, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                System.IO.File.WriteAllBytes(path, frame.EncodeToPNG());
            }
            finally
            {
                if (frame != null) UnityEngine.Object.Destroy(frame);
                RenderTexture.active = previousActive;
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                camera.fieldOfView = previousFov;
                foreach (var entry in swapped)
                {
                    entry.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    entry.canvas.worldCamera = null;
                    entry.canvas.scaleFactor = entry.scale;
                    if (entry.scaler != null) entry.scaler.enabled = entry.scalerEnabled;
                }
                RenderTexture.ReleaseTemporary(target);
                Canvas.ForceUpdateCanvases();
            }
        }

        private bool waveStarted;

        private void Update()
        {
            var dev = Game.Dev;
            if (Debug.isDebugBuild && dev.Profile) SampleProfile();
            if (Debug.isDebugBuild && dev.MarketAt >= 0f && Time.time >= dev.MarketAt)
            {
                dev.MarketAt = -1f;
                Game.I.Hud.OpenGemMarket();
            }
            if (Debug.isDebugBuild && dev.BuyEmblemAt >= 0f && Time.time >= dev.BuyEmblemAt)
            {
                dev.BuyEmblemAt = -1f;
                Game.I.Hud.DebugBuyEmblem();
            }
            if (Debug.isDebugBuild && dev.TravelNextAt >= 0f && Time.time >= dev.TravelNextAt
                && WorldMap.DebugTravelNext()) return;
            if (Debug.isDebugBuild && dev.OfflineDoubleAt >= 0f && Time.time >= dev.OfflineDoubleAt)
            {
                dev.OfflineDoubleAt = -1f;
                Game.I.Hud.DebugDoubleOffline();
            }
            if (Debug.isDebugBuild && dev.RevisitAt >= 0f && Time.time >= dev.RevisitAt && WorldMap.DebugVisitPrevious()) return;
            if (Debug.isDebugBuild && dev.DailyAt >= 0f && Time.time >= dev.DailyAt)
            {
                dev.DailyAt = -1f;
                Game.I.Hud.DebugOpenDaily();
            }
            if (dev.SettingsAt >= 0f && Time.time >= dev.SettingsAt) { dev.SettingsAt = -1f; Game.I.Hud.OpenSettings(true); }
            if (!string.IsNullOrEmpty(dev.Icon)) { IconStage.Run(dev.Icon); dev.Icon = null; }
            if (dev.CompleteAt >= 0f && Time.time >= dev.CompleteAt) { dev.CompleteAt = -1f; Game.I.CompleteRegion(); }
            if (Debug.isDebugBuild)
            {
                WalkRoute();
                Observe();
            }
            if (Debug.isDebugBuild && (dev.Autoplay || dev.Shots.Count > 0))
            {
                collisionSamples++;
                CheckMeat();
                var position = Game.I.Player.transform.position + Vector3.up * Balance.NavigationProbeHeight;
                if (Physics.CheckSphere(position, Balance.NavigationProbeRadius, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                {
                    insideSolidFrames++;
                    if (insideSolidFrames == 1)
                    {
                        var hits = Physics.OverlapSphere(position, Balance.NavigationProbeRadius, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                        Debug.Log($"[Dev] collision t={Time.time:F1} at {position} with {hits[0].name}");
                    }
                }
            }
            if (Debug.isDebugBuild && dev.KingAt >= 0f && Time.time >= dev.KingAt)
            {
                dev.KingAt = -1f;
                Game.I.Save.Unlock("king");
                Game.I.Waves.SummonKing();
            }
            if (!waveStarted && dev.WaveAt >= 0f && Time.time >= dev.WaveAt)
            {
                waveStarted = true;
                if (dev.Boss) Game.I.Save.wave = 4;
                Game.I.Waves.Enable(false);
                Game.I.Waves.StartWave();
            }
            if (shot < dev.Shots.Count && Time.time >= dev.Shots[shot].time)
            {
                if (Debug.isDebugBuild && dev.ExportStoreShots) StartCoroutine(StoreShots(dev.Shots[shot].path));
                else ScreenCapture.CaptureScreenshot(dev.Shots[shot].path);
                var game = Game.I;
                var grill = game.Grills[0];
                var counter = game.Counter;
                var pilot = GetComponent<AutoPilot>();
                var front = counter.Queue.Count > 0 ? counter.Queue[0] : null;
                Debug.Log($"[Dev] shot {dev.Shots[shot].path} money={game.Economy.Money} unlocked={string.Join(",", game.Save.unlocked)} wave={game.Save.wave} " +
                    $"sold={counter.Sold} adana={counter.AdanaSold} adanaCooked={game.Grills[2].Received} tutorial={game.Save.tutorialStep} " +
                    $"raw={grill.Input.Count} cooked={grill.Received} stock={counter.Display.Count} cookingArea={grill.CookZone.PlayerPresent} registerArea={counter.RegisterZone.PlayerPresent} gateClosed={game.Gate.Closed} " +
                    $"region={Regions.Playing.Id} diamonds={game.Save.diamonds} task={pilot?.Doing} player={game.Player.transform.position} bag={game.Player.Back.Count} front={front?.AtCounter}/{front?.Wants}/{front?.transform.position} " +
                    $"grill2={game.Grills[1].Input.Count}/{game.Grills[1].Received}/{game.Grills[1].CookZone.PlayerPresent} " +
                    $"ovenRaw={game.Grills[2].Input.Count} dough={game.Grills[2].Dough?.Count ?? 0} " +
                    $"chefs={game.Grills[0].ChefPresent}/{game.Grills[1].ChefPresent}/{game.Grills[2].ChefPresent} " +
                    $"cashier={counter.RegisterZone.ActorPresent(counter.Cashier)} driveSold={game.Drive.Served} " +
                    $"depot={game.Depot.Stock.Count} delivered={game.Depot.Delivered} supplied={game.Depot.Supplied} " +
                    $"frontMood={front?.Mood} streak={game.HappyStreak} lost={game.LostOrders} " +
                    $"cars={game.Drive.Cars.Count} tray={game.Drive.Tray.Count} frontCar={(game.Drive.Cars.Count > 0 ? game.Drive.Cars[0].AtWindow + "/" + game.Drive.Cars[0].Wants : "-")} " +
                    $"porters=[{string.Join(",", ServicePorter.All.ConvertAll(p => p.Describe()))}]");
                shot++;
            }
            if (dev.QuitAfter > 0f && Time.time >= dev.QuitAfter)
            {
                Debug.Log("[Dev] quit money=" + Game.I.Economy.Money + " unlocked=" + string.Join(",", Game.I.Save.unlocked) + " wave=" + Game.I.Save.wave + " sold=" + Game.I.Counter.Sold + " adana=" + Game.I.Counter.AdanaSold + " tutorial=" + Game.I.Save.tutorialStep + " insideSolid=" + insideSolidFrames + "/" + collisionSamples + " meatMismatches=" + meatMismatches + "/" + meatSamples + " lost=" + Game.I.LostOrders + " streak=" + Game.I.HappyStreak + " stuck=" + stuckEvents + " zoneOverlaps=" + Zone.CountOverlaps(true) + " hp=" + Mathf.RoundToInt(Game.I.Player.Hp) + " faints=" + Player.Faints + " sides=" + (World.EastOpen ? "E" : "") + (World.WestOpen ? "W" : "") + (Desert.Active ? " heat=" + Desert.Heat.ToString("0.00") : "") + " spoiled=" + Game.I.MeatSpoiled + (Desert.Active ? " caravans=" + Desert.Caravans : "") + (Volcano.Active ? " flared=" + Volcano.Flared + " doused=" + Volcano.Doused : "") + (Warmth.Active ? " fireWood=" + Warmth.Fire.Pile.Count + " fireRadius=" + Warmth.Fire.Radius.ToString("0.0") + " chill=" + Warmth.Chill.ToString("0.00") : "") + " frames=" + frame
                    + " driveSold=" + Game.I.Drive.Served + " porters=" + ServicePorter.All.Count
                    + " multi=" + Game.I.Counter.MultiOrders + " vip=" + Game.I.Counter.VipServed
                    + " preyNorth=" + Game.I.Forest.Living(World.Area.Forest) + " preyEast=" + Game.I.Forest.Living(World.Area.East)
                    + " preyWest=" + Game.I.Forest.Living(World.Area.West) + " preyDeep=" + Game.I.Forest.Living(World.Area.Deep)
                    + " drinkProduced=" + Game.I.Ayran.Produced + " drinkPeak=" + Game.I.Ayran.PeakStock + " drinkSold=" + Game.I.DrinksServed);
                if (dev.Profile && profileFrames > 0 && profileSeconds > 0d)
                    Debug.Log(FormattableString.Invariant($"[Dev] perf fps={profileFrames / profileSeconds:F1} draws={(drawCalls.Valid ? totalDrawCalls / profileFrames : -1)} gcBytes={(allocations.Valid ? totalAllocated / profileFrames : -1)} samples={profileFrames}"));
                Application.Quit();
            }
        }

        private void CheckMeat()
        {
            if (Time.time < nextMeatSample) return;
            nextMeatSample = Time.time + Balance.ConservationSampleInterval;
            meatSamples++;

            var game = Game.I;
            int counted = game.Depot.Stock.Count + game.Player.Back.CountOf(ItemType.Meat);
            foreach (var grill in game.Grills) counted += grill.Input.Count + grill.MeatCommitted;
            foreach (var soldier in Soldier.All) counted += soldier.MeatCarried;
            foreach (var porter in SupplyPorter.All) counted += porter.MeatCarried;
            foreach (var item in LooseItem.All)
                if (item.Type == ItemType.Meat) counted++;

            if (counted == game.MeatHarvested - game.MeatSpoiled) return;
            meatMismatches++;
            if (meatMismatches == 1)
                Debug.LogWarning($"[Dev] Meat mismatch at {Time.time:F1}s: harvested={game.MeatHarvested}, counted={counted}");
        }
    }
}
