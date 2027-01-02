using UnityEngine;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Draws the worm from the map clock: a bulge travels through the sand to the next hole, the ground shakes, then
    /// it breaches. Both halves of the map do the same at the same time. Hits are worked out by WormHazard.
    /// </summary>
    public class MapWorm : MonoBehaviour
    {
        /// <summary>The moving parts on one half of the map.</summary>
        [System.Serializable]
        public class Side
        {
            [Tooltip("In the order the worm visits them")]
            public Transform[] holes;
            public Transform bulge;
            public Transform body;
            public ParticleSystem burst;
            public AudioSource rumble;
        }

        private const float BodyLength = 7f;
        private const float BulgeGrowth = 0.5f;
        private const float ShakeInterval = 0.1f;

        [SerializeField] private WormSettings settings;
        [SerializeField] private Side[] sides;

        private int burstBreach = -1;
        private float nextShakeTime;

        public WormSettings Settings => settings;
        public Side[] Sides => sides;

        public void Configure(WormSettings wormSettings, Side[] mapSides)
        {
            settings = wormSettings;
            sides = mapSides;
        }

        private void Awake()
        {
            foreach (Side side in sides)
            {
                side.rumble.clip = TrainSounds.Rumble;
                Hide(side);
            }
        }

        private void LateUpdate()
        {
            int breach = -1;
            float secondsUntil = 0f;
            bool isActive = MapClock.TryGetRenderTime(out float time)
                && WormSchedule.TryGetBreach(settings, time, settings.bodySeconds, out breach, out secondsUntil);

            for (int i = 0; i < sides.Length; i++)
            {
                if (isActive) Draw(sides[i], breach, secondsUntil);
                else Hide(sides[i]);
            }
            if (!isActive || secondsUntil > 0f)
            {
                burstBreach = -1;
                if (isActive && secondsUntil <= settings.shakeSeconds) ShakeGround(breach);
                return;
            }

            if (burstBreach == breach) return;
            burstBreach = breach;
            foreach (Side side in sides)
            {
                side.burst.transform.position = GetHole(side, breach);
                side.burst.Play();
            }
        }

        private void Draw(Side side, int breach, float secondsUntil)
        {
            Vector3 hole = GetHole(side, breach);
            bool isOut = secondsUntil <= 0f;
            SetVisible(side.bulge, !isOut);
            SetVisible(side.body, isOut);
            side.rumble.volume = settings.rumbleVolume * TrainSounds.EffectsVolume;
            if (!side.rumble.isPlaying) side.rumble.Play();

            if (isOut)
            {
                float height = Mathf.Sin(Mathf.PI * Mathf.Clamp01(-secondsUntil / settings.bodySeconds)) * BodyLength;
                side.body.position = hole + Vector3.up * (height - BodyLength);
                return;
            }

            // Travels from the last hole, then grows where it is about to come out.
            Vector3 from = breach > 0 ? GetHole(side, breach - 1) : hole;
            float travel = Mathf.InverseLerp(settings.warningSeconds, settings.shakeSeconds, secondsUntil);
            float swell = Mathf.InverseLerp(settings.shakeSeconds, 0f, secondsUntil);
            side.bulge.position = Vector3.Lerp(from, hole, travel);
            side.bulge.localScale = Vector3.one * (1f + swell * BulgeGrowth + Mathf.Sin(secondsUntil * 45f) * 0.05f * swell);
        }

        private void ShakeGround(int breach)
        {
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (local == null || local.IsDead || Time.time < nextShakeTime) return;
            foreach (Side side in sides)
            {
                if (Vector3.Distance(local.transform.position, GetHole(side, breach)) > settings.shakeDistance) continue;
                nextShakeTime = Time.time + ShakeInterval;
                ThirdPersonCamera.AddShake(settings.shakeStrength, ShakeInterval * 1.5f);
            }
        }

        public static Vector3 GetHole(Side side, int breach) => side.holes[breach % side.holes.Length].position;

        private static void Hide(Side side)
        {
            SetVisible(side.bulge, false);
            SetVisible(side.body, false);
            if (side.rumble.isPlaying) side.rumble.Stop();
        }

        private static void SetVisible(Transform part, bool visible)
        {
            if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }
    }
}
