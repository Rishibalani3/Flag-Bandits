using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Shows a balloon on a flag that was dropped over nothing and hangs in the air
    /// (docs/design/MAP_SKY_ISLANDS.md, section 7.5). Only a look: NetworkFlag decides where the flag hangs.
    /// </summary>
    public class FlagBalloon : MonoBehaviour
    {
        private const float CenterHeight = 3.1f;
        private const float StringTop = 2.6f;
        private const float StringBottom = 2.35f; // top of the pole
        private const float StringWidth = 0.03f;
        private const float InflateSeconds = 0.25f;
        private const float GroundCheckUp = 0.3f;
        private const float GroundCheckLength = 0.6f;
        private static readonly Vector3 BalloonSize = new Vector3(0.95f, 1.1f, 0.95f);

        private NetworkFlag flag;
        private Transform balloon;
        private float inflated;

        public bool IsShown => balloon != null && balloon.gameObject.activeSelf;

        public void Setup(NetworkFlag owner, Renderer banner)
        {
            flag = owner;
            Build(banner);
            flag.OnFlagStateChanged += HandleStateChanged;
            Show(IsHanging()); // the flag may already hang when a player joins late
        }

        private void OnDestroy()
        {
            if (flag != null) flag.OnFlagStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(NetworkFlag changed, FlagState before, FlagState now)
        {
            Show(IsHanging());
        }

        private bool IsHanging()
        {
            if (flag.State != FlagState.Dropped) return false;
            Vector3 start = flag.WorldAnchorPosition + Vector3.up * GroundCheckUp;
            return !Physics.Raycast(start, Vector3.down, GroundCheckLength, ~NetworkFlag.MovingGroundLayers, QueryTriggerInteraction.Ignore);
        }

        private void Show(bool show)
        {
            if (show && !IsShown) inflated = 0f;
            balloon.gameObject.SetActive(show);
        }

        private void Update()
        {
            if (!IsShown || inflated >= 1f) return;
            inflated = Mathf.Min(1f, inflated + Time.deltaTime / InflateSeconds);
            balloon.localScale = Vector3.one * inflated;
        }

        private void Build(Renderer banner)
        {
            balloon = new GameObject("Balloon").transform;
            balloon.SetParent(transform, false);
            // The banner's own material, so the balloon always has the color this viewer sees.
            CreatePart(PrimitiveType.Sphere, CenterHeight, BalloonSize, banner);
            float stringLength = StringTop - StringBottom;
            CreatePart(PrimitiveType.Cube, StringBottom + stringLength * 0.5f, new Vector3(StringWidth, stringLength, StringWidth), banner);
        }

        private void CreatePart(PrimitiveType type, float height, Vector3 size, Renderer banner)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(balloon, false);
            part.transform.localPosition = Vector3.up * height;
            part.transform.localScale = size;
            var partRenderer = part.GetComponent<MeshRenderer>();
            partRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (banner != null) partRenderer.sharedMaterial = banner.sharedMaterial;
        }
    }
}
