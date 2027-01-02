using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>A placeholder whale call made in code until a sound pack is imported. Built once.</summary>
    public static class WhaleSounds
    {
        private const int SampleRate = 22050;
        private const float Seconds = 2f;
        private const float StartPitch = 150f;
        private const float PeakPitch = 320f;

        private static AudioClip call;

        public static AudioClip Call => call != null ? call : call = CreateCall();

        private static AudioClip CreateCall()
        {
            var data = new float[Mathf.RoundToInt(SampleRate * Seconds)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float progress = i / (float)data.Length;
                // The pitch swells up and sinks again. The phase is summed up, so it changes without clicks.
                float pitch = Mathf.Lerp(StartPitch, PeakPitch, Mathf.Sin(progress * Mathf.PI));
                phase += 2f * Mathf.PI * pitch / SampleRate;
                float fade = Mathf.Clamp01(progress * 8f) * Mathf.Clamp01((1f - progress) * 4f);
                data[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.2f) * fade;
            }

            AudioClip clip = AudioClip.Create("SFX_WhaleCall", data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
