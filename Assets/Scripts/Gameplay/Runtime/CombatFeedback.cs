using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Vuruşun ekrandaki karşılığı (Emre, 2026-12-15): hasar alan düşmanın üstünde ince can barı, vurulan ve yenen hasarın
    // sayısı, hafif kamera sarsıntısı. Kendini kurar, sahnelerde nesnesi yoktur; eğitim ve test koşusunda kapalıdır.
    public class CombatFeedback : MonoBehaviour
    {
        private const float NumberTime = 0.75f, Rise = 70f, BarHeight = 6f, BarLift = 0.35f;
        private const float Step = 30f;                            // yeni sayı gelince öncekiler bu kadar (px) yukarı itilir
        private const float DeadHold = 0.25f, DeadFade = 0.25f;    // ölenin barı: önce durur, öldüren vuruşun izi okunsun

        private class Bar
        {
            public RectTransform Root;
            public Image Fill, Trail;
            public CanvasGroup Group;
            public HealthBarModel Model;
            public Collider Body;
            public Golem Golem;
            public float Width, DiedAt = -1f;
        }

        private class Number
        {
            public RectTransform Root;
            public Text Text;
            public Damageable Who;
            public Vector3 At;
            public float Born = -10f, Scale, Side, Base, Lift, LiftTo;
            public Color Color;
        }

        private static readonly Color Dealt = new Color(1f, 0.95f, 0.82f), Heavy = new Color(1f, 0.78f, 0.36f);
        private static readonly Color Taken = new Color(1f, 0.33f, 0.28f), Healed = new Color(0.55f, 0.95f, 0.6f);

        public static bool ForceInBatch { get; set; }      // test ve video çekimi için
        public static CombatFeedback Instance { get; private set; }

        private readonly Dictionary<Damageable, Bar> bars = new Dictionary<Damageable, Bar>();
        private readonly List<Damageable> gone = new List<Damageable>();
        private readonly Number[] numbers = new Number[28];
        private int next;
        private RectTransform canvas;
        private Camera cam;
        private CameraRig rig;

        public int BarCount { get { return bars.Count; } }
        public string LastNumber { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!Application.isBatchMode || ForceInBatch)
                Create();
        }

        public static void Create()
        {
            if (Instance != null)
                return;
            GameObject go = new GameObject("Vurus Geri Bildirimi");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<CombatFeedback>();
        }

        private void Awake()
        {
            canvas = UiKit.Canvas("Canvas", transform, 10).GetComponent<RectTransform>();
            for (int i = 0; i < numbers.Length; i++)
            {
                Number n = numbers[i] = new Number();
                // alt kenarından büyür: doğarken iri olsa da aşağıdaki bara taşmaz
                n.Root = UiKit.Rect("Sayi", canvas, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(240f, 60f));
                n.Text = UiKit.Label(n.Root, "", UiKit.Body, 34, Color.white, TextAnchor.MiddleCenter);
                n.Text.fontStyle = FontStyle.Bold;
                Outline line = n.Root.gameObject.AddComponent<Outline>();
                line.effectColor = new Color(0f, 0f, 0f, 0.75f);
                line.effectDistance = new Vector2(1.6f, -1.6f);
                n.Root.gameObject.SetActive(false);
            }
        }

        private void OnEnable() { Damageable.AnyDamaged += OnDamaged; Damageable.AnyHealed += OnHealed; }
        private void OnDisable() { Damageable.AnyDamaged -= OnDamaged; Damageable.AnyHealed -= OnHealed; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnDamaged(Damageable who, float amount, Vector3 from)
        {
            bool player = who.Team == Team.Player;
            // oyuncuyu öldüren darbe kalan cana kırpılmıştır ("100" gibi okunur); ölümü ışık ve gövde anlatır
            if (HitRules.ShowsNumber(player, who.IsDead))
                Show(who, HitRules.Shown(amount).ToString(), player ? Taken : amount >= 18f ? Heavy : Dealt, HitRules.Scale(amount));
            if (rig != null)
                rig.Shake(player ? HitRules.TakenTrauma(amount, who.Health.Max) : HitRules.DealtTrauma(amount));
            if (!player && !bars.ContainsKey(who))
                AddBar(who);
        }

        private void OnHealed(Damageable who, float amount)
        {
            if (who.Team == Team.Player)
                Show(who, "+" + HitRules.Shown(amount), Healed, 1.1f);
        }

        private static float Top(Damageable who, Collider body)
        {
            return body != null && body.enabled ? body.bounds.max.y : who.transform.position.y + 1.9f;
        }

        private void Show(Damageable who, string text, Color color, float scale)
        {
            // aynı kişinin havadaki sayıları yenisine yer açar: art arda gelenler üst üste binmez
            foreach (Number o in numbers)
                if (o.Who == who && Time.time - o.Born < NumberTime)
                    o.LiftTo += Step * scale;
            Number n = numbers[next];
            next = (next + 1) % numbers.Length;
            Vector3 p = who.transform.position;
            // düşmanda sayı barın hemen üstünden doğar, bar hep görünür kalır
            bool player = who.Team == Team.Player;
            n.Who = who;
            n.At = new Vector3(p.x, Top(who, who.GetComponent<Collider>()) + (player ? 0.15f : BarLift), p.z);
            n.Base = player ? 0f : BarHeight;
            n.Lift = n.LiftTo = 0f;
            n.Side = (next % 3 - 1) * 26f + Random.Range(-8f, 8f);
            n.Born = Time.time;
            n.Scale = scale;
            n.Color = color;
            n.Text.text = LastNumber = text;
            n.Root.gameObject.SetActive(true);
        }

        private void AddBar(Damageable who)
        {
            Bar b = new Bar { Width = HitRules.BarWidth(who.Health.Max), Body = who.GetComponent<Collider>(), Golem = who.GetComponent<Golem>() };
            b.Root = UiKit.Rect("Can " + who.name, canvas, Vector2.zero, Vector2.one * 0.5f, Vector2.zero, new Vector2(b.Width + 4f, BarHeight + 4f));
            b.Root.SetAsFirstSibling();
            b.Group = b.Root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(b.Root, null, new Color(0f, 0f, 0f, 0.72f));
            b.Trail = Part(b, "Iz", new Color(1f, 0.86f, 0.62f, 0.9f));
            b.Fill = Part(b, "Can", new Color(0.86f, 0.2f, 0.13f));
            b.Model.Tick(1f, 0f);   // ilk vuruşun izi de görünsün
            bars[who] = b;
        }

        private static Image Part(Bar b, string name, Color color)
        {
            RectTransform r = UiKit.Rect(name, b.Root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(b.Width, BarHeight));
            return UiKit.Image(r, null, color);
        }

        private void LateUpdate()
        {
            if (cam == null)
            {
                cam = Camera.main;
                rig = cam != null ? cam.GetComponent<CameraRig>() : null;
            }
            if (cam == null)
                return;
            foreach (KeyValuePair<Damageable, Bar> e in bars)
                if (!Follow(e.Key, e.Value))
                    gone.Add(e.Key);
            foreach (Damageable d in gone)
            {
                Destroy(bars[d].Root.gameObject);
                bars.Remove(d);
            }
            gone.Clear();
            foreach (Number n in numbers)
                Float(n);
        }

        // false: bar kalkar (öldü, yok oldu, canı doldu)
        private bool Follow(Damageable who, Bar b)
        {
            if (who == null || !who.isActiveAndEnabled)
                return false;
            float health = who.Health.Normalized;
            b.Model.Tick(health, Time.deltaTime);
            // ölende bar bir an durur (öldüren vuruşun açık izi okunur), sonra söner
            if (who.IsDead)
            {
                if (b.DiedAt < 0f)
                    b.DiedAt = Time.time;
                b.Group.alpha = 1f - Mathf.Clamp01((Time.time - b.DiedAt - DeadHold) / DeadFade);
            }
            if (health >= 1f || b.Group.alpha <= 0f)
                return false;
            b.Fill.rectTransform.sizeDelta = new Vector2(b.Width * b.Model.Fill, BarHeight);
            b.Trail.rectTransform.sizeDelta = new Vector2(b.Width * b.Model.Trail, BarHeight);
            Vector3 p = who.transform.position;
            bool seen = Place(b.Root, new Vector3(p.x, Top(who, b.Body) + BarLift, p.z), Vector2.zero);
            b.Root.localScale = seen && (b.Golem == null || !b.Golem.IsAsleep) ? Vector3.one : Vector3.zero;
            return true;
        }

        private void Float(Number n)
        {
            float t = (Time.time - n.Born) / NumberTime;
            if (t >= 1f)
            {
                if (n.Root.gameObject.activeSelf)
                    n.Root.gameObject.SetActive(false);
                return;
            }
            float up = UiKit.EaseOut(t);
            n.Lift = Mathf.Lerp(n.Lift, n.LiftTo, 1f - Mathf.Exp(-18f * Time.deltaTime));
            bool seen = Place(n.Root, n.At, new Vector2(n.Side * up, n.Base + Rise * up + n.Lift));
            // doğarken bir an iri, sonra oturur; sonda söner
            float pop = Mathf.Lerp(1.45f, 1f, UiKit.EaseOut(t / 0.22f));
            n.Root.localScale = seen ? Vector3.one * (n.Scale * pop) : Vector3.zero;
            Color c = n.Color;
            c.a = Mathf.Clamp01((1f - t) / 0.35f);
            n.Text.color = c;
        }

        private bool Place(RectTransform r, Vector3 world, Vector2 offset)
        {
            Vector3 v = cam.WorldToViewportPoint(world);
            r.anchoredPosition = new Vector2(v.x * canvas.rect.width, v.y * canvas.rect.height) + offset;
            return v.z > 0f;
        }
    }
}
