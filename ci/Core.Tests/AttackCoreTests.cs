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

        [Theory]
        [InlineData(0.8f, 6f, true)]
        [InlineData(-0.8f, 11.9f, true)]
        [InlineData(1f, 6f, false)]       // yana çıkmış
        [InlineData(0f, 1f, false)]       // boss'un dibinde
        [InlineData(0f, 12.1f, false)]
        public void Huzme_yalniz_seridine_deger(float x, float z, bool hit)
        {
            Assert.Equal(hit, AttackAreas.Strip(Vector2.Zero, Forward, 1.5f, 12f, 0.9f, new Vector2(x, z)));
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
