using System;
using System.Collections.Generic;
using System.Numerics;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Gameplay.Tests
{
    public class CooldownTests
    {
        [Fact]
        public void Baslangicta_hazir_kullaninca_sure_dolana_kadar_degil()
        {
            Cooldown c = new Cooldown(2f);
            Assert.True(c.IsReady(0f));
            Assert.True(c.TryTrigger(10f));
            Assert.False(c.IsReady(11.9f));
            Assert.False(c.TryTrigger(11.9f));
            Assert.True(c.IsReady(12f));
        }

        [Fact]
        public void Hazir_degilken_tetiklemek_sureyi_uzatmaz()
        {
            Cooldown c = new Cooldown(2f);
            c.TryTrigger(0f);
            c.TryTrigger(1f);
            Assert.True(c.IsReady(2f));
        }

        [Fact]
        public void Normalized_1den_0a_iner()
        {
            Cooldown c = new Cooldown(4f);
            Assert.Equal(0f, c.Normalized(0f));
            c.TryTrigger(0f);
            Assert.Equal(1f, c.Normalized(0f));
            Assert.Equal(0.5f, c.Normalized(2f), 3);
            Assert.Equal(0f, c.Normalized(5f));
        }

        [Fact]
        public void Reset_hemen_hazir_yapar()
        {
            Cooldown c = new Cooldown(5f);
            c.TryTrigger(0f);
            c.Reset();
            Assert.True(c.IsReady(0.1f));
        }

        [Fact]
        public void Negatif_sure_hata()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Cooldown(-1f));
        }
    }

    public class ComboTrackerTests
    {
        [Fact]
        public void Pencere_icinde_adimlar_ilerler_sonra_basa_doner()
        {
            ComboTracker c = new ComboTracker(3, 0.5f);
            Assert.Equal(0, c.Advance(0f));
            Assert.Equal(1, c.Advance(0.3f));
            Assert.Equal(2, c.Advance(0.6f));
            Assert.True(c.IsFinisher(2));
            Assert.Equal(0, c.Advance(0.9f)); // son adımdan sonra baştan
        }

        [Fact]
        public void Pencere_kacinca_basa_doner()
        {
            ComboTracker c = new ComboTracker(3, 0.5f);
            c.Advance(0f);
            Assert.Equal(0, c.Advance(0.51f));
        }

        [Fact]
        public void Reset_sonrasi_ilk_adim()
        {
            ComboTracker c = new ComboTracker(3, 1f);
            c.Advance(0f);
            c.Reset();
            Assert.Equal(0, c.Advance(0.1f));
        }
    }

    public class HealthModelTests
    {
        [Fact]
        public void Hasar_canin_altina_inmez_ve_olum_bildirilir()
        {
            HealthModel h = new HealthModel(30f);
            Assert.Equal(20f, h.TakeDamage(20f));
            Assert.Equal(10f, h.TakeDamage(50f));
            Assert.True(h.IsDead);
            Assert.Equal(0f, h.TakeDamage(5f));
        }

        [Fact]
        public void Iyilesme_maksimumu_gecmez_oluye_islemez()
        {
            HealthModel h = new HealthModel(100f);
            h.TakeDamage(30f);
            Assert.Equal(30f, h.Heal(50f));
            Assert.Equal(100f, h.Current);
            h.TakeDamage(100f);
            Assert.Equal(0f, h.Heal(10f));
        }

        [Fact]
        public void Sifir_ya_da_negatif_hasar_islemez()
        {
            HealthModel h = new HealthModel(10f);
            Assert.Equal(0f, h.TakeDamage(0f));
            Assert.Equal(0f, h.TakeDamage(-5f));
            Assert.Equal(10f, h.Current);
        }

        [Fact]
        public void SetMax_eksik_cani_korur()
        {
            HealthModel h = new HealthModel(100f);
            h.TakeDamage(40f);
            h.SetMax(150f);
            Assert.Equal(110f, h.Current);
        }

        [Fact]
        public void Reset_tam_can()
        {
            HealthModel h = new HealthModel(10f);
            h.TakeDamage(10f);
            h.Reset();
            Assert.False(h.IsDead);
            Assert.Equal(1f, h.Normalized);
        }
    }

    public class CameraFramingTests
    {
        private static readonly CameraFramingSettings S = CameraFramingSettings.Default;

        [Fact]
        public void Dusman_yoksa_odak_oyuncu_uzaklik_en_kisa()
        {
            CameraFrame f = CameraFraming.Compute(new Vector2(3f, 4f), new List<Vector2>(), S);
            Assert.Equal(new Vector2(3f, 4f), f.Focus);
            Assert.Equal(S.MinDistance, f.Distance);
            Assert.Equal(0, f.EngagedCount);
        }

        [Fact]
        public void Uzaktaki_dusman_hesaba_girmez()
        {
            List<Vector2> enemies = new List<Vector2> { new Vector2(100f, 0f) };
            CameraFrame f = CameraFraming.Compute(Vector2.Zero, enemies, S);
            Assert.Equal(Vector2.Zero, f.Focus);
            Assert.Equal(0, f.EngagedCount);
        }

        [Fact]
        public void Yakin_dusmanla_odak_aradadir()
        {
            List<Vector2> enemies = new List<Vector2> { new Vector2(10f, 0f) };
            CameraFrame f = CameraFraming.Compute(Vector2.Zero, enemies, S);
            Assert.Equal(10f * S.FocusWeight, f.Focus.X, 3);
            Assert.Equal(0f, f.Focus.Y, 3);
            Assert.Equal(1, f.EngagedCount);
            Assert.True(f.Distance > S.MinDistance);
        }

        [Fact]
        public void Kalabalikta_odak_ortalamaya_gore()
        {
            List<Vector2> enemies = new List<Vector2> { new Vector2(4f, 4f), new Vector2(4f, -4f) };
            CameraFrame f = CameraFraming.Compute(Vector2.Zero, enemies, S);
            Assert.Equal(4f * S.FocusWeight, f.Focus.X, 3);
            Assert.Equal(0f, f.Focus.Y, 3);
            Assert.Equal(2, f.EngagedCount);
        }

        [Fact]
        public void Uzaklik_sinirlari_asmaz()
        {
            List<Vector2> enemies = new List<Vector2> { new Vector2(17.9f, 0f) };
            CameraFramingSettings wide = S;
            wide.DistancePerSpread = 10f;
            CameraFrame f = CameraFraming.Compute(Vector2.Zero, enemies, wide);
            Assert.Equal(S.MaxDistance, f.Distance);
        }

        [Fact]
        public void Null_liste_dusmansiz_sayilir()
        {
            CameraFrame f = CameraFraming.Compute(Vector2.One, null, S);
            Assert.Equal(Vector2.One, f.Focus);
        }
    }
}
