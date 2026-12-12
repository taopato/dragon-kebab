using UnityEngine;

namespace DragonKebab
{
    public static class Sfx
    {
        public static AudioClip Pick, Drop, Coin, Hit, Unlock, Whoosh, Roar, Sizzle, Horn, BowShot, ArrowHit, Chop;
        private static AudioSource[] sources;
        private static int next;
        public static bool Muted;

        public static void Init(GameObject host)
        {
            sources = new AudioSource[8];
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = host.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }
            Pick = Load("InterfaceSounds/pluck_001");
            Drop = Load("InterfaceSounds/drop_001");
            Coin = Load("ImpactSounds/impactBell_heavy_001");
            Hit = Load("ImpactSounds/impactPunch_medium_001");
            Unlock = Load("InterfaceSounds/confirmation_001");
            Whoosh = Load("InterfaceSounds/scratch_001");
            Roar = Load("ImpactSounds/impactSoft_heavy_001");
            Sizzle = Load("ImpactSounds/footstep_grass_001");
            if (Horn == null) Horn = CreateHorn();
            if (BowShot == null) BowShot = CreateBowShot();
            if (ArrowHit == null) ArrowHit = CreateArrowHit();
            if (Chop == null) Chop = CreateChop();
        }

        public static void Play(AudioClip clip, float volume = 0.5f, float pitch = 1f)
        {
            if (Muted || clip == null || sources == null) return;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume);
        }

        // A sound from somewhere in the world: full volume near the player, fading out with distance,
        // so a tower fighting at the far wall is only a faint background noise.
        public static void PlayAt(Vector3 position, AudioClip clip, float volume = 0.5f, float pitch = 1f)
        {
            var game = Game.I;
            if (game == null || game.Player == null) { Play(clip, volume, pitch); return; }
            Vector3 d = position - game.Player.transform.position;
            d.y = 0f;
            float k = Falloff(d.magnitude);
            if (k > 0.02f) Play(clip, volume * k, pitch);
        }

        public static float Falloff(float distance)
            => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Balance.SoundFullDistance, Balance.SoundSilentDistance, distance));

        private static AudioClip CreateHorn()
        {
            const int sampleRate = 24000;
            var samples = new float[Mathf.RoundToInt(sampleRate * Balance.HornSeconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Clamp01(t * 100f) * Mathf.Clamp01((Balance.HornSeconds - t) * 35f);
                float low = 2f * Mathf.PI * Balance.HornLowHz * t;
                float high = 2f * Mathf.PI * Balance.HornHighHz * t;
                samples[i] = (Mathf.Sin(low) * 0.5f + Mathf.Sin(high) * 0.35f + Mathf.Sin(low * 2f) * 0.15f) * envelope;
            }
            var horn = AudioClip.Create("Service horn", samples.Length, 1, sampleRate, false);
            horn.SetData(samples, 0);
            return horn;
        }

        // Bow release: a plucked string (Karplus-Strong) with a quick pitch bend, then the arrow's airy whiz.
        private static AudioClip CreateBowShot()
        {
            const int rate = 24000;
            var rng = new System.Random(7);
            var samples = new float[Mathf.RoundToInt(rate * 0.42f)];
            int period = rate / 150;
            var line = new float[period];
            for (int i = 0; i < period; i++) line[i] = (float)(rng.NextDouble() * 2 - 1);
            int idx = 0;
            float low = 0f, hiss = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                // String: average neighbours (low-pass) and decay; the buffer loop gives the pitch.
                int n = (idx + 1) % period;
                float v = line[idx];
                line[idx] = 0.5f * (line[idx] + line[n]) * 0.993f;
                idx = n;
                float stringEnv = Mathf.Exp(-t * 11f);
                float snap = t < 0.006f ? (float)(rng.NextDouble() * 2 - 1) * (1f - t / 0.006f) : 0f;
                // Whiz: band-limited noise swelling then fading, a little brighter as it leaves.
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float cutoff = Mathf.Lerp(0.08f, 0.22f, Mathf.Clamp01(t / 0.3f));
                low += (noise - low) * cutoff;
                hiss += (low - hiss) * 0.5f;
                float band = low - hiss * 0.6f;
                float whizEnv = t < 0.03f ? 0f : Mathf.Sin(Mathf.Clamp01((t - 0.03f) / 0.36f) * Mathf.PI);
                samples[i] = Mathf.Clamp(v * stringEnv * 0.9f + snap * 0.5f + band * whizEnv * 0.9f, -1f, 1f);
            }
            var clip = AudioClip.Create("Bow shot", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // Arrow strike: sharp tip click, a dull body thud and the shaft quivering for a moment.
        private static AudioClip CreateArrowHit()
        {
            const int rate = 24000;
            var rng = new System.Random(11);
            var samples = new float[Mathf.RoundToInt(rate * 0.26f)];
            float phase = 0f, low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float click = t < 0.004f ? (float)(rng.NextDouble() * 2 - 1) * (1f - t / 0.004f) : 0f;
                float freq = Mathf.Lerp(170f, 70f, Mathf.Clamp01(t / 0.08f));
                phase += 2f * Mathf.PI * freq / rate;
                float thud = Mathf.Sin(phase) * Mathf.Exp(-t * 30f);
                float noise = (float)(rng.NextDouble() * 2 - 1);
                low += (noise - low) * 0.25f;
                float body = low * Mathf.Exp(-t * 60f);
                float quiver = Mathf.Sin(2f * Mathf.PI * 420f * t) * Mathf.Sin(2f * Mathf.PI * 28f * t) * Mathf.Exp(-t * 14f) * Mathf.Clamp01((t - 0.01f) * 200f);
                samples[i] = Mathf.Clamp(click * 0.7f + thud * 0.85f + body * 0.6f + quiver * 0.22f, -1f, 1f);
            }
            var clip = AudioClip.Create("Arrow hit", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // Axe into a trunk: a hard bite, then two hollow wooden resonances ringing out quickly.
        private static AudioClip CreateChop()
        {
            const int rate = 24000;
            var rng = new System.Random(23);
            var samples = new float[Mathf.RoundToInt(rate * 0.22f)];
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                low += (noise - low) * 0.35f;
                float bite = low * Mathf.Exp(-t * 90f);
                float wood = Mathf.Sin(2f * Mathf.PI * 310f * t) * Mathf.Exp(-t * 32f) * 0.8f
                           + Mathf.Sin(2f * Mathf.PI * 535f * t) * Mathf.Exp(-t * 45f) * 0.45f
                           + Mathf.Sin(2f * Mathf.PI * 1180f * t) * Mathf.Exp(-t * 80f) * 0.2f;
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 80f, Mathf.Clamp01(t / 0.06f)) * t) * Mathf.Exp(-t * 28f);
                samples[i] = Mathf.Clamp(bite * 0.9f + wood * 0.6f + thump * 0.5f, -1f, 1f);
            }
            var clip = AudioClip.Create("Chop", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Load(string path)
        {
            var clip = Resources.Load<AudioClip>("Kenney/" + path);
            if (clip == null) Debug.LogWarning("Missing sound effect: Kenney/" + path);
            return clip;
        }
    }

    public static class Haptics
    {
        private static float last = -1f;
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void DragonKebabLightImpact();
#endif

        private static bool Ready()
        {
            if (Game.I?.Save?.disableHaptics != false || Time.unscaledTime - last < 0.35f) return false;
            last = Time.unscaledTime;
            return true;
        }

        // Very light tick, throttled so stacks of money do not buzz constantly.
        public static void Light()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!Ready()) return;
            DragonKebabLightImpact();
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (!Ready()) return;
            Handheld.Vibrate();
#endif
        }
    }
}
