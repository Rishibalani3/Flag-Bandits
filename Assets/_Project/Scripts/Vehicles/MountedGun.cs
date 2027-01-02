using UnityEngine;
using FlagBandits.Combat;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// The machine gun on a buggy: turns with the gunner and overheats. PlayerShooter does the shooting.
    /// Heat is only known on the client of whoever fires, and stays with the gun when they get out and in again.
    /// Runs after VehicleRider, so the gunner already sits in the right place.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(NetworkBuggy))]
    public class MountedGun : MonoBehaviour
    {
        private const float PitchSpeed = 180f; // degrees per second, for other players' guns
        private const float KickDistance = 0.08f;
        private const float KickSeconds = 0.06f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color HotColor = new Color(1f, 0.25f, 0.05f);

        [SerializeField] private WeaponSettings settings;
        [Tooltip("Turns with the aim. Shots start here, so the barrel can't reach through walls.")]
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform barrel;
        [Tooltip("Tip of the barrel, where flash and tracers start")]
        [SerializeField] private Transform muzzle;

        private NetworkBuggy buggy;
        private Renderer barrelRenderer;
        private MaterialPropertyBlock barrelColor;
        private Color coldColor;
        private float drawnHeat;
        private float barrelRestZ;
        private float lastShotTime = float.NegativeInfinity;
        private float lastKickTime = float.NegativeInfinity;
        private float pitch;

        public WeaponSettings Settings => settings;
        public Vector3 PivotPosition => pivot.position;
        public Vector3 MuzzlePosition => muzzle.position;
        /// <summary>0 = cold, 1 = overheated.</summary>
        public float Heat { get; private set; }
        /// <summary>True from full heat until the gun is cold again. It can't fire meanwhile.</summary>
        public bool IsOverheated { get; private set; }

        public void Configure(WeaponSettings gunSettings, Transform gunPivot, Transform gunBarrel, Transform gunMuzzle)
        {
            settings = gunSettings;
            pivot = gunPivot;
            barrel = gunBarrel;
            muzzle = gunMuzzle;
        }

        private void Awake()
        {
            buggy = GetComponent<NetworkBuggy>();
            barrelRenderer = barrel.GetComponent<Renderer>();
            barrelColor = new MaterialPropertyBlock();
            coldColor = barrelRenderer.sharedMaterial.GetColor(BaseColorId);
            barrelRestZ = barrel.localPosition.z;
        }

        /// <summary>Called on the gunner's client for every shot.</summary>
        public void AddShotHeat()
        {
            lastShotTime = Time.time;
            Heat += 1f / Mathf.Max(1f, settings.overheatSeconds * settings.fireRate);
            if (Heat < 0.999f) return;
            Heat = 1f;
            IsOverheated = true;
        }

        public void PlayKick()
        {
            lastKickTime = Time.time;
        }

        private void Update()
        {
            // While the trigger is held, the pause between two shots doesn't cool the gun.
            float shotPause = IsOverheated ? 0f : 2f / Mathf.Max(0.01f, settings.fireRate);
            if (Heat <= 0f || Time.time < lastShotTime + shotPause) return;

            Heat = Mathf.MoveTowards(Heat, 0f, Time.deltaTime / Mathf.Max(0.01f, settings.cooldownSeconds));
            if (Heat <= 0f) IsOverheated = false;
        }

        private void LateUpdate()
        {
            if (buggy.Object == null || !buggy.Object.IsValid) return;

            Aim();
            float kick = 1f - Mathf.Clamp01((Time.time - lastKickTime) / KickSeconds);
            Vector3 barrelPosition = barrel.localPosition;
            barrelPosition.z = barrelRestZ - KickDistance * kick;
            barrel.localPosition = barrelPosition;
            DrawHeat();
        }

        private void Aim()
        {
            if (!buggy.GunnerId.IsValid
                || !NetworkPlayer.TryGetPlayer(buggy.GunnerId, out NetworkPlayer gunner)
                || !gunner.TryGetComponent(out NetworkShooter shooter)
                || shooter.EquippedWeapon != WeaponType.VehicleMG)
            {
                pivot.localRotation = Quaternion.identity; // nobody uses it, or the flag carrier with a pistol
                pitch = 0f;
                return;
            }

            Camera view = Camera.main;
            if (gunner == NetworkPlayer.LocalHumanPlayer && view != null)
            {
                pivot.rotation = Quaternion.LookRotation(view.transform.forward);
                return;
            }

            // Other players: their body gives the direction and their last shot the height.
            pitch = Mathf.MoveTowards(pitch, shooter.LastShotPitch, PitchSpeed * Time.deltaTime);
            pivot.rotation = Quaternion.Euler(pitch, gunner.transform.eulerAngles.y, 0f);
        }

        private void DrawHeat()
        {
            if (Mathf.Approximately(drawnHeat, Heat)) return;
            drawnHeat = Heat;
            barrelColor.SetColor(BaseColorId, Color.Lerp(coldColor, HotColor, Heat));
            barrelRenderer.SetPropertyBlock(Heat > 0f ? barrelColor : null);
        }
    }
}
