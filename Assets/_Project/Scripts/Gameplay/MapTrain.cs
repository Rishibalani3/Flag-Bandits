using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// The train of the current map. Draws it from the map clock and answers where it is.
    /// It has no colliders: hits are worked out by TrainHazard.
    /// </summary>
    public class MapTrain : MonoBehaviour
    {
        public static MapTrain Instance { get; private set; }

        [SerializeField] private TrainSettings settings;
        [Tooltip("Parent of the wagons. Its origin is the front of the train, which points along +Z.")]
        [SerializeField] private Transform body;
        [Tooltip("Distance from the map center to each portal")]
        [SerializeField] private float halfTrack = 50f;
        [SerializeField] private AudioSource rumble;
        [SerializeField] private AudioSource horn;

        private bool isVisible;

        public TrainSettings Settings => settings;

        public void Configure(TrainSettings trainSettings, Transform trainBody, float trackHalfLength, AudioSource rumbleSource, AudioSource hornSource)
        {
            settings = trainSettings;
            body = trainBody;
            halfTrack = trackHalfLength;
            rumble = rumbleSource;
            horn = hornSource;
        }

        private void Awake()
        {
            Instance = this;
            rumble.clip = TrainSounds.Rumble;
            horn.clip = TrainSounds.Horn;
            body.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            float noseZ = 0f;
            int direction = 1;
            bool visible = MapClock.TryGetRenderTime(out float time)
                && TrainSchedule.TryGetTrain(settings, halfTrack, time, out noseZ, out direction);

            if (visible)
            {
                body.SetPositionAndRotation(
                    new Vector3(transform.position.x, transform.position.y, noseZ),
                    Quaternion.Euler(0f, direction > 0 ? 0f : 180f, 0f));
                rumble.volume = settings.rumbleVolume * TrainSounds.EffectsVolume;
            }

            if (visible == isVisible) return;
            isVisible = visible;
            body.gameObject.SetActive(visible);
            if (!visible) return;
            horn.volume = settings.hornVolume * TrainSounds.EffectsVolume;
            horn.Play();
            rumble.Play();
        }

        /// <summary>True if a standing body touches the train at this map time.</summary>
        public bool Touches(Vector3 bodyCenter, float feetY, float radius, float time)
        {
            if (feetY >= transform.position.y + settings.height) return false;
            if (Mathf.Abs(bodyCenter.x - transform.position.x) >= settings.width * 0.5f + radius) return false;
            if (!TrainSchedule.TryGetTrain(settings, halfTrack, time, out float noseZ, out int direction)) return false;

            float behindNose = (noseZ - bodyCenter.z) * direction;
            return behindNose > -radius && behindNose < settings.length + radius;
        }

        /// <summary>True while bots must not start crossing the track within halfWidth of z.</summary>
        public bool IsClosedForBots(float z, float halfWidth)
        {
            if (!MapClock.TryGetTickTime(out float time)) return false;
            float margin = halfWidth / settings.speed;
            return TrainSchedule.IsBlocked(settings, halfTrack, z, time, settings.botLinkCloseLead + margin, settings.botLinkOpenDelay + margin);
        }

        public bool IsWarning()
        {
            return MapClock.TryGetRenderTime(out float time) && TrainSchedule.IsWarning(settings, halfTrack, time);
        }
    }
}
