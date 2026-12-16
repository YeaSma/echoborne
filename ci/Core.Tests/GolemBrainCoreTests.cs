using System;
using System.Collections.Generic;
using System.IO;
using Echoborne.AI;
using Xunit;

namespace Echoborne.AI.Tests
{
    public class GolemObservationTests
    {
        private static GolemSenses Senses(float forward, int slots = 1)
        {
            return new GolemSenses
            {
                PlayerForward = forward,
                OwnHealth = 1f,
                PlayerHealth = 1f,
                SlotMin = new[] { 0f, 1.25f, 0.8f, 0f },
                SlotMax = new[] { 4f, 7.95f, 14f, 18f },
                SlotCooldown = new[] { 0f, 0.5f, 1f, 0f },
                SlotsUsed = slots,
                FreeToward = 5f, FreeAway = 5f, FreeLeft = 5f, FreeRight = 5f,
            };
        }

        [Fact]
        public void Boyut_duzenle_ayni_ve_ag_cikisi_dokuz_aksiyon()
        {
            Assert.Equal(GolemObservation.Size, GolemObservation.Build(Senses(3f)).Length);
            Assert.Equal(9, GolemLayout.ActionCount);
            Assert.Equal(5, GolemLayout.ActionOf(0));
            Assert.Equal(3, GolemLayout.SlotOf(8));
        }

        [Fact]
        public void Her_cagri_yeni_dizi_dondurur()
        {
            // deneyim belleği diziyi kopyalamadan tutar; ortak dizi bütün deneyimleri aynı duruma çevirirdi
            GolemSenses s = Senses(3f);
            Assert.NotSame(GolemObservation.Build(s), GolemObservation.Build(s));
        }

        [Theory]
        [InlineData(2f, 0f, 4f, -0.4f)]     // içeride, iki kenara 2 m
        [InlineData(3.5f, 0f, 4f, -0.1f)]   // içeride, dış kenara 0,5 m
        [InlineData(6f, 0f, 4f, 0.4f)]      // dışarıda, 2 m uzak
        [InlineData(0.5f, 1.25f, 7.95f, 0.15f)]   // alt sınırdan yakın: "çok yakın" da artı görünür
        [InlineData(40f, 0f, 4f, 2f)]       // çok uzak kırpılır
        [InlineData(0.1f, 0f, 4f, -0.78f)]  // iç sınırı yok: dipteki oyuncu kenarda değil, derinde görünür
        public void Menzil_payi_aralik_icinde_eksi_disinda_arti(float d, float min, float max, float expected)
        {
            Assert.Equal(expected, GolemObservation.Margin(d, min, max), 3);
        }

        [Fact]
        public void Yere_vurma_payi_cemberin_merkezinden_olculur()
        {
            // oyuncu golemin 4 m yanında; çember golemin 1,5 m önünde, yarıçapı 4,4: merkeze uzaklık ~4,27 → içeride ama kenarda
            GolemSenses s = Senses(0f, slots: 4);
            s.PlayerRight = 4f;
            s.PlayerForward = 0f;
            s.SlotMin = new[] { 0f, 1.25f, 0.8f, 0f };
            s.SlotMax = new[] { 4.4f, 7.95f, 14f, 18f };
            s.SlotDistance = new[] { 9f, float.NaN, float.NaN, float.NaN };   // çemberin merkezi arkada kalmış olsun
            float[] o = GolemObservation.Build(s);
            Assert.True(o[9] > 0f, "Çemberin dışındaki oyuncu yere vurmada menzil içinde görünmemeli.");
            Assert.True(o[10] < 0f, "Öbür yuvalar oyuncuya uzaklıktan ölçülür.");
        }

        [Fact]
        public void Bos_yuva_hic_yetismeyen_ve_hazir_gorunur()
        {
            float[] a = GolemObservation.Build(Senses(2f, slots: 1));
            int margins = 9, cooldowns = 13;
            Assert.True(a[margins] < 0f, "A'nın yere vurması 2 m'de menzil içinde.");
            for (int k = 1; k < 4; k++)
            {
                Assert.Equal(GolemObservation.MarginFar, a[margins + k]);
                Assert.Equal(0f, a[cooldowns + k]);
            }
        }

        [Fact]
        public void Kit_etiketi_yok_ayni_durumdaki_A_ve_B_yakin_vurusu_ayni_gorur()
        {
            float[] a = GolemObservation.Build(Senses(2f, slots: 1));
            float[] b = GolemObservation.Build(Senses(2f, slots: 3));
            Assert.Equal(a[9], b[9]);      // yuva 0'ın payı
            Assert.Equal(a[13], b[13]);    // yuva 0'ın beklemesi
        }

        [Fact]
        public void Silah_one_hot_tek_bir_bit()
        {
            GolemSenses s = Senses(3f);
            s.Weapon = 1;
            float[] o = GolemObservation.Build(s);
            Assert.Equal(new[] { 0f, 1f, 0f }, new[] { o[27], o[28], o[29] });
        }
    }

    public class GolemShapingTests
    {
        private static GolemSenses Senses(float forward, float cooldown0 = 0f)
        {
            return new GolemSenses
            {
                PlayerForward = forward,
                SlotMin = new[] { 0f },
                SlotMax = new[] { 4f },
                SlotCooldown = new[] { cooldown0 },
                SlotsUsed = 1,
            };
        }

        [Fact]
        public void Hazir_saldirinin_menziline_uzaklik_eksi_potansiyel()
        {
            Assert.Equal(-0.2f, GolemShaping.Potential(Senses(6f)), 4);
            Assert.Equal(0f, GolemShaping.Potential(Senses(3f)), 4);            // menzilde
            // bekleme süresi potansiyeli değiştirmez: uzaktan boşa vurmak ödül getirmesin
            Assert.Equal(-0.2f, GolemShaping.Potential(Senses(6f, cooldown0: 0.5f)), 4);
        }

        [Fact]
        public void Gecise_gamma_phi_yeni_eksi_phi_eski_eklenir_bitiste_phi_sifir()
        {
            var sink = new GolemTransitionTests.Sink();
            var t = new GolemTransitions(sink, 0.97f);
            t.Decide(new[] { 1f }, GolemLayout.Approach, DecisionKind.Move, potential: -0.5f);
            t.Decide(new[] { 2f }, GolemLayout.Approach, DecisionKind.Move, potential: -0.2f);
            Assert.Equal(0.97f * -0.2f + 0.5f, sink.All[0].r, 4);
            t.Die(new[] { 3f });
            Assert.Equal(0.2f, sink.All[1].r, 4);
        }
    }

    public class GolemTransitionTests
    {
        internal sealed class Sink : IExperienceSink
        {
            public readonly List<(float[] s, int a, float r, float[] s2, bool done)> All = new List<(float[], int, float, float[], bool)>();
            public void Remember(float[] s, int a, float r, float[] s2, bool done) { All.Add((s, a, r, s2, done)); }
        }

        private static float[] S(float v) { return new[] { v }; }

        [Fact]
        public void Yurume_gecisi_sonraki_kararda_yazilir()
        {
            Sink sink = new Sink();
            var t = new GolemTransitions(sink);
            t.Decide(S(1), GolemLayout.Approach, DecisionKind.Move);
            Assert.Empty(sink.All);
            t.Decide(S(2), GolemLayout.Stay, DecisionKind.Move);
            Assert.Single(sink.All);
            Assert.Equal(1f, sink.All[0].s[0]);
            Assert.Equal(2f, sink.All[0].s2[0]);
            Assert.Equal(0f, sink.All[0].r);
            Assert.False(sink.All[0].done);
        }

        [Fact]
        public void Bosa_giden_aksiyon_kucuk_ceza()
        {
            Sink sink = new Sink();
            var t = new GolemTransitions(sink);
            t.Decide(S(1), GolemLayout.ActionOf(3), DecisionKind.Wasted);
            t.Decide(S(2), GolemLayout.Stay, DecisionKind.Move);
            Assert.Equal(GolemReward.Wasted, sink.All[0].r);
        }

        [Fact]
        public void Saldiri_gecisi_kapaninca_isabetlerin_toplamiyla_yazilir()
        {
            Sink sink = new Sink();
            var t = new GolemTransitions(sink);
            t.Decide(S(1), GolemLayout.ActionOf(2), DecisionKind.AttackStarted, castNumber: 7);
            t.Decide(S(2), GolemLayout.Stay, DecisionKind.Move);       // hareket bitti, toplar havada
            Assert.Empty(sink.All);
            t.Landed(7, 12f);
            t.Landed(7, 12f);
            t.Closed(7);
            Assert.Single(sink.All);
            Assert.Equal(GolemLayout.ActionOf(2), sink.All[0].a);
            Assert.Equal(GolemReward.Hit(24f), sink.All[0].r, 4);
            Assert.Equal(2f, sink.All[0].s2[0]);
        }

        [Fact]
        public void Iska_kucuk_eksi()
        {
            Sink sink = new Sink();
            var t = new GolemTransitions(sink);
            t.Decide(S(1), GolemLayout.ActionOf(0), DecisionKind.AttackStarted, castNumber: 1);
            t.Closed(1);                 // önce kapandı, s' henüz yok
            Assert.Empty(sink.All);
            t.Decide(S(2), GolemLayout.Stay, DecisionKind.Move);
            Assert.Single(sink.All);
            Assert.Equal(GolemReward.Miss, sink.All[0].r);
        }

        [Fact]
        public void Kombo_her_vurus_ayri_gecis()
        {
            Sink sink = new Sink();
            var t = new GolemTransitions(sink);
            t.Decide(S(1), GolemLayout.ActionOf(0), DecisionKind.AttackStarted, castNumber: 1);
            t.Landed(1, 25f);
            // pencerede TryAttack(0): önceki vuruş çağrının içinde kapanır, sonra yeni karar yazılır
            t.Closed(1);
            t.Decide(S(2), GolemLayout.ActionOf(0), DecisionKind.AttackStarted, castNumber: 2);
            Assert.Single(sink.All);
            Assert.Equal(GolemReward.Hit(25f), sink.All[0].r, 4);
            t.Closed(2);
            t.Decide(S(3), GolemLayout.Retreat, DecisionKind.Move);
            Assert.Equal(2, sink.All.Count);
            Assert.Equal(GolemReward.Miss, sink.All[1].r);
        }

        [Fact]
        public void Nisan_kaydiran_karar_akis_sirasindaki_isabeti_alir()
        {
            Sink sink = new Sink();
            var t = new GolemTransitions(sink);
            t.Decide(S(1), GolemLayout.ActionOf(1), DecisionKind.AttackStarted, castNumber: 4);
            t.Decide(S(2), GolemLayout.CircleLeft, DecisionKind.Move, leadsCast: 4);
            t.Landed(4, 12f);
            t.Decide(S(3), GolemLayout.Stay, DecisionKind.Move, leadsCast: 4);
            Assert.Equal(GolemReward.Hit(12f), sink.All[0].r, 4);    // nişanı sola kaydıran karar
            t.Closed(4);
            // saldırının kendisi: isabet var, ıska cezası yok; ödülü yönlendiren kararlara gitti
            var attack = sink.All.Find(e => e.a == GolemLayout.ActionOf(1));
            Assert.Equal(0f, attack.r);
        }

        [Fact]
        public void Olunce_aciklar_bitis_olarak_yazilir_sonraki_haberler_yok_sayilir()
        {
            Sink sink = new Sink();
            var t = new GolemTransitions(sink);
            t.Decide(S(1), GolemLayout.ActionOf(2), DecisionKind.AttackStarted, castNumber: 3);
            t.Decide(S(2), GolemLayout.Retreat, DecisionKind.Move);
            t.Die(S(9));
            Assert.Equal(2, sink.All.Count);
            Assert.All(sink.All, e => Assert.True(e.done));
            t.Landed(3, 12f);
            t.Closed(3);
            t.Decide(S(4), GolemLayout.Stay, DecisionKind.Move);
            Assert.Equal(2, sink.All.Count);
            Assert.Equal(0, t.PendingCount);
        }
    }

    public class ModelStoreTests
    {
        [Fact]
        public void Egitimsiz_mod_hicbir_modeli_okumaz_egitimli_klasore_yazmaz()
        {
            Assert.Empty(ModelStore.ReadOrder(AiMode.Untrained));
            string path = ModelStore.WritePath("veri", AiMode.Untrained);
            Assert.Contains(ModelStore.UntrainedFolder, path);
            Assert.DoesNotContain(ModelStore.TrainedFolder, path.Replace(ModelStore.UntrainedFolder, ""));
        }

        [Fact]
        public void Egitimli_mod_once_bu_surecteki_agini_sonra_gomulu_modeli_okur()
        {
            // oyun açıkken menüden yeniden seçilince bellekteki ağ sürer; oyun yeni açıldıysa gömülü modelden başlar
            Assert.Equal(new[] { ModelSource.Session, ModelSource.Embedded }, ModelStore.ReadOrder(AiMode.Trained));
            Assert.Equal(Path.Combine("veri", "egitimli", "golem.bytes"), ModelStore.WritePath("veri", AiMode.Trained));
        }

        [Fact]
        public void Diskteki_kayit_hicbir_modda_okunmaz()
        {
            // kayıt yalnız yazılır: ikinci açılışta eğitimli mod oyuncunun eski kaydından değil ön eğitimli modelden başlar.
            // Okunabilen kaynaklar yalnız bellekteki ağ ve gömülü model; diske bakan kaynak yok.
            Assert.Equal(new[] { ModelSource.Session, ModelSource.Embedded }, (ModelSource[])Enum.GetValues(typeof(ModelSource)));
        }

        [Fact]
        public void Iki_modun_yazma_yolu_ayri_ve_veri_kokunun_altinda()
        {
            string root = Path.Combine("C:", "kullanici", "veri");
            string a = ModelStore.WritePath(root, AiMode.Trained), b = ModelStore.WritePath(root, AiMode.Untrained);
            Assert.NotEqual(a, b);
            Assert.StartsWith(root, a);
            Assert.StartsWith(root, b);
        }

        [Fact]
        public void Oyuna_gomulu_model_bugunku_duzene_yuklenir()
        {
            // düzen (gözlem 30, aksiyon 9, gizli 64-64) değişirse gömülü model reddedilir: eğitimli mod rastgele başlar
            string dir = AppContext.BaseDirectory, path = null;
            for (int i = 0; i < 8 && dir != null; i++, dir = Path.GetDirectoryName(dir))
            {
                string p = Path.Combine(dir, "Assets", "Resources", "AI", "golem.bytes");
                if (File.Exists(p)) { path = p; break; }
            }
            Assert.NotNull(path);
            var a = new DQNAgent(GolemObservation.Size, GolemLayout.ActionCount, GolemLayout.Hidden, 0.002f, 0.97f, 1f, 0.05f, 0.9995f, 32, 100, 500, 7);
            Assert.True(a.TryLoad(path), "Gömülü model bugünkü ağ düzenine yüklenmedi.");
            Assert.True(a.epsilon < 0.5f, "Gömülü model eğitilmiş görünmüyor (keşif yüksek).");
        }

        [Fact]
        public void Golem_agi_kaydedilip_yuklenir_baska_boyutu_reddeder()
        {
            var a = new DQNAgent(GolemObservation.Size, GolemLayout.ActionCount, GolemLayout.Hidden, 0.002f, 0.97f, 1f, 0.05f, 0.9995f, 32, 100, 500, 3);
            var b = new DQNAgent(GolemObservation.Size, GolemLayout.ActionCount, GolemLayout.Hidden, 0.002f, 0.97f, 1f, 0.05f, 0.9995f, 32, 100, 500, 4);
            Assert.True(b.TryLoad(a.SaveToBytes()));
            var wrong = new DQNAgent(GolemObservation.Size - 1, GolemLayout.ActionCount, GolemLayout.Hidden, 0.002f, 0.97f, 1f, 0.05f, 0.9995f, 32, 100, 500, 5);
            Assert.False(wrong.TryLoad(a.SaveToBytes()));
        }
    }
}
