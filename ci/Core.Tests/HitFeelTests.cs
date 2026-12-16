using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class HitFeelTests
    {
        [Fact]
        public void Sarsinti_birikir_tasmaz_ve_soner()
        {
            ShakeModel s = new ShakeModel(2f);
            s.Add(0.4f);
            Assert.Equal(0.16f, s.Strength, 3);
            s.Add(5f);
            Assert.Equal(1f, s.Trauma);
            s.Tick(0.25f);
            Assert.Equal(0.5f, s.Trauma, 3);
            s.Tick(10f);
            Assert.Equal(0f, s.Strength);
        }

        [Fact]
        public void Can_bari_hemen_duser_izi_bekleyip_yetisir()
        {
            HealthBarModel b = new HealthBarModel();
            b.Tick(1f, 0f);
            b.Tick(0.6f, 0.016f);
            Assert.Equal(0.6f, b.Fill);
            Assert.Equal(1f, b.Trail);
            for (int i = 0; i < 10; i++) b.Tick(0.6f, 0.02f);
            Assert.Equal(1f, b.Trail);                 // daha bekliyor
            for (int i = 0; i < 60; i++) b.Tick(0.6f, 0.02f);
            Assert.Equal(0.6f, b.Trail, 3);            // yetişti, altına inmedi
        }

        [Fact]
        public void Can_dolunca_iz_geride_kalmaz()
        {
            HealthBarModel b = new HealthBarModel();
            b.Tick(0.2f, 0f);
            b.Tick(0.9f, 0.016f);
            Assert.Equal(0.9f, b.Fill);
            Assert.Equal(0.9f, b.Trail);
        }

        [Theory]
        [InlineData(10f, 10)]
        [InlineData(0.2f, 1)]
        [InlineData(17.4f, 18)]
        public void Hasar_sayisi_yukari_yuvarlanir_sifir_gorunmez(float amount, int shown)
        {
            Assert.Equal(shown, HitRules.Shown(amount));
        }

        [Theory]
        [InlineData(true, false, true)]
        [InlineData(true, true, false)]    // oyuncuyu öldüren darbe: kalan can sayı gibi okunmasın
        [InlineData(false, true, true)]    // düşmanı öldüren vuruşun sayısı kalır
        [InlineData(false, false, true)]
        public void Oyuncuyu_olduren_darbede_sayi_cikmaz(bool player, bool killed, bool shown)
        {
            Assert.Equal(shown, HitRules.ShowsNumber(player, killed));
        }

        [Fact]
        public void Agir_vurus_buyuk_yazilir_yenen_darbe_daha_cok_sarsar()
        {
            Assert.True(HitRules.Scale(22f) > HitRules.Scale(10f));
            Assert.InRange(HitRules.Scale(9999f), 1f, 1.6f);
            Assert.True(HitRules.TakenTrauma(12f, 100f) > HitRules.DealtTrauma(22f));
            Assert.InRange(HitRules.TakenTrauma(9999f, 100f), 0f, 1f);
        }

        [Fact]
        public void Bossun_bari_uzun_ama_ekrani_kaplamaz()
        {
            float a = HitRules.BarWidth(90f), b = HitRules.BarWidth(200f), c = HitRules.BarWidth(1200f);
            Assert.True(a < b && b < c);
            Assert.True(c < 240f);
        }
    }
}
