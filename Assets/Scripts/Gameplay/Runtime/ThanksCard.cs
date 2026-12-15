using System;
using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // İlk boss'tan sonra köyde, konuşmanın ardından (Emre, 2026-12-15): "oynadığınız için teşekkür ederiz, devam edebilirsiniz,
    // biz geliştiriyor olacağız." Kısa bir kart; tık, E ya da boşlukla kapanır, oyun köyde sürer. Açıkken oyun durur.
    public class ThanksCard : MonoBehaviour
    {
        private const float Enter = 0.22f, Leave = 0.12f, Deaf = 0.4f;
        private const float Width = 980f, Height = 400f;

        public static bool ForceInBatch { get; set; }     // test ve video çekimi için
        public static ThanksCard Current { get; private set; }

        private PlayerController player;
        private Action done;
        private CanvasGroup all;
        private RectTransform card;
        private float openedAt, closedAt = -1f;

        public Canvas Canvas { get; private set; }
        public bool Closed { get { return closedAt >= 0f; } }

        // yalnız klavye-fare oyuncusunda; batch koşuda ve botta hemen biter
        public static void Show(PlayerController player, Action done)
        {
            bool allowed = ForceInBatch || !Application.isBatchMode;
            if (!allowed || player == null || !player.RestartsRun || Current != null)
            {
                done?.Invoke();
                return;
            }
            ThanksCard c = new GameObject("Tesekkur").AddComponent<ThanksCard>();
            c.player = player;
            c.done = done;
        }

        public void Close()
        {
            if (Closed)
                return;
            closedAt = Time.unscaledTime;
            GameFreeze.Release(this);   // oyun hemen yürür, kart üstünde söner
        }

        private void Awake()
        {
            Current = this;
            GameFreeze.Hold(this);
            openedAt = Time.unscaledTime;
            Canvas = UiKit.Canvas("Canvas", transform, 85);
            RectTransform root = UiKit.Fill("Kart Alani", Canvas.transform);
            all = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Fill("Karartma", root), null, new Color(0.01f, 0.012f, 0.018f, 0.55f));

            Vector2 mid = Vector2.one * 0.5f;
            Color spirit = UiKit.Spirit;
            spirit.a = 0.22f;
            UiKit.Image(UiKit.Rect("Isik", root, mid, mid, new Vector2(0f, 40f), new Vector2(1700f, 900f)), UiKit.Soft, spirit);
            card = UiKit.Rect("Kart", root, mid, mid, new Vector2(0f, 30f), new Vector2(Width, Height));
            UiKit.Image(card, UiKit.Round, UiKit.Panel);
            UiKit.Image(UiKit.Fill("Cerceve", card), UiKit.Ring, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.45f));

            Text title = UiKit.Label(UiKit.Rect("Baslik", card, new Vector2(0.5f, 1f), mid, new Vector2(0f, -88f), new Vector2(Width - 120f, 80f)),
                "Teşekkürler", UiKit.Title, 64, UiKit.Gold, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            UiKit.Image(UiKit.Rect("Cizgi", card, new Vector2(0.5f, 1f), mid, new Vector2(0f, -146f), new Vector2(220f, 2f)), null,
                new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.5f));
            UiKit.Label(UiKit.Rect("Soz", card, mid, mid, new Vector2(0f, -14f), new Vector2(Width - 140f, 50f)),
                "Oynadığınız için teşekkür ederiz.", UiKit.Body, 36, UiKit.Ink, TextAnchor.MiddleCenter);
            UiKit.Label(UiKit.Rect("Not", card, mid, mid, new Vector2(0f, -66f), new Vector2(Width - 140f, 44f)),
                "Devam edebilirsiniz; biz geliştiriyor olacağız.", UiKit.Body, 28, UiKit.Dim, TextAnchor.MiddleCenter);

            RectTransform pill = UiKit.Rect("Devam", card, new Vector2(0.5f, 0f), mid, new Vector2(0f, 62f), new Vector2(200f, 64f));
            UiKit.Image(pill, UiKit.Round, UiKit.Spirit);
            Text go = UiKit.Label(UiKit.Fill("Yazi", pill), "Devam", UiKit.Body, 30, new Color(0.04f, 0.07f, 0.1f), TextAnchor.MiddleCenter);
            go.fontStyle = FontStyle.Bold;
            Animate();
        }

        private void OnDestroy()
        {
            GameFreeze.Release(this);
            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            if (player == null)
            {
                Destroy(gameObject);   // sahne değişti
                return;
            }
            if (!Closed && Time.unscaledTime - openedAt > Deaf && UiInput.Next)
                Close();
            Animate();
            if (Closed && Time.unscaledTime - closedAt >= Leave)
            {
                Action after = done;
                done = null;
                Destroy(gameObject);
                after?.Invoke();
            }
        }

        private void Animate()
        {
            float now = Time.unscaledTime, k = UiKit.EaseOut((now - openedAt) / Enter);
            all.alpha = Closed ? 1f - Mathf.Clamp01((now - closedAt) / Leave) : k;
            card.localScale = Vector3.one * (Closed ? Mathf.Lerp(1f, 0.97f, Mathf.Clamp01((now - closedAt) / Leave)) : Mathf.Lerp(0.95f, 1f, k));
        }
    }
}
