using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class DialogueTests
    {
        private static string Folder()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets", "Resources", "Dialogue")))
                dir = Path.GetDirectoryName(dir);
            Assert.NotNull(dir);
            return Path.Combine(dir, "Assets", "Resources", "Dialogue");
        }

        private static DialogueBook Book()
        {
            string json = File.ReadAllText(Path.Combine(Folder(), "diyaloglar.json"));
            return JsonSerializer.Deserialize<DialogueBook>(json, new JsonSerializerOptions { IncludeFields = true });
        }

        [Fact]
        public void Oyundaki_metinler_kurallara_uyar()
        {
            DialogueBook book = Book();
            Assert.True(book.Sections.Sum(s => s.Lines.Length) >= DialogueBook.Required.Length);
            Assert.Empty(book.Problems());
        }

        [Fact]
        public void Her_konusanin_portresi_var()
        {
            foreach (string speaker in DialogueBook.Speakers)
                Assert.True(File.Exists(Path.Combine(Folder(), DialogueBook.Portrait(speaker) + ".png")), speaker);
            Assert.Null(DialogueBook.Portrait(DialogueBook.Narrator));
        }

        [Fact]
        public void Bozuk_kitap_yakalanir()
        {
            DialogueBook book = new DialogueBook
            {
                Sections = new[]
                {
                    new DialogueSection { Id = "boss", Lines = new[]
                    {
                        new DialogueLine { Speaker = "Demirci", Text = " " },
                        new DialogueLine { Speaker = "Kral", Text = "Merhaba." },
                        new DialogueLine { Speaker = "Avcı", Text = new string('a', DialogueBook.MaxText + 1) },
                    } },
                    new DialogueSection { Id = "boss", Lines = new DialogueLine[0] },
                },
            };
            // 3 satır hatası + iki kez + satırsız + eksik 13 bölüm
            Assert.Equal(5 + DialogueBook.Required.Length - 1, book.Problems().Count);
            Assert.Null(book.Lines("yok"));
        }

        [Fact]
        public void Olum_sirasi_ilkten_sonra_doner()
        {
            Assert.Equal(new[] { "ilk_olum", "olum_a", "olum_b", "olum_c", "olum_d", "olum_a" },
                Enumerable.Range(0, 6).Select(DialogueTurns.Death));
            Assert.Equal(new[] { "avci_1", "avci_2", "avci_1" }, Enumerable.Range(0, 3).Select(i => DialogueTurns.Talk("avci", i, 2)));
        }

        [Fact]
        public void Yazi_akar_cumle_sonunda_bekler_ve_tamamlanir()
        {
            const string text = "Dur. Bekle, sonra git.";
            Assert.Equal(1, TypeFlow.Shown(text, 0f));
            // noktadan sonraki nefeste yeni harf çıkmaz
            float afterStop = TypeFlow.PerLetter * 4f;
            Assert.Equal(TypeFlow.Shown(text, afterStop + 0.02f), TypeFlow.Shown(text, afterStop + TypeFlow.Stop - 0.02f));
            Assert.Equal(text.Length, TypeFlow.Shown(text, TypeFlow.Duration(text)));
        }
    }
}
