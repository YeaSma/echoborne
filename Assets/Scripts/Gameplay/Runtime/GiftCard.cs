using System;
using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Demircinin ilk iksiri (Emre: "ihtiyacı olduğunu düşündüğü için ilk iksiri ücretsiz verir"). Köye ilk gelişte konuşmadan sonra
    // ya da demirciyle ilk konuşmada: kısa bir satır, ardından şişenin kartı. Bir kez; yalnız klavye-fare oyuncusunda.
    // Batch koşuda ve botta görüntüsüz verilir (ya da hiç: bot almaz).
    public static class SmithGift
    {
        public const string Section = "demirci_hediye";

        public static bool ForceInBatch { get; set; }      // test ve kare çekimi için

        public static void Offer(PlayerController player, Action then)
        {
            if (player == null || !player.RestartsRun || !Smithy.TakeGift(RunProgress.Current))
            {
                then?.Invoke();
                return;
            }
            if (!ForceInBatch && Application.isBatchMode)
            {
                then?.Invoke();
                return;
            }
            DialogueBox.Show(DialogueLibrary.Lines(Section), () => GiftCard.Show(player, Smithy.Gift, then));
        }
    }

    // "Taş Deri iksiri senin": şişe, ne işe yaradığı, hangi tuşla içildiği; solda küçük demirci, dükkânla aynı çerçeve. Tık, E ya da boşlukla kapanır; açıkken oyun durur.
    public class GiftCard : MonoBehaviour
    {
        private const float Enter = 0.22f, Leave = 0.12f, Deaf = 0.4f, Width = 820f, Height = 420f;
        private const float SmithWidth = 340f, Overlap = 40f;

        public static GiftCard Current { get; private set; }

        private PlayerController player;
        private Action done;
        private CanvasGroup all;
        private RectTransform card, bottle, smith;
        private float openedAt, closedAt = -1f;

        public Canvas Canvas { get; private set; }
        public bool Closed { get { return closedAt >= 0f; } }

        public static void Show(PlayerController player, Potion potion, Action done)
        {
            bool allowed = SmithGift.ForceInBatch || !Application.isBatchMode;
            if (!allowed || player == null || !player.RestartsRun || Current != null)
            {
                done?.Invoke();
                return;
            }
            GiftCard c = new GameObject("Hediye").AddComponent<GiftCard>();
            c.player = player;
            c.done = done;
            c.Build(potion);
        }

        public void Close()
        {
            if (Closed)
                return;
            closedAt = Time.unscaledTime;
            GameFreeze.Release(this);
        }

        private void Awake()
        {
            Current = this;
            GameFreeze.Hold(this);
            openedAt = Time.unscaledTime;
        }

        private void Build(Potion potion)
        {
            Vector2 mid = Vector2.one * 0.5f, ml = new Vector2(0f, 0.5f), tl = new Vector2(0f, 1f);
            Color liquid = GearIcons.Potion(potion);
            Canvas = UiKit.Canvas("Canvas", transform, 84);
            RectTransform root = UiKit.Fill("Kart Alani", Canvas.transform);
            all = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Fill("Karartma", root), null, new Color(0.01f, 0.012f, 0.018f, 0.55f));
            UiKit.Image(UiKit.Rect("Isik", root, mid, mid, new Vector2(0f, 40f), new Vector2(1600f, 900f)), UiKit.Soft, new Color(liquid.r, liquid.g, liquid.b, 0.14f));

            // dükkândaki gibi: demirci solda, karta yaslı; kartla birlikte ortalanır [Ö]
            float group = SmithWidth + Width - Overlap, cardX = -group * 0.5f + SmithWidth - Overlap + Width * 0.5f, cardY = 30f;
            float bottom = cardY - Height * 0.5f, smithX = -group * 0.5f + SmithWidth * 0.5f;
            UiKit.Image(UiKit.Rect("Ocak", root, mid, mid, new Vector2(smithX, bottom + 90f), new Vector2(620f, 440f)), UiKit.Soft, new Color(UiKit.Ember.r, UiKit.Ember.g, UiKit.Ember.b, 0.16f));
            smith = UiKit.Rect("Demirci", root, mid, new Vector2(0.5f, 0f), new Vector2(smithX, bottom), new Vector2(SmithWidth, SmithWidth * 4f / 3f));
            LessonArt art = LessonArt.Load();
            Texture2D src = art != null ? art.Smith : null;
            RawImage img = smith.gameObject.AddComponent<RawImage>();
            img.texture = UiKit.Faded(src, 0.28f, 0.2f);
            img.raycastTarget = false;
            img.enabled = src != null;
            if (src != null)
                smith.sizeDelta = new Vector2(SmithWidth, SmithWidth * src.height / (float)src.width);

            card = UiKit.Rect("Kart", root, mid, mid, new Vector2(cardX, cardY), new Vector2(Width, Height));
            UiKit.Image(UiKit.Rect("Golge", card, mid, mid, new Vector2(0f, -12f), new Vector2(Width + 140f, Height + 140f)), UiKit.Soft, new Color(0f, 0f, 0f, 0.6f));
            UiKit.Framed(UiKit.Fill("Govde", card), 1f, 1f);

            bottle = UiKit.Rect("Sise", card, ml, mid, new Vector2(150f, 6f), new Vector2(140f, 168f));
            UiKit.Image(UiKit.Rect("Isik", bottle, mid, mid, Vector2.zero, new Vector2(290f, 290f)), UiKit.Soft, new Color(liquid.r, liquid.g, liquid.b, 0.45f));
            UiKit.Image(UiKit.Fill("Cam", bottle), GearIcons.Bottle(potion), Color.white);

            Text from = UiKit.Label(UiKit.Rect("Ust", card, tl, ml, new Vector2(270f, -70f), new Vector2(480f, 30f)),
                "DEMİRCİDEN", UiKit.Body, 18, UiKit.Brass, TextAnchor.MiddleLeft);
            from.fontStyle = FontStyle.Bold;
            Text title = UiKit.Label(UiKit.Rect("Baslik", card, tl, ml, new Vector2(270f, -116f), new Vector2(500f, 62f)),
                GearIcons.PotionNames[(int)potion] + " iksiri senin", UiKit.Title, 44, UiKit.Gold, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            UiKit.Label(UiKit.Rect("Etki", card, tl, ml, new Vector2(270f, -170f), new Vector2(480f, 36f)),
                "Alınan hasar azalır, " + (int)PotionBelt.Duration + " sn sürer.", UiKit.Body, 24, UiKit.Ink, TextAnchor.MiddleLeft);

            // hangi tuş: 1 2 3, bu şişeninki yanar
            for (int i = 0; i < PotionBelt.Kinds; i++)
            {
                bool mine = i == (int)potion;
                RectTransform key = UiIcons.Key(card, HudMath.PotionKeys[i], new Vector2(-Width * 0.5f + 296f + i * 60f, -62f), new Vector2(46f, 46f), 24);
                if (mine)
                {
                    RectTransform ring = UiKit.Rect("Isik", key, mid, mid, Vector2.zero, new Vector2(80f, 80f));
                    ring.SetAsFirstSibling();
                    UiKit.Image(ring, UiKit.Soft, new Color(liquid.r, liquid.g, liquid.b, 0.8f));
                }
                else
                    key.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
            }
            UiKit.Label(UiKit.Rect("Ipucu", card, mid, ml, new Vector2(-Width * 0.5f + 296f + 3f * 60f - 6f, -62f), new Vector2(200f, 40f)),
                "iksir iç", UiKit.Body, 24, UiKit.Ink, TextAnchor.MiddleLeft);

            RectTransform pill = UiKit.Rect("Devam", card, new Vector2(1f, 0f), mid, new Vector2(-136f, 56f), new Vector2(184f, 56f));
            UiKit.Sheet(pill, UiKit.Plaque, 0.8f, Color.white);
            Text go = UiKit.Label(UiKit.Fill("Yazi", pill), "Sağ ol", UiKit.Body, 26, UiKit.Engraved, TextAnchor.MiddleCenter);
            go.fontStyle = FontStyle.Bold;
            UiKit.Engrave(go);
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
                Destroy(gameObject);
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
            if (all == null)
                return;
            float now = Time.unscaledTime, k = UiKit.EaseOut((now - openedAt) / Enter);
            all.alpha = Closed ? 1f - Mathf.Clamp01((now - closedAt) / Leave) : k;
            card.localScale = Vector3.one * (Closed ? Mathf.Lerp(1f, 0.97f, Mathf.Clamp01((now - closedAt) / Leave)) : Mathf.Lerp(0.95f, 1f, k));
            smith.localScale = card.localScale;
            bottle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.6f) * 4f);
            bottle.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, UiKit.EaseOut((now - openedAt) / 0.35f));
        }
    }
}
