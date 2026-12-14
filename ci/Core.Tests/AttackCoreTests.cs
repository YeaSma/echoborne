using System;
using System.Collections.Generic;
using System.Numerics;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Gameplay.Tests
{
    public class AttackAreaTests
    {
        private static readonly Vector2 Forward = new Vector2(0f, 2f);   // boyu önemsiz

        [Theory]
        [InlineData(0f, 3f, true)]        // tam önünde
        [InlineData(0f, 3.4f, false)]     // menzil dışında
        [InlineData(2.8f, 1.2f, true)]    // 67° yanda
        [InlineData(3f, -0.5f, false)]    // 100° yanda
        [InlineData(0f, -1f, false)]      // arkasında
        public void Savurma_yalniz_onundeki_dilime_deger(float x, float z, bool hit)
        {
            Assert.Equal(hit, AttackAreas.Sector(new Vector2(5f, 5f), Forward, 3.3f, 80f, new Vector2(5f + x, 5f + z)));
        }

        // boss'un çevresinde dönerek kaçan: yürüyen (6 m/sn) yakalanır, durmadan atılan (ortalama 8,8 m/sn) kurtulur
        [Theory]
        [InlineData(6f, true)]
        [InlineData(8.8f, false)]
        public void Goz_lavi_kacani_kovalar(float speed, bool caught)
        {
            const float dt = 1f / 60f, r = 7f;
            Vector2 front = new Vector2(0f, r);
            float closest = 99f;
            for (float t = 0f; t < 2.75f; t += dt)
            {
                float a = t * speed / r;
                Vector2 player = new Vector2((float)Math.Sin(a), (float)Math.Cos(a)) * r;
                if (t < 0.35f)
                    continue;             // işaret kilitli
                front = ChasePath.Step(front, player, Vector2.Zero, 1.8f, 13f, 7f * dt);
                closest = Math.Min(closest, Vector2.Distance(front, player));
            }
            Assert.Equal(caught, closest < 1f);
        }

        [Fact]
        public void Goz_lavi_bossun_dibine_ve_menzil_disina_dusmez()
        {
            Vector2 boss = new Vector2(2f, 3f), p = new Vector2(2f, -2f);
            for (int i = 0; i < 200; i++)
            {
                p = ChasePath.Step(p, i < 100 ? boss : new Vector2(2f, 40f), boss, 1.8f, 13f, 0.3f);
                Assert.InRange(Vector2.Distance(p, boss), 1.79f, 13.01f);
            }
        }

        [Fact]
        public void Top_elden_cikar_hedefe_duser()
        {
            Vector3 from = new Vector3(0f, 2f, 0f), to = new Vector3(8f, 0f, 3f);
            Assert.Equal(from, LobPath.At(from, to, 3f, 0f));
            Assert.Equal(to, LobPath.At(from, to, 3f, 1.4f));
            Assert.Equal(4f, LobPath.At(from, to, 3f, 0.5f).Y, 3);
        }
    }

    public class BurstPatternTests
    {
        [Fact]
        public void Halkalar_cevreye_dagilir_oda_disina_dusmez()
        {
            List<Vector2> points = new List<Vector2>();
            Func<Vector2, bool> room = p => p.X < 4f;
            BurstPattern.Rings(new Random(4), Vector2.Zero, new[] { 2.8f, 5.2f }, new[] { 5, 8 }, 0f, null, points);
            Assert.Equal(13, points.Count);
            for (int i = 0; i < points.Count; i++)
                Assert.Equal(i < 5 ? 2.8f : 5.2f, points[i].Length(), 2);
            BurstPattern.Rings(new Random(4), Vector2.Zero, new[] { 2.8f, 5.2f }, new[] { 5, 8 }, 0.3f, room, points);
            Assert.InRange(points.Count, 8, 12);
            Assert.All(points, p => Assert.True(room(p)));
        }

        [Fact]
        public void Ilk_top_hedefe_obur_toplar_cevresine_ust_uste_degil()
        {
            List<Vector2> points = new List<Vector2>();
            Vector2 target = new Vector2(3f, -2f);
            BurstPattern.Around(new Random(8), target, 6, 4.5f, 1.8f, null, points);
            Assert.Equal(6, points.Count);
            Assert.Equal(target, points[0]);
            for (int a = 0; a < 6; a++)
            {
                Assert.True(Vector2.Distance(points[a], target) <= 4.5f);
                for (int b = a + 1; b < 6; b++)
                    Assert.True(Vector2.Distance(points[a], points[b]) >= 1.8f);
            }
        }

        [Fact]
        public void Yer_yoksa_sonsuza_dek_aramaz()
        {
            List<Vector2> points = new List<Vector2>();
            BurstPattern.Around(new Random(1), Vector2.Zero, 6, 4f, 1.8f, p => false, points);
            Assert.Single(points);
        }
    }
}
