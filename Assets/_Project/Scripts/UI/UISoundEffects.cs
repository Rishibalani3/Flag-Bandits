using UnityEngine;
using FlagBandits.Combat;

namespace FlagBandits.UI
{
    /// <summary>
    /// Lightweight UI & combat sound player with clean procedural fallback clips until Phase 9 SFX packs are imported.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class UISoundEffects : MonoBehaviour
    {
        public static UISoundEffects Instance { get; private set; }

        [Header("Optional Custom Clips")]
        [SerializeField] private AudioClip killDingClip;
        [SerializeField] private AudioClip captureFanfareClip;
        [SerializeField] private AudioClip flagAlertClip;
        [SerializeField] private AudioClip hitMarkerClip;
        [SerializeField] private AudioClip critDinkClip;
        [SerializeField] private AudioClip pistolShotClip;
        [SerializeField] private AudioClip rifleShotClip;
        [SerializeField] private AudioClip shotgunShotClip;
        [SerializeField] private AudioClip meleeWhooshClip;
        [SerializeField] private AudioClip heartbeatClip;
        [SerializeField] private AudioClip footstepClip;
        [SerializeField] private AudioClip mountedGunShotClip;
        [SerializeField] private AudioClip boostClip;
        [SerializeField] private AudioClip fuelEmptyClip;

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
            if (hitMarkerClip == null) hitMarkerClip = CreateToneClip("SFX_HitMarker", new[] { 1680f }, 0.032f, 0.18f);
            if (critDinkClip == null) critDinkClip = CreateToneClip("SFX_CritDink", new[] { 1975.5f, 2637f }, 0.045f, 0.24f);
            if (pistolShotClip == null) pistolShotClip = CreateNoisePunchClip("SFX_Pistol", 0.075f, 240f, 0.20f, 0.25f);
            if (rifleShotClip == null) rifleShotClip = CreateNoisePunchClip("SFX_Rifle", 0.065f, 320f, 0.19f, 0.30f);
            if (shotgunShotClip == null) shotgunShotClip = CreateNoisePunchClip("SFX_Shotgun", 0.19f, 110f, 0.34f, 0.42f);
            if (meleeWhooshClip == null) meleeWhooshClip = CreateNoisePunchClip("SFX_Melee", 0.12f, 420f, 0.10f, 0.22f);
            if (heartbeatClip == null) heartbeatClip = CreateToneClip("SFX_Heartbeat", new[] { 62f, 52f }, 0.09f, 0.24f);
            if (mountedGunShotClip == null) mountedGunShotClip = CreateNoisePunchClip("SFX_MountedGun", 0.08f, 170f, 0.26f, 0.30f);
            if (boostClip == null) boostClip = CreateNoisePunchClip("SFX_Boost", 0.7f, 90f, 0.25f, 0.45f);
            if (fuelEmptyClip == null) fuelEmptyClip = CreateToneClip("SFX_FuelEmpty", new[] { 420f }, 0.03f, 0.3f);
            if (footstepClip == null) footstepClip = CreateNoisePunchClip("SFX_Footstep", 0.035f, 140f, 0.045f, 0.09f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void PlayKillDing(float pitch = 1f) => Instance?.PlayOneShotPitched(Instance.killDingClip, 0.85f, pitch);
        public static void PlayCapture() => Instance?.PlayOneShot(Instance.captureFanfareClip, 0.85f);
        public static void PlayFlagAlert() => Instance?.PlayOneShot(Instance.flagAlertClip, 0.7f);
        public static void PlayHitMarker(bool isCrit = false)
        {
            if (Instance == null) return;
            if (isCrit) Instance.PlayOneShotPitched(Instance.critDinkClip, 0.75f, Random.Range(0.98f, 1.04f));
            else Instance.PlayOneShotPitched(Instance.hitMarkerClip, 0.55f, Random.Range(0.95f, 1.06f));
        }

        public static void PlayWeaponShot(WeaponType type)
        {
            if (Instance == null) return;
            float jitter = Random.Range(0.94f, 1.06f);
            switch (type)
            {
                case WeaponType.Rifle:
                    Instance.PlayOneShotPitched(Instance.rifleShotClip, 0.55f, jitter);
                    break;
                case WeaponType.Shotgun:
                    Instance.PlayOneShotPitched(Instance.shotgunShotClip, 0.85f, Random.Range(0.92f, 1.02f));
                    break;
                case WeaponType.VehicleMG:
                    Instance.PlayOneShotPitched(Instance.mountedGunShotClip, 0.55f, jitter);
                    break;
                case WeaponType.Melee:
                    Instance.PlayOneShotPitched(Instance.meleeWhooshClip, 0.65f, jitter);
                    break;
                default:
                    Instance.PlayOneShotPitched(Instance.pistolShotClip, 0.50f, jitter);
                    break;
            }
        }

        public static void PlayHeartbeat() => Instance?.PlayOneShot(Instance.heartbeatClip, 0.55f);
        public static void PlayBoost() => Instance?.PlayOneShot(Instance.boostClip, 0.8f);
        public static void PlayFuelEmpty() => Instance?.PlayOneShot(Instance.fuelEmptyClip, 0.8f);
        public static void PlayFootstep() => Instance?.PlayOneShotPitched(Instance.footstepClip, 0.35f, Random.Range(0.88f, 1.12f));

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (audioSource == null || clip == null) return;
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(clip, volume * SettingsVolume());
        }

        private void PlayOneShotPitched(AudioClip clip, float volume, float pitch)
        {
            if (audioSource == null || clip == null) return;
            float prev = audioSource.pitch;
            audioSource.pitch = Mathf.Clamp(pitch, 0.6f, 2.0f);
            audioSource.PlayOneShot(clip, volume * SettingsVolume());
            audioSource.pitch = prev;
        }

        private static float SettingsVolume()
        {
            SettingsStore.EnsureLoaded();
            return Mathf.Clamp01(SettingsStore.MasterVolume * SettingsStore.SfxVolume);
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

        private static AudioClip CreateNoisePunchClip(string name, float duration, float baseFreq, float toneWeight, float noiseWeight)
        {
            const int sampleRate = 22050;
            int totalSamples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[totalSamples];
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < totalSamples; i++)
            {
                float p = i / (float)totalSamples;
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-7.5f * p);
                float pitchDrop = Mathf.Lerp(baseFreq * 1.8f, baseFreq * 0.55f, p);
                float tone = Mathf.Sin(2f * Mathf.PI * pitchDrop * t) * toneWeight;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * noiseWeight;
                data[i] = Mathf.Clamp((tone + noise) * env, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
