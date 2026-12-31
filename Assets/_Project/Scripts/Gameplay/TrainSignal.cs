using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Flashing lamps and a bell at one crossing. They run while a train is coming or passing.</summary>
    public class TrainSignal : MonoBehaviour
    {
        [SerializeField] private Renderer[] lamps;
        [SerializeField] private AudioSource bell;

        private bool isRinging;

        public void Configure(Renderer[] lampRenderers, AudioSource bellSource)
        {
            lamps = lampRenderers;
            bell = bellSource;
        }

        private void Awake()
        {
            bell.clip = TrainSounds.Bell;
            SetLamps(false);
        }

        private void Update()
        {
            MapTrain train = MapTrain.Instance;
            bool ringing = train != null && train.IsWarning();

            if (ringing)
            {
                float blink = Mathf.Max(0.05f, train.Settings.lampBlinkSeconds);
                SetLamps(Mathf.FloorToInt(Time.time / blink) % 2 == 0);
                bell.volume = train.Settings.bellVolume * TrainSounds.EffectsVolume;
            }

            if (ringing == isRinging) return;
            isRinging = ringing;
            if (ringing)
            {
                bell.Play();
            }
            else
            {
                bell.Stop();
                SetLamps(false);
            }
        }

        private void SetLamps(bool on)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                if (lamps[i].enabled != on) lamps[i].enabled = on;
            }
        }
    }
}
