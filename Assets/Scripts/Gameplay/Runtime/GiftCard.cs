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

    // "Taş Deri iksiri senin": şişe, ne işe yaradığı, hangi tuşla içildiği. Tık, E ya da boşlukla kapanır; açıkken oyun durur.
    public class GiftCard : MonoBehaviour
    {
        private const float Enter = 0.22f, Leave = 0.12f, Deaf = 0.4f, Width = 900f, Height = 470f;

        public static GiftCard Current { get; private set; }

        private PlayerController player;
        private Action done;
        private CanvasGroup all;
        private RectTransform card, bottle;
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
            Vector2 mid = Vector2.one * 0.5f;
            Color liquid = GearIcons.Potion(potion);
            Canvas = UiKit.Canvas("Canvas", transform, 84);
            RectTransform root = UiKit.Fill("Kart Alani", Canvas.transform);
            all = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Fill("Karartma", root), null, new Color(0.01f, 0.012f, 0.018f, 0.55f));
            UiKit.Image(UiKit.Rect("Isik", root, mid, mid, new Vector2(0f, 40f), new Vector2(1600f, 900f)), UiKit.Soft, new Color(liquid.r, liquid.g, liquid.b, 0.16f));

            card = UiKit.Rect("Kart", root, mid, mid, new Vector2(0f, 30f), new Vector2(Width, Height));
            UiKit.Image(card, UiKit.Round, new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, 0.96f));
            UiKit.Image(UiKit.Fill("Cerceve", card), UiKit.Ring, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.45f));

            bottle = UiKit.Rect("Sise", card, new Vector2(0f, 0.5f), mid, new Vector2(180f, 10f), new Vector2(170f, 204f));
            UiKit.Image(UiKit.Rect("Isik", bottle, mid, mid, Vector2.zero, new Vector2(330f, 330f)), UiKit.Soft, new Color(liquid.r, liquid.g, liquid.b, 0.45f));
            UiKit.Image(UiKit.Fill("Cam", bottle), GearIcons.Bottle(potion), Color.white);

            Vector2 ml = new Vector2(0f, 0.5f);
            UiKit.Label(UiKit.Rect("Ust", card, new Vector2(0f, 1f), ml, new Vector2(330f, -86f), new Vector2(520f, 34f)),
                "Demirciden", UiKit.Body, 24, UiKit.Dim, TextAnchor.MiddleLeft);
            Text title = UiKit.Label(UiKit.Rect("Baslik", card, new Vector2(0f, 1f), ml, new Vector2(330f, -140f), new Vector2(540f, 70f)),
                GearIcons.PotionNames[(int)potion] + " iksiri senin", UiKit.Title, 50, UiKit.Gold, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            UiKit.Label(UiKit.Rect("Etki", card, new Vector2(0f, 1f), ml, new Vector2(330f, -208f), new Vector2(520f, 40f)),
                "Alınan hasar azalır, " + (int)PotionBelt.Duration + " sn sürer.", UiKit.Body, 28, UiKit.Ink, TextAnchor.MiddleLeft);

            // hangi tuş: 1 2 3, bu şişeninki yanar
            for (int i = 0; i < PotionBelt.Kinds; i++)
            {
                bool mine = i == (int)potion;
                RectTransform key = UiIcons.Key(card, HudMath.PotionKeys[i], new Vector2(-120f + i * 66f, -70f), new Vector2(52f, 52f), 26);
                if (mine)
                {
                    RectTransform ring = UiKit.Rect("Isik", key, mid, mid, Vector2.zero, new Vector2(86f, 86f));
                    ring.SetAsFirstSibling();
                    UiKit.Image(ring, UiKit.Soft, new Color(liquid.r, liquid.g, liquid.b, 0.8f));
                }
                else
                    key.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
            }
            UiKit.Label(UiKit.Rect("Ipucu", card, mid, ml, new Vector2(64f, -70f), new Vector2(300f, 40f)),
                "iksir iç", UiKit.Body, 28, UiKit.Ink, TextAnchor.MiddleLeft);

            RectTransform pill = UiKit.Rect("Devam", card, new Vector2(1f, 0f), mid, new Vector2(-150f, 60f), new Vector2(200f, 60f));
            UiKit.Image(pill, UiKit.Round, UiKit.Spirit);
            Text go = UiKit.Label(UiKit.Fill("Yazi", pill), "Sağ ol", UiKit.Body, 28, new Color(0.04f, 0.07f, 0.1f), TextAnchor.MiddleCenter);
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
            bottle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.6f) * 4f);
            bottle.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, UiKit.EaseOut((now - openedAt) / 0.35f));
        }
    }
}
