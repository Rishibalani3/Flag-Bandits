using UnityEngine;
using FlagBandits.UI;

namespace FlagBandits.Gameplay
{
    /// <summary>Placeholder train sounds made in code until a sound pack is imported. Each is built once.</summary>
    public static class TrainSounds
    {
        private const int SampleRate = 22050;

        private static AudioClip bell;
        private static AudioClip horn;
        private static AudioClip rumble;

        public static AudioClip Bell => bell != null ? bell : bell = Create("SFX_TrainBell", 0.5f, BellSample);
        public static AudioClip Horn => horn != null ? horn : horn = Create("SFX_TrainHorn", 1.4f, HornSample);
        public static AudioClip Rumble => rumble != null ? rumble : rumble = Create("SFX_TrainRumble", 1f, RumbleSample);

        /// <summary>The player's master and effects volume.</summary>
        public static float EffectsVolume
        {
            get
            {
                SettingsStore.EnsureLoaded();
                return Mathf.Clamp01(SettingsStore.MasterVolume * SettingsStore.SfxVolume);
            }
        }

        private static AudioClip Create(string name, float seconds, System.Func<float, float, float> sample)
        {
            var data = new float[Mathf.RoundToInt(SampleRate * seconds)];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = Mathf.Clamp(sample(i / (float)SampleRate, seconds), -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float BellSample(float t, float length)
        {
            return (Sine(880f, t) * 0.5f + Sine(2217f, t) * 0.25f) * Mathf.Exp(-9f * t);
        }

        private static float HornSample(float t, float length)
        {
            float fade = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((length - t) * 5f);
            return (Sine(311f, t) + Sine(370f, t) + Sine(466f, t)) * 0.28f * fade;
        }

        // Four beats per second. Only whole-number frequencies, so the one second loop has no click.
        private static float RumbleSample(float t, float length)
        {
            float beat = Mathf.Exp(-8f * Mathf.Repeat(t * 4f, 1f));
            return (Sine(48f, t) * 0.35f + Sine(73f, t) * 0.25f) * (0.5f + beat * 0.8f) + Sine(131f, t) * 0.2f * beat;
        }

        private static float Sine(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);
    }
}
