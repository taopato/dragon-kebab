using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace DragonKebab
{
    // Command-line switches for automated test runs and screenshots (Windows build):
    //   --fresh --autoplay --mute --unlock-all --timescale 3 --money 500 --shot path.png@12 --quit-after 40 --player x,z
    //   --lang tr|en --weapon 2 --wave-at 5 --boss --spawn Brute,0,14 --hurt 60
    public sealed class DevArgs
    {
        public bool Fresh, Autoplay, Mute, UnlockAll, SkipTutorial;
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
                    case "--map": a.Map = true; break;
                    case "--map-focus": a.MapFocus = (int)F(next); break;
                    case "--regions-done": a.RegionsDone = (int)F(next); break;
                    case "--chests-claimed": a.ChestsClaimed = (int)F(next); break;
                    case "--zoom": a.Zoom = F(next); break;
                    case "--spawn":
                        var sp = next.Split(',');
                        if (sp.Length == 3 && Enum.TryParse(sp[0], out DragonKind kind)) a.Spawns.Add((kind, new Vector3(F(sp[1]), 0, F(sp[2]))));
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
        private float nextMeatSample;

        private void Start()
        {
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

        private bool waveStarted;

        private void Update()
        {
            var dev = Game.Dev;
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
            if (!waveStarted && dev.WaveAt >= 0f && Time.time >= dev.WaveAt)
            {
                waveStarted = true;
                if (dev.Boss) Game.I.Save.wave = 4;
                Game.I.Waves.Enable(false);
                Game.I.Waves.StartWave();
            }
            if (shot < dev.Shots.Count && Time.time >= dev.Shots[shot].time)
            {
                ScreenCapture.CaptureScreenshot(dev.Shots[shot].path);
                var game = Game.I;
                var grill = game.Grills[0];
                var counter = game.Counter;
                var pilot = GetComponent<AutoPilot>();
                var front = counter.Queue.Count > 0 ? counter.Queue[0] : null;
                Debug.Log($"[Dev] shot {dev.Shots[shot].path} money={game.Economy.Money} unlocked={string.Join(",", game.Save.unlocked)} wave={game.Save.wave} " +
                    $"sold={counter.Sold} adana={counter.AdanaSold} adanaCooked={game.Grills[2].Received} tutorial={game.Save.tutorialStep} " +
                    $"raw={grill.Input.Count} cooked={grill.Received} stock={counter.Display.Count} cookingArea={grill.CookZone.PlayerPresent} registerArea={counter.RegisterZone.PlayerPresent} gateClosed={game.Gate.Closed} " +
                    $"task={pilot?.Doing} player={game.Player.transform.position} bag={game.Player.Back.Count} front={front?.AtCounter}/{front?.Wants}/{front?.transform.position} " +
                    $"grill2={game.Grills[1].Input.Count}/{game.Grills[1].Received}/{game.Grills[1].CookZone.PlayerPresent} " +
                    $"chefs={game.Grills[0].ChefPresent}/{game.Grills[1].ChefPresent}/{game.Grills[2].ChefPresent} " +
                    $"cashier={counter.RegisterZone.ActorPresent(counter.Cashier)} driveSold={game.Drive.Served} " +
                    $"depot={game.Depot.Stock.Count} delivered={game.Depot.Delivered} supplied={game.Depot.Supplied} " +
                    $"frontMood={front?.Mood} streak={game.HappyStreak} lost={game.LostOrders}");
                shot++;
            }
            if (dev.QuitAfter > 0f && Time.time >= dev.QuitAfter)
            {
                Debug.Log("[Dev] quit money=" + Game.I.Economy.Money + " unlocked=" + string.Join(",", Game.I.Save.unlocked) + " wave=" + Game.I.Save.wave + " sold=" + Game.I.Counter.Sold + " adana=" + Game.I.Counter.AdanaSold + " tutorial=" + Game.I.Save.tutorialStep + " insideSolid=" + insideSolidFrames + "/" + collisionSamples + " meatMismatches=" + meatMismatches + "/" + meatSamples + " lost=" + Game.I.LostOrders + " streak=" + Game.I.HappyStreak);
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

            if (counted == game.MeatHarvested) return;
            meatMismatches++;
            if (meatMismatches == 1)
                Debug.LogWarning($"[Dev] Meat mismatch at {Time.time:F1}s: harvested={game.MeatHarvested}, counted={counted}");
        }
    }
}
