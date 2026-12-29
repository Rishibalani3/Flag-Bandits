using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Pooled floating damage numbers projected from world hit positions onto the HUD canvas.
    /// High-damage hits / melee render larger in gold. Zero per-hit allocations on mobile.
    /// </summary>
    public class DamageNumberOverlay : MonoBehaviour
    {
        private class PopupEntry
        {
            public GameObject Go;
            public RectTransform Rect;
            public TMP_Text Text;
            public Vector3 WorldPos;
            public float Age;
            public float Lifetime;
            public float DriftX;
            public bool IsCrit;
            public bool Active;
        }

        private const int PoolSize = 18;
        private readonly List<PopupEntry> pool = new List<PopupEntry>(PoolSize);
        private RectTransform canvasRect;
        private Camera mainCam;
        private UITheme theme;

        private void Awake()
        {
            theme = UITheme.LoadFallback();
            canvasRect = transform as RectTransform;
            BuildPool();
        }

        private void OnEnable()
        {
            HudEvents.OnDamageDealt += HandleDamageDealt;
        }

        private void OnDisable()
        {
            HudEvents.OnDamageDealt -= HandleDamageDealt;
        }

        private void BuildPool()
        {
            var root = new GameObject("DamageNumberPool", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            root.transform.SetAsFirstSibling();

            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"DmgPop_{i}", typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(180f, 64f);

                var txt = go.AddComponent<TextMeshProUGUI>();
                txt.alignment = TextAlignmentOptions.Center;
                txt.raycastTarget = false;
                if (theme != null && theme.headingFont != null) txt.font = theme.headingFont;
                if (theme != null && theme.headingOutlineMaterial != null) txt.fontSharedMaterial = theme.headingOutlineMaterial;
                txt.fontSize = 36f;

                go.SetActive(false);
                pool.Add(new PopupEntry
                {
                    Go = go,
                    Rect = rt,
                    Text = txt,
                    Active = false
                });
            }
        }

        private void HandleDamageDealt(DamagePopupInfo info)
        {
            PopupEntry entry = GetEntry();
            if (entry == null) return;

            entry.Active = true;
            entry.Age = 0f;
            entry.Lifetime = info.IsCrit ? 0.90f : 0.72f;
            entry.IsCrit = info.IsCrit;
            entry.WorldPos = info.WorldPosition + new Vector3(
                Random.Range(-0.22f, 0.22f),
                Random.Range(0.25f, 0.55f),
                Random.Range(-0.22f, 0.22f));
            entry.DriftX = Random.Range(-38f, 38f);

            int rounded = Mathf.Max(1, Mathf.RoundToInt(info.Amount));
            entry.Text.text = info.IsCrit ? $"{rounded}!" : rounded.ToString();
            entry.Text.fontSize = info.IsCrit ? 52f : 36f;
            Color col = info.IsCrit
                ? (theme != null ? theme.accent : new Color(1f, 0.82f, 0.23f))
                : Color.white;
            entry.Text.color = col;
            entry.Rect.localScale = Vector3.one * (info.IsCrit ? 1.45f : 1.25f);
            entry.Go.SetActive(true);
            UpdateEntryPosition(entry);
        }

        private PopupEntry GetEntry()
        {
            PopupEntry oldest = pool[0];
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].Active) return pool[i];
                if (pool[i].Age > oldest.Age) oldest = pool[i];
            }
            return oldest;
        }

        private void Update()
        {
            if (mainCam == null) mainCam = Camera.main;
            float dt = Time.deltaTime;

            for (int i = 0; i < pool.Count; i++)
            {
                var entry = pool[i];
                if (!entry.Active) continue;

                entry.Age += dt;
                if (entry.Age >= entry.Lifetime)
                {
                    entry.Active = false;
                    entry.Go.SetActive(false);
                    continue;
                }

                UpdateEntryPosition(entry);
            }
        }

        private void UpdateEntryPosition(PopupEntry entry)
        {
            if (mainCam == null || canvasRect == null)
            {
                entry.Go.SetActive(false);
                entry.Active = false;
                return;
            }

            float p = Mathf.Clamp01(entry.Age / entry.Lifetime);
            Vector3 screen = mainCam.WorldToScreenPoint(entry.WorldPos + Vector3.up * (p * 0.9f));
            if (screen.z < 0.1f)
            {
                entry.Go.SetActive(false);
                return;
            }
            if (!entry.Go.activeSelf) entry.Go.SetActive(true);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 localPt);
            localPt.x += entry.DriftX * p;
            localPt.y += p * 44f;
            entry.Rect.anchoredPosition = localPt;

            float scale = p < 0.16f
                ? Mathf.Lerp(entry.IsCrit ? 1.55f : 1.3f, 1.0f, p / 0.16f)
                : 1.0f;
            entry.Rect.localScale = Vector3.one * scale;

            Color c = entry.Text.color;
            c.a = p > 0.55f ? Mathf.Lerp(1f, 0f, (p - 0.55f) / 0.45f) : 1f;
            entry.Text.color = c;
        }
    }
}
