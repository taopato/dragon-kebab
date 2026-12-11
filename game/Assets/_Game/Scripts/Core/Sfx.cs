using UnityEngine;

namespace DragonKebab
{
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
            Pick = Load("InterfaceSounds/pluck_001");
            Drop = Load("InterfaceSounds/drop_001");
            Coin = Load("ImpactSounds/impactBell_heavy_001");
            Hit = Load("ImpactSounds/impactPunch_medium_001");
            Unlock = Load("InterfaceSounds/confirmation_001");
            Whoosh = Load("InterfaceSounds/scratch_001");
            Roar = Load("ImpactSounds/impactSoft_heavy_001");
            Sizzle = Load("ImpactSounds/footstep_grass_001");
        }

        public static void Play(AudioClip clip, float volume = 0.5f, float pitch = 1f)
        {
            if (Muted || clip == null || sources == null) return;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume);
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
