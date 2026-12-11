using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace DragonKebab
{
    // Command-line switches for automated test runs and screenshots (Windows build):
    //   --fresh --autoplay --mute --unlock-all --timescale 3 --money 500 --shot path.png@12 --quit-after 40 --player x,z
    public sealed class DevArgs
    {
        public bool Fresh, Autoplay, Mute, UnlockAll;
        public float TimeScale = 1f, QuitAfter = -1f;
        public int Money;
        public Vector3? PlayerPos;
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
                    case "--timescale": a.TimeScale = F(next); break;
                    case "--quit-after": a.QuitAfter = F(next); break;
                    case "--money": a.Money = (int)F(next); break;
                    case "--player":
                        var xz = next.Split(',');
                        if (xz.Length == 2) a.PlayerPos = new Vector3(F(xz[0]), 0, F(xz[1]));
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
        private int shot;

        private void Start()
        {
            if (Game.Dev.PlayerPos.HasValue)
            {
                var cc = Game.I.Player.GetComponent<CharacterController>();
                cc.enabled = false;
                Game.I.Player.transform.position = Game.Dev.PlayerPos.Value;
                cc.enabled = true;
            }
        }

        private void Update()
        {
            var dev = Game.Dev;
            if (shot < dev.Shots.Count && Time.time >= dev.Shots[shot].time)
            {
                ScreenCapture.CaptureScreenshot(dev.Shots[shot].path);
                Debug.Log("[Dev] shot " + dev.Shots[shot].path + " money=" + Game.I.Economy.Money + " unlocked=" + string.Join(",", Game.I.Save.unlocked) + " wave=" + Game.I.Save.wave + " sold=" + Game.I.Counter.Sold);
                shot++;
            }
            if (dev.QuitAfter > 0f && Time.time >= dev.QuitAfter)
            {
                Debug.Log("[Dev] quit money=" + Game.I.Economy.Money + " unlocked=" + string.Join(",", Game.I.Save.unlocked) + " wave=" + Game.I.Save.wave + " sold=" + Game.I.Counter.Sold + " tutorial=" + Game.I.Save.tutorialStep);
                Application.Quit();
            }
        }
    }
}
