using System;
using System.Collections.Generic;
using System.Numerics;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Gameplay.Tests
{
    public class SpawnPickerTests
    {
        private static readonly Vector3[] Obstacles =
        {
            new Vector3(-7f, 9.5f, 1.5f), new Vector3(7f, 9.5f, 1.5f), new Vector3(0f, 0f, 2f),
        };

        [Fact]
        public void Secilen_nokta_her_kurala_uyar()
        {
            SpawnRules rules = SpawnRules.Default;
            Vector2 player = new Vector2(0f, -6f);
            List<Vector2> occupied = new List<Vector2> { new Vector2(5f, 5f) };
            Random rng = new Random(3);
            for (int i = 0; i < 500; i++)
            {
                Assert.True(SpawnPicker.TryPick(rng, rules, player, Obstacles, occupied, out Vector2 p));
                float extent = rules.Half - rules.WallMargin;
                Assert.InRange(p.X, -extent, extent);
                Assert.InRange(p.Y, -extent, extent);
                Assert.True(Vector2.Distance(p, player) >= rules.MinPlayerDistance);
                Assert.True(Vector2.Distance(p, occupied[0]) >= rules.MinOtherDistance);
                foreach (Vector3 o in Obstacles)
                    Assert.True(Vector2.Distance(p, new Vector2(o.X, o.Y)) >= o.Z + rules.BodyRadius);
            }
        }

        [Fact]
        public void Ayni_tohum_ayni_nokta_farkli_tohum_farkli_nokta()
        {
            SpawnRules rules = SpawnRules.Default;
            SpawnPicker.TryPick(new Random(11), rules, Vector2.Zero, Obstacles, null, out Vector2 a);
            SpawnPicker.TryPick(new Random(11), rules, Vector2.Zero, Obstacles, null, out Vector2 b);
            SpawnPicker.TryPick(new Random(12), rules, Vector2.Zero, Obstacles, null, out Vector2 c);
            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
        }

        [Fact]
        public void Noktalar_alana_dagilir_sabit_bir_yere_yigilmaz()
        {
            SpawnRules rules = SpawnRules.Default;
            Random rng = new Random(5);
            int[] quadrant = new int[4];
            for (int i = 0; i < 400; i++)
            {
                SpawnPicker.TryPick(rng, rules, new Vector2(0f, -6f), Obstacles, null, out Vector2 p);
                quadrant[(p.X >= 0f ? 1 : 0) + (p.Y >= 0f ? 2 : 0)]++;
            }
            foreach (int q in quadrant)
                Assert.True(q > 50, "bir çeyrek neredeyse hiç seçilmiyor");
        }

        [Fact]
        public void Yer_yoksa_false_doner()
        {
            SpawnRules rules = SpawnRules.Default;
            rules.MinPlayerDistance = 100f; // oyuncudan 100 m uzak nokta arenada yok
            Assert.False(SpawnPicker.TryPick(new Random(1), rules, Vector2.Zero, null, null, out _));
        }

        [Fact]
        public void Merkezi_kaymis_dikdortgen_odada_noktalar_odanin_icinde()
        {
            // Oda 2: x -14…14, z -14…11
            SpawnRules rules = SpawnRules.Default;
            rules.Half = 14f;
            rules.HalfDepth = 12.5f;
            rules.CenterZ = -1.5f;
            rules.WallMargin = 3.5f;
            Random rng = new Random(9);
            float minZ = 99f, maxZ = -99f;
            for (int i = 0; i < 500; i++)
            {
                Assert.True(SpawnPicker.TryPick(rng, rules, new Vector2(-11f, -3f), null, null, out Vector2 p));
                Assert.InRange(p.X, -10.5f, 10.5f);
                Assert.InRange(p.Y, -10.5f, 7.5f);
                minZ = Math.Min(minZ, p.Y);
                maxZ = Math.Max(maxZ, p.Y);
            }
            Assert.True(minZ < -9f && maxZ > 6f, "odanın önü ya da arkası hiç kullanılmıyor");
        }
    }

    public class RoomPassageTests
    {
        [Fact]
        public void Girince_kapanir_boss_olunce_acilir_yukari_cikan_ayrilir()
        {
            RoomPassage p = new RoomPassage();
            Assert.Equal(PassageState.Entering, p.State);
            Assert.False(p.Tick(false, false, true));   // merdivenin başında başlamak çıkış sayılmaz
            Assert.True(p.Tick(true, false, false));
            Assert.Equal(PassageState.Closed, p.State);
            Assert.False(p.Tick(true, false, true));    // boss yaşarken çıkılmaz
            Assert.True(p.Tick(true, true, false));
            Assert.Equal(PassageState.Open, p.State);
            Assert.False(p.Tick(true, true, false));
            Assert.True(p.Tick(false, true, true));
            Assert.Equal(PassageState.Left, p.State);
            Assert.False(p.Tick(true, true, true));     // bir kez ayrılır
        }
    }

    public class AwakeningCounterTests
    {
        [Fact]
        public void Yalniz_sayi_doldugu_anda_bir_kez_uyandirir()
        {
            AwakeningCounter c = new AwakeningCounter(5);
            for (int i = 0; i < 4; i++)
                Assert.False(c.Add());
            Assert.False(c.Reached);
            Assert.True(c.Add());
            Assert.True(c.Reached);
            Assert.False(c.Add()); // sonraki ölümler yeniden uyandırmaz
            Assert.Equal(6, c.Count);
        }

        [Fact]
        public void Sifir_olum_kabul_edilmez()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AwakeningCounter(0));
        }
    }

    public class WaveScheduleTests
    {
        private static bool Step(WaveSchedule s, float now, int alive)
        {
            if (!s.IsDue(now, alive)) return false;
            s.Spawned(now);
            return true;
        }

        [Fact]
        public void Dalga_aralikla_dogar_hepsi_olmeden_yenisi_gelmez()
        {
            WaveSchedule s = new WaveSchedule(new[] { 2, 1 }, 3, 1f, 4f, 2f, 0f);
            Assert.False(Step(s, 1.9f, 0));
            Assert.True(Step(s, 2f, 0));
            Assert.False(Step(s, 2.9f, 1));
            Assert.True(Step(s, 3f, 1));
            Assert.False(Step(s, 30f, 2));      // dalga doldu
            Assert.False(Step(s, 30f, 1));      // biri yaşıyor
            Assert.Equal(0, s.Wave);
            Assert.False(Step(s, 40f, 0));      // hepsi öldü: nefes başlar
            Assert.Equal(1, s.Wave);
            Assert.False(Step(s, 43.9f, 0));
            Assert.True(Step(s, 44f, 0));
            Assert.True(s.AllSpawned);
            Assert.False(Step(s, 99f, 0));      // son dalgadan sonra doğmaz
        }

        [Fact]
        public void Dalga_yalniz_son_golemiyle_biter()
        {
            int[] waves = { 3, 4, 5 };
            for (int deaths = 0; deaths <= 14; deaths++)
                Assert.Equal(deaths == 3 || deaths == 7 || deaths == 12, WaveSchedule.EndsWave(waves, deaths));
        }

        [Fact]
        public void Yer_yoksa_dalganin_kalani_bekler()
        {
            WaveSchedule s = new WaveSchedule(new[] { 4 }, 2, 1f, 4f, 0f, 0f);
            Assert.True(Step(s, 0f, 0));
            Assert.True(Step(s, 1f, 1));
            Assert.False(Step(s, 20f, 2));      // dolu
            Assert.False(Step(s, 20.9f, 1));    // biri öldü: hemen değil
            Assert.True(Step(s, 21f, 1));
        }

        [Fact]
        public void Dogamayan_golem_dalgadan_eksilmez()
        {
            WaveSchedule s = new WaveSchedule(new[] { 1 }, 2, 1f, 4f, 0f, 0f);
            Assert.True(s.IsDue(0f, 0));        // yer bulunamadı, Spawned denmedi
            Assert.True(s.IsDue(0.1f, 0));
            Assert.False(s.AllSpawned);
        }

        [Fact]
        public void Gecersiz_ayarlar_reddedilir()
        {
            Assert.Throws<ArgumentException>(() => new WaveSchedule(new int[0], 1, 1f, 1f, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaveSchedule(new[] { 0 }, 1, 1f, 1f, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaveSchedule(new[] { 1 }, 0, 1f, 1f, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaveSchedule(new[] { 1 }, 1, -1f, 1f, 0f, 0f));
        }
    }

    public class SlamAreaTests
    {
        private static readonly Vector2 Pos = new Vector2(0f, 0f);
        private static readonly Vector2 Fwd = new Vector2(0f, 1f);
        private const float Offset = 1.2f, Radius = 3f;

        [Fact]
        public void Merkez_golemin_onunde()
        {
            Assert.Equal(new Vector2(0f, 1.2f), SlamArea.Center(Pos, Fwd, Offset));
            Assert.Equal(new Vector2(0f, 1.2f), SlamArea.Center(Pos, new Vector2(0f, 5f), Offset)); // yön boyu önemsiz
            Assert.Equal(Pos, SlamArea.Center(Pos, Vector2.Zero, Offset));
        }

        [Fact]
        public void Yanda_ve_arkada_duran_da_alanin_icindeyse_vurulur()
        {
            Assert.True(SlamArea.Hits(Pos, Fwd, Offset, Radius, new Vector2(2.5f, 0f)));   // tam yanda
            Assert.True(SlamArea.Hits(Pos, Fwd, Offset, Radius, new Vector2(0f, -1.5f)));  // arkada
            Assert.True(SlamArea.Hits(Pos, Fwd, Offset, Radius, new Vector2(0f, 4.1f)));   // önde, kenarda
        }

        [Fact]
        public void Alanin_disi_vurulmaz()
        {
            Assert.False(SlamArea.Hits(Pos, Fwd, Offset, Radius, new Vector2(0f, 4.3f)));
            Assert.False(SlamArea.Hits(Pos, Fwd, Offset, Radius, new Vector2(3.2f, 0f)));
            Assert.False(SlamArea.Hits(Pos, Fwd, Offset, Radius, new Vector2(0f, -2f)));
        }
    }

    public class GatherPathTests
    {
        [Fact]
        public void Yay_baslangictan_baslar_yuvada_biter_ortada_yukselir()
        {
            Vector3 a = new Vector3(3f, 0f, 0f), b = new Vector3(0f, 1.5f, 0f);
            Assert.Equal(a, GatherPath.Evaluate(a, b, 1.2f, 0f));
            Assert.Equal(b, GatherPath.Evaluate(a, b, 1.2f, 1f));
            Vector3 mid = GatherPath.Evaluate(a, b, 1.2f, 0.5f);
            Assert.True(mid.Y > (a.Y + b.Y) * 0.5f + 1f, "yay ortada tepe yapmalı");
            Assert.Equal(b, GatherPath.Evaluate(a, b, 1.2f, 7f)); // taşmaz
        }

        [Fact]
        public void Taslar_sirayla_kalkar_hepsi_sure_bitince_yerinde()
        {
            const float d = 1.2f;
            const int n = 10;
            Assert.Equal(0f, GatherPath.StoneProgress(0f, d, n - 1, n, 0.5f));
            Assert.True(GatherPath.StoneProgress(0.2f, d, 0, n, 0.5f) > GatherPath.StoneProgress(0.2f, d, n - 1, n, 0.5f));
            for (int i = 0; i < n; i++)
                Assert.Equal(1f, GatherPath.StoneProgress(d, d, i, n, 0.5f), 4);
            Assert.Equal(1f, GatherPath.StoneProgress(0f, 0f, 3, n, 0.5f));
        }
    }
}

namespace Echoborne.Gameplay.Tests
{
    public class RoomExitFlowTests
    {
        [Xunit.Fact]
        public void Cikis_adimlari_atlanamaz()
        {
            RoomExitFlow f = new RoomExitFlow();
            Xunit.Assert.False(f.TakeKey());     // savaş sürüyor
            Xunit.Assert.False(f.OpenGate());
            Xunit.Assert.False(f.Leave());
            Xunit.Assert.True(f.Cleared());
            Xunit.Assert.False(f.Cleared());
            Xunit.Assert.False(f.OpenGate());    // anahtar yok
            Xunit.Assert.True(f.TakeKey());
            Xunit.Assert.False(f.Leave());       // kapı kapalı
            Xunit.Assert.True(f.OpenGate());
            Xunit.Assert.True(f.Leave());
            Xunit.Assert.Equal(ExitState.Left, f.State);
        }
    }
}
