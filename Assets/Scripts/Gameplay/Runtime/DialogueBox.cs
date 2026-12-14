using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Ekranın altındaki konuşma kutusu (Emre'nin çizimi, 2026-12-15): solda yuvarlak portre, yanında isim ve akan yazı.
    // Tıklama, boşluk ya da E önce yazıyı tamamlar, sonra ilerletir. Sürerken oyuncu donar, zaman akar.
    public class DialogueBox : MonoBehaviour
    {
        private const float BoxWidth = 1120f, BoxHeight = 196f, Bottom = 54f, Face = 232f, NoFaceShift = 96f;
        private const float EnterTime = 0.2f, ExitTime = 0.13f, SwapTime = 0.16f, ReleaseWait = 0.4f;
        private const string Hidden = "<color=#00000000>";

        public static bool ForceInBatch { get; set; }     // test ve video çekimi için
        public static DialogueBox Instance { get; private set; }
        public static bool IsOpen { get { return Instance != null && Instance.open; } }
        // şu an konuşan; kutu kapalıyken null. Köylüler bununla kendi sırasını bilir.
        public static string Speaker { get { return IsOpen ? Instance.lines[Instance.index].Speaker : null; } }

        private IReadOnlyList<DialogueLine> lines;
        private Action done;
        private PlayerController player;
        private bool open, hadPlayer, wasFrozen;
        private int index, openedFrame, shownLetters = -1;
        private float openedAt, lineAt, swapAt, closedAt = -1f;

        private CanvasGroup group;
        private RectTransform root, box, face, words, key;
        private RawImage portrait;
        private CanvasGroup faceGroup, wordGroup, keyGroup;
        private Text title, text;

        public int Index { get { return index; } }
        public string Shown { get { return open ? lines[index].Text.Substring(0, shownLetters) : ""; } }
        public Canvas Canvas { get; private set; }
        private bool Complete { get { return shownLetters >= lines[index].Text.Length; } }

        // Kutuyu açar. Ekranı kaplayan her şey gibi yalnız klavye-fare oyuncusunda çalışır; bot ve eğitimde hemen biter.
        public static void Show(IReadOnlyList<DialogueLine> lines, Action done = null)
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            bool allowed = ForceInBatch || (!Application.isBatchMode && (player == null || player.RestartsRun));
            if (!allowed || lines == null || lines.Count == 0)
            {
                done?.Invoke();
                return;
            }
            if (Instance == null)
            {
                GameObject go = new GameObject("Diyalog");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<DialogueBox>();
            }
            Instance.Open(lines, done, player);
        }

        // önce yazıyı tamamlar, sonra sıradaki satıra geçer, sonuncudan sonra kapatır
        public static void Advance()
        {
            if (IsOpen)
                Instance.Step();
        }

        private void Open(IReadOnlyList<DialogueLine> what, Action after, PlayerController who)
        {
            // açıkken yenisi gelirse öncekinin oyuncusu donuk sayılmaz
            bool continues = open || closedAt >= 0f;
            if (!continues || who != player)
                wasFrozen = who != null && who.Frozen;
            lines = what;
            done = after;
            player = who;
            hadPlayer = who != null;
            if (who != null)
                who.Frozen = true;
            open = true;
            closedAt = -1f;
            openedAt = Time.unscaledTime;
            openedFrame = Time.frameCount;
            index = -1;
            root.gameObject.SetActive(true);
            NextLine();
        }

        private void NextLine()
        {
            string before = index >= 0 ? lines[index].Speaker : null;
            index++;
            DialogueLine l = lines[index];
            lineAt = Time.unscaledTime;
            shownLetters = -1;
            if (l.Speaker != before)
                SetSpeaker(l.Speaker);
            Write();
        }

        private void SetSpeaker(string speaker)
        {
            string file = DialogueBook.Portrait(speaker);
            bool hasFace = file != null;
            face.gameObject.SetActive(hasFace);
            if (hasFace)
                portrait.texture = DialogueLibrary.Portrait(file);
            title.text = speaker;
            title.color = hasFace ? UiKit.Gold : UiKit.Spirit;
            words.offsetMin = new Vector2(hasFace ? Face * 0.5f + 34f : 48f, 0f);
            box.anchoredPosition = new Vector2(hasFace ? NoFaceShift * 0.5f : 0f, Bottom);
            swapAt = Time.unscaledTime;
        }

        private void Step()
        {
            if (!Complete)
            {
                lineAt = -1000f;   // yazı tamamlanır
                Write();
            }
            else if (index + 1 < lines.Count)
                NextLine();
            else
            {
                open = false;
                closedAt = Time.unscaledTime;
            }
        }

        private void Write()
        {
            string full = lines[index].Text;
            int n = TypeFlow.Shown(full, Time.unscaledTime - lineAt);
            if (n == shownLetters)
                return;
            shownLetters = n;
            // kalanı saydam yazılır: satır sonu baştan bellidir, sözcük yazılırken alt satıra atlamaz
            text.text = n >= full.Length ? full : full.Substring(0, n) + Hidden + full.Substring(n) + "</color>";
        }

        private void Update()
        {
            if (hadPlayer && player == null)
            {
                // sahne değişti: konuşacak kimse kalmadı
                hadPlayer = open = false;
                closedAt = -1f;
                done = null;
                root.gameObject.SetActive(false);
                return;
            }
            float now = Time.unscaledTime;
            if (open)
            {
                if (Time.frameCount > openedFrame && Pressed())
                    Step();
                if (open)
                    Write();
            }
            else if (closedAt >= 0f && now - closedAt >= ExitTime && (!Held() || now - closedAt > ReleaseWait))
                Finish();
            Animate(now);
        }

        // kapatan basış bırakılınca oyuncu çözülür: aynı tıklama kılıca, boşluk atılmaya geçmez
        private void Finish()
        {
            closedAt = -1f;
            root.gameObject.SetActive(false);
            if (player != null)
                player.Frozen = wasFrozen;
            hadPlayer = false;
            Action after = done;
            done = null;
            after?.Invoke();
        }

        private static bool Pressed()
        {
            Mouse m = Mouse.current;
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            return (m != null && m.leftButton.wasPressedThisFrame)
                || (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                || (g != null && (g.buttonSouth.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame));
        }

        private static bool Held()
        {
            Mouse m = Mouse.current;
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            return (m != null && m.leftButton.isPressed) || (k != null && (k.spaceKey.isPressed || k.eKey.isPressed))
                || (g != null && (g.buttonSouth.isPressed || g.rightShoulder.isPressed));
        }

        private void Animate(float now)
        {
            if (!root.gameObject.activeSelf)
                return;
            float show = open ? UiKit.EaseOut((now - openedAt) / EnterTime) : 1f - Mathf.Clamp01((now - closedAt) / ExitTime);
            group.alpha = show;
            root.anchoredPosition = new Vector2(0f, open ? Mathf.Lerp(-18f, 0f, show) : 0f);
            root.localScale = Vector3.one * Mathf.Lerp(open ? 0.97f : 0.985f, 1f, show);

            float swap = UiKit.EaseOut((now - swapAt) / SwapTime);
            face.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, swap);
            faceGroup.alpha = Mathf.Lerp(0.35f, 1f, swap);
            wordGroup.alpha = Mathf.Lerp(0.2f, 1f, swap);

            // yazı bitince "E" belirir ve hafifçe inip kalkar
            bool ready = open && Complete;
            keyGroup.alpha = Mathf.MoveTowards(keyGroup.alpha, ready ? 1f : 0f, Time.unscaledDeltaTime / 0.15f);
            key.anchoredPosition = new Vector2(-26f, 20f + (ready ? Mathf.Sin(now * 3.6f) * 2.5f : 0f));
        }

        // ---------------- kurulum ----------------

        private void Awake()
        {
            Canvas = UiKit.Canvas("Canvas", transform, 40);
            root = UiKit.Fill("Konusma", Canvas.transform);
            group = root.gameObject.AddComponent<CanvasGroup>();

            // kutunun altındaki karartı: açık renkli zeminde de okunur
            RectTransform shade = UiKit.Rect("Karartma", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(2300f, 720f));
            UiKit.Image(shade, UiKit.Soft, new Color(0f, 0f, 0f, 0.5f));

            box = UiKit.Rect("Kutu", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Bottom), new Vector2(BoxWidth, BoxHeight));
            UiKit.Image(box, UiKit.Round, UiKit.Panel);
            UiKit.Image(UiKit.Fill("Cerceve", box), UiKit.Ring, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.4f));

            words = UiKit.Fill("Sozler", box);
            words.offsetMax = new Vector2(-44f, 0f);
            wordGroup = words.gameObject.AddComponent<CanvasGroup>();
            RectTransform name = UiKit.Rect("Isim", words, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -22f), new Vector2(600f, 42f));
            title = UiKit.Label(name, "", UiKit.Title, 32, UiKit.Gold, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            RectTransform body = UiKit.Fill("Yazi", words);
            body.offsetMin = new Vector2(0f, 20f);
            body.offsetMax = new Vector2(0f, -70f);
            text = UiKit.Label(body, "", UiKit.Body, 30, UiKit.Ink, TextAnchor.UpperLeft);
            text.lineSpacing = 1.08f;

            key = UiKit.Rect("Tus", box, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 20f), new Vector2(34f, 34f));
            keyGroup = key.gameObject.AddComponent<CanvasGroup>();
            keyGroup.alpha = 0f;
            UiKit.Image(key, UiKit.Ring, UiKit.Dim).pixelsPerUnitMultiplier = 2f;
            UiKit.Label(UiKit.Fill("Harf", key), "E", UiKit.Body, 19, UiKit.Ink, TextAnchor.MiddleCenter);

            // portre kutunun sol ucuna biner
            face = UiKit.Rect("Portre", box, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(Face, Face));
            faceGroup = face.gameObject.AddComponent<CanvasGroup>();
            UiKit.Image(UiKit.Rect("Altin Halka", face, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.one * (Face + 10f)), UiKit.Disc, UiKit.Gold);
            UiKit.Image(UiKit.Rect("Zemin", face, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.one * (Face + 3f)), UiKit.Disc, new Color(0.035f, 0.04f, 0.05f));
            portrait = UiKit.Fill("Yuz", face).gameObject.AddComponent<RawImage>();
            portrait.raycastTarget = false;
            root.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }

    // Diyalog metinleri ve portreler, Resources/Dialogue'dan; bir kez okunur
    public static class DialogueLibrary
    {
        private static DialogueBook book;

        public static DialogueBook Book
        {
            get
            {
                if (book == null)
                    book = JsonUtility.FromJson<DialogueBook>(Resources.Load<TextAsset>("Dialogue/diyaloglar").text);
                return book;
            }
        }

        public static IReadOnlyList<DialogueLine> Lines(string id)
        {
            IReadOnlyList<DialogueLine> found = Book.Lines(id);
            if (found == null)
                Debug.LogError("Diyalog bölümü yok: " + id);
            return found;
        }

        public static Texture2D Portrait(string file) { return Resources.Load<Texture2D>("Dialogue/" + file); }
    }
}
