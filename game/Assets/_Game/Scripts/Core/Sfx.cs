using UnityEngine;

namespace DragonKebab
{
    // Small synthesized sound effects (no audio files needed for the prototype).
    public static class Sfx
    {
        public static AudioClip Pick, Drop, Coin, Hit, Unlock, Whoosh, Roar, Sizzle;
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
            Pick = Tone("pick", 0.06f, 880f, 1320f, 0.5f, 0f);
            Drop = Tone("drop", 0.07f, 520f, 380f, 0.5f, 0f);
            Coin = Chime("coin", 0.16f, 1318f, 1760f);
            Hit = Tone("hit", 0.09f, 180f, 70f, 0.8f, 0.55f);
            Unlock = Arp("unlock", new[] { 523f, 659f, 784f, 1046f }, 0.09f);
            Whoosh = Tone("whoosh", 0.18f, 300f, 900f, 0.25f, 0.9f);
            Roar = Tone("roar", 0.5f, 140f, 80f, 0.6f, 0.6f);
            Sizzle = Tone("sizzle", 0.3f, 4000f, 3000f, 0.08f, 1f);
        }

        public static void Play(AudioClip clip, float volume = 0.5f, float pitch = 1f)
        {
            if (Muted || clip == null || sources == null) return;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume);
        }

        private const int Rate = 44100;

        private static AudioClip Tone(string name, float length, float f0, float f1, float volume, float noise)
        {
            int n = Mathf.CeilToInt(length * Rate);
            var data = new float[n];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * f / Rate;
                float tone = Mathf.Sin(phase) * (1f - noise) + ((float)rng.NextDouble() * 2f - 1f) * noise;
                float env = Mathf.Min(1f, t * 40f) * (1f - t) * (1f - t);
                data[i] = tone * env * volume;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Chime(string name, float length, float a, float b)
        {
            int n = Mathf.CeilToInt(length * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = t < 0.35f ? a : b;
                float env = Mathf.Min(1f, t * 60f) * Mathf.Pow(1f - t, 2f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * f * i / Rate) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * i / Rate)) * env * 0.4f;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Arp(string name, float[] notes, float step)
        {
            int per = Mathf.CeilToInt(step * Rate);
            int n = per * notes.Length + per * 2;
            var data = new float[n];
            for (int k = 0; k < notes.Length; k++)
            for (int i = 0; i < per * 3 && k * per + i < n; i++)
            {
                float t = i / (float)(per * 3);
                float env = Mathf.Min(1f, t * 50f) * (1f - t);
                data[k * per + i] += Mathf.Sin(2f * Mathf.PI * notes[k] * i / Rate) * env * 0.3f;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    public static class Haptics
    {
        private static float last;

        // Very light tick, throttled so stacks of money do not buzz constantly.
        public static void Light()
        {
#if UNITY_IOS || UNITY_ANDROID
            if (Time.unscaledTime - last < 0.35f) return;
            last = Time.unscaledTime;
            // Native light-impact haptics arrive with the iOS plugin; full vibration is too strong here.
#endif
        }
    }
}
