using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Converts side-relative placements to on-screen positions. "Centre" values are measured in
    /// reference px from the bottom-left corner of the SafeArea.
    /// </summary>
    public static class MobileLayoutMath
    {
        public static MobileControlPlacement FromCenter(string id, Vector2 center, Vector2 areaSize, float scale)
        {
            bool right = center.x > areaSize.x * 0.5f;
            return new MobileControlPlacement(
                id,
                right ? MobileControlPlacement.Right : MobileControlPlacement.Left,
                right ? areaSize.x - center.x : center.x,
                center.y,
                scale);
        }

        /// <summary>Keeps a control fully inside the SafeArea, below <paramref name="topInset"/>.</summary>
        public static Vector2 ClampCenter(Vector2 center, Vector2 areaSize, Vector2 size, float maxTopFraction, float topInset = 0f)
        {
            // Before the first canvas layout the area has no size yet; the caller re-applies later.
            if (areaSize.x <= 1f || areaSize.y <= 1f) return center;

            Vector2 half = size * 0.5f;
            float top = Mathf.Min(areaSize.y * maxTopFraction, areaSize.y - topInset);
            center.x = Mathf.Clamp(center.x, half.x, Mathf.Max(half.x, areaSize.x - half.x));
            center.y = Mathf.Clamp(center.y, half.y, Mathf.Max(half.y, top - half.y));
            return center;
        }

        public static Vector2 GetCenter(MobileControlPlacement placement, RectTransform target, RectTransform area, MobileControlSpec spec)
        {
            Vector2 areaSize = area.rect.size;
            Vector2 center = new Vector2(
                placement.side == MobileControlPlacement.Right ? areaSize.x - placement.x : placement.x,
                placement.y);
            return ClampCenter(center, areaSize, target.rect.size * placement.scale, spec.MaxTopFraction);
        }

        /// <summary>
        /// Moves and scales a control. It is anchored to the bottom corner of its own side, so the
        /// target's parent must share that corner with the area (true for ControlsRoot and MoveZone).
        /// </summary>
        public static void Place(RectTransform target, RectTransform area, MobileControlPlacement placement, MobileControlSpec spec)
        {
            bool right = placement.side == MobileControlPlacement.Right;
            Vector2 center = GetCenter(placement, target, area, spec);
            Vector2 corner = new Vector2(right ? 1f : 0f, 0f);

            target.anchorMin = corner;
            target.anchorMax = corner;
            target.pivot = new Vector2(0.5f, 0.5f);
            target.anchoredPosition = new Vector2(right ? center.x - area.rect.width : center.x, center.y);

            if (target.TryGetComponent(out MobileActionButton button)) button.SetBaseScale(placement.scale);
            else target.localScale = Vector3.one * placement.scale;
        }
    }
}
