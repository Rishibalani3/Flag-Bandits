using UnityEngine;
using FlagBandits.Combat;

namespace FlagBandits.Gameplay
{
    /// <summary>How the anti-air cannon looks on every client: the turning barrels, the shell and its burst.</summary>
    [RequireComponent(typeof(NetworkAACannon))]
    [RequireComponent(typeof(AACannonOperator))]
    public class AACannonView : MonoBehaviour
    {
        private const float TurnSharpness = 12f;
        private const float BarrelSpacing = 0.17f;
        private const float BarrelLength = 1.7f;
        private const float BarrelWidth = 0.16f;
        private const float ShellSize = 0.35f;
        private static readonly Vector3 BaseSize = new Vector3(1f, 0.12f, 1f);
        private static readonly Vector3 CradleSize = new Vector3(0.6f, 0.4f, 0.5f);

        private NetworkAACannon cannon;
        private AACannonOperator cannonOperator;
        private Transform barrels;
        private Transform shell;
        private int shownBursts = -1;

        private void Awake()
        {
            cannon = GetComponent<NetworkAACannon>();
            cannonOperator = GetComponent<AACannonOperator>();
        }

        private void LateUpdate()
        {
            if (!cannon.IsValid) return;
            if (barrels == null) Build();

            Quaternion aim = cannonOperator.IsOperating ? cannonOperator.AimRotation : Quaternion.Euler(-cannon.AimPitch, cannon.AimYaw, 0f);
            barrels.rotation = Quaternion.Slerp(barrels.rotation, aim, 1f - Mathf.Exp(-TurnSharpness * Time.deltaTime));

            shell.gameObject.SetActive(cannon.IsShellFlying);
            if (cannon.IsShellFlying) shell.position = cannon.ShellPosition;

            if (shownBursts == cannon.BurstCount) return;
            bool isNew = shownBursts >= 0 && cannon.BurstCount > shownBursts; // not the old ones when joining late
            shownBursts = cannon.BurstCount;
            if (isNew) ShowBurst(cannon.LastBurstPosition);
        }

        private void ShowBurst(Vector3 position)
        {
            var burst = new GameObject("AACannonBurst");
            burst.transform.position = position;
            burst.AddComponent<GrenadeExplosionVisual>().Initialize(cannon.Settings.burstRadius);
        }

        private void Build()
        {
            AACannonSettings settings = cannon.Settings;
            CreatePart(PrimitiveType.Cylinder, "Base", transform, Vector3.up * BaseSize.y, BaseSize, settings.bodyMaterial);
            CreatePart(PrimitiveType.Cube, "Post", transform, Vector3.up * settings.pivotHeight * 0.5f, new Vector3(0.3f, settings.pivotHeight, 0.3f), settings.bodyMaterial);

            barrels = new GameObject("Barrels").transform;
            barrels.SetParent(transform, false);
            barrels.localPosition = Vector3.up * settings.pivotHeight;
            CreatePart(PrimitiveType.Cube, "Cradle", barrels, Vector3.zero, CradleSize, settings.bodyMaterial);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform barrel = CreatePart(PrimitiveType.Cylinder, "Barrel", barrels, new Vector3(side * BarrelSpacing, 0f, BarrelLength * 0.5f),
                    new Vector3(BarrelWidth, BarrelLength * 0.5f, BarrelWidth), settings.barrelMaterial);
                barrel.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            shell = CreatePart(PrimitiveType.Sphere, "Shell", transform, Vector3.zero, Vector3.one * ShellSize, settings.shellMaterial);
            shell.gameObject.SetActive(false);
        }

        private static Transform CreatePart(PrimitiveType type, string partName, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = partName;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var partRenderer = part.GetComponent<MeshRenderer>();
            if (material != null) partRenderer.sharedMaterial = material;
            partRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part.transform;
        }
    }
}
