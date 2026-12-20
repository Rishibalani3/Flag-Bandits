using UnityEngine;
using UnityEngine.UI;

namespace FlagBandits.UI
{
    /// <summary>
    /// Lightweight pooled UI confetti burst triggered on team flag captures (ScreenSpaceOverlay safe).
    /// </summary>
    public class UIConfettiBurst : MonoBehaviour
    {
        private struct Piece
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Velocity;
            public float Spin;
        }

        [SerializeField] private UITheme theme;
        [SerializeField] private int pieceCount = 26;
        [SerializeField] private float lifetime = 1.6f;

        private Piece[] pieces;
        private float timer;
        private bool isPlaying;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            BuildPool();
            SetAllActive(false);
        }

        public void Play(Color teamColor)
        {
            if (pieces == null) BuildPool();
            gameObject.SetActive(true);
            timer = lifetime;
            isPlaying = true;

            Color[] palette =
            {
                teamColor,
                theme != null ? theme.accent : Color.yellow,
                theme != null ? theme.success : Color.green,
                theme != null ? theme.text : Color.white
            };

            for (int i = 0; i < pieces.Length; i++)
            {
                ref Piece p = ref pieces[i];
                if (p.Rect == null) continue;
                p.Rect.gameObject.SetActive(true);
                p.Rect.anchoredPosition = new Vector2(Random.Range(-320f, 320f), Random.Range(-30f, 40f));
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                p.Velocity = new Vector2(Random.Range(-280f, 280f), Random.Range(140f, 380f));
                p.Spin = Random.Range(-380f, 380f);
                if (p.Img != null) p.Img.color = palette[i % palette.Length];
            }
        }

        private void Update()
        {
            if (!isPlaying || pieces == null) return;

            float dt = Time.unscaledDeltaTime;
            timer -= dt;
            float alpha = Mathf.Clamp01(timer / 0.45f);

            for (int i = 0; i < pieces.Length; i++)
            {
                ref Piece p = ref pieces[i];
                if (p.Rect == null) continue;
                p.Velocity.y -= 680f * dt;
                p.Rect.anchoredPosition += p.Velocity * dt;
                p.Rect.Rotate(0f, 0f, p.Spin * dt);
                if (p.Img != null)
                {
                    Color c = p.Img.color;
                    c.a = alpha;
                    p.Img.color = c;
                }
            }

            if (timer <= 0f)
            {
                isPlaying = false;
                SetAllActive(false);
            }
        }

        private void BuildPool()
        {
            pieces = new Piece[pieceCount];
            Sprite sprite = theme != null ? theme.confettiSprite : null;

            for (int i = 0; i < pieceCount; i++)
            {
                var go = new GameObject($"Confetti_{i}", typeof(RectTransform), typeof(Image));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(transform, false);
                rt.sizeDelta = new Vector2(Random.Range(16f, 26f), Random.Range(10f, 16f));

                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.raycastTarget = false;

                pieces[i] = new Piece { Rect = rt, Img = img };
            }
        }

        private void SetAllActive(bool active)
        {
            if (pieces == null) return;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].Rect != null) pieces[i].Rect.gameObject.SetActive(active);
            }
        }
    }
}
