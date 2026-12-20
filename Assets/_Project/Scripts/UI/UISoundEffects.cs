using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Lightweight UI sound player with clean procedural fallback clips until Phase 9 SFX packs are imported.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class UISoundEffects : MonoBehaviour
    {
        public static UISoundEffects Instance { get; private set; }

        [Header("Optional Custom Clips")]
        [SerializeField] private AudioClip killDingClip;
        [SerializeField] private AudioClip captureFanfareClip;
        [SerializeField] private AudioClip flagAlertClip;

        private AudioSource audioSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            if (killDingClip == null) killDingClip = CreateToneClip("SFX_KillDing", new[] { 987.77f, 1318.51f }, 0.08f, 0.28f);
            if (captureFanfareClip == null) captureFanfareClip = CreateToneClip("SFX_Capture", new[] { 523.25f, 659.25f, 783.99f }, 0.11f, 0.30f);
            if (flagAlertClip == null) flagAlertClip = CreateToneClip("SFX_FlagAlert", new[] { 587.33f, 440f }, 0.09f, 0.22f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void PlayKillDing() => Instance?.PlayOneShot(Instance.killDingClip, 0.85f);
        public static void PlayCapture() => Instance?.PlayOneShot(Instance.captureFanfareClip, 0.85f);
        public static void PlayFlagAlert() => Instance?.PlayOneShot(Instance.flagAlertClip, 0.7f);

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
        }

        private static AudioClip CreateToneClip(string name, float[] freqs, float noteSeconds, float volume)
        {
            const int sampleRate = 22050;
            int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(sampleRate * noteSeconds));
            int totalSamples = samplesPerNote * freqs.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                float freq = freqs[n];
                int offset = n * samplesPerNote;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Exp(-5.5f * (i / (float)samplesPerNote));
                    data[offset + i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * volume;
                }
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
