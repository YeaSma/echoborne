using System;
using System.Collections.Generic;

namespace Echoborne.Gameplay
{
    // Diyalog verisi. Metinler Resources/Dialogue/diyaloglar.json'da; alanlar JsonUtility okusun diye açıktır.
    [Serializable]
    public class DialogueLine
    {
        public string Speaker;
        public string Text;
    }

    [Serializable]
    public class DialogueSection
    {
        public string Id;
        public DialogueLine[] Lines;
    }

    [Serializable]
    public class DialogueBook
    {
        public const int MaxText = 160;                  // kutuya iki satırda sığan
        public const string Narrator = "Echoborne";      // oyunun kendi sözü: portresi yoktur

        // konuşan → portre dosyası
        private static readonly Dictionary<string, string> Portraits = new Dictionary<string, string>
        {
            { "Demirci", "demirci" }, { "Eski Asker", "asker" }, { "Avcı", "avci" }, { "Tüccar", "tuccar" },
        };

        // oyunun istediği bölümler
        public static readonly string[] Required =
        {
            "ilk_olum", "olum_a", "olum_b", "olum_c", "olum_d", "boss",
            "demirci_1", "demirci_2", "demirci_hediye", "asker_1", "asker_2", "avci_1", "avci_2", "tuccar_1", "tuccar_2",
        };

        public DialogueSection[] Sections;

        public static IEnumerable<string> Speakers { get { return Portraits.Keys; } }

        public static string Portrait(string speaker)
        {
            string file;
            return speaker != null && Portraits.TryGetValue(speaker, out file) ? file : null;
        }

        public IReadOnlyList<DialogueLine> Lines(string id)
        {
            if (Sections != null)
                foreach (DialogueSection s in Sections)
                    if (s.Id == id)
                        return s.Lines;
            return null;
        }

        // yazım hataları; boşsa kitap oyuna girebilir
        public List<string> Problems()
        {
            List<string> bad = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            foreach (DialogueSection s in Sections ?? new DialogueSection[0])
            {
                if (string.IsNullOrWhiteSpace(s.Id) || !seen.Add(s.Id))
                    bad.Add("bölüm adı boş ya da iki kez var: " + s.Id);
                if (s.Lines == null || s.Lines.Length == 0)
                {
                    bad.Add(s.Id + ": satır yok");
                    continue;
                }
                foreach (DialogueLine l in s.Lines)
                {
                    if (string.IsNullOrWhiteSpace(l.Text))
                        bad.Add(s.Id + ": boş satır");
                    else if (l.Text.Length > MaxText)
                        bad.Add(s.Id + ": " + l.Text.Length + " karakter: " + l.Text);
                    if (l.Speaker != Narrator && Portrait(l.Speaker) == null)
                        bad.Add(s.Id + ": bilinmeyen konuşan: " + l.Speaker);
                }
            }
            foreach (string id in Required)
                if (!seen.Contains(id))
                    bad.Add("bölüm yok: " + id);
            return bad;
        }
    }

    // Hangi bölümün sırası geldi
    public static class DialogueTurns
    {
        private static readonly string[] Deaths = { "olum_a", "olum_b", "olum_c", "olum_d" };

        // deaths: bu ölümden önce kaç kez ölündü
        public static string Death(int deaths) { return deaths <= 0 ? "ilk_olum" : Deaths[(deaths - 1) % Deaths.Length]; }

        // yanına gidip konuşulan: demirci_1, demirci_2, yine demirci_1
        public static string Talk(string who, int turn, int count) { return who + "_" + (Math.Max(0, turn) % Math.Max(1, count) + 1); }
    }

    // Yazının akışı: kaç harf görünüyor. Cümle sonunda kısa bir nefes alır.
    public static class TypeFlow
    {
        public const float PerLetter = 1f / 62f, Stop = 0.17f, Comma = 0.07f;

        public static int Shown(string text, float seconds)
        {
            float t = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                if (t > seconds)
                    return i;
                t += Cost(text, i);
            }
            return text.Length;
        }

        public static float Duration(string text)
        {
            float t = 0f;
            for (int i = 0; i < text.Length; i++)
                t += Cost(text, i);
            return t;
        }

        private static float Cost(string text, int i)
        {
            char c = text[i];
            bool wordEnd = i + 1 < text.Length && text[i + 1] == ' ';
            return PerLetter + (!wordEnd ? 0f : c == '.' || c == '!' || c == '?' ? Stop : c == ',' ? Comma : 0f);
        }
    }
}
