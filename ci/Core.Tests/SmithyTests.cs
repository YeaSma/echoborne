using System.Linq;
using Echoborne.Gameplay;
using Xunit;

namespace Echoborne.Core.Tests
{
    public class SmithyTests
    {
        [Theory]
        [InlineData(45f, 1)]
        [InlineData(90f, 1)]
        [InlineData(200f, 2)]
        [InlineData(1200f, 15)]
        public void Golem_turune_gore_kor_dusurur(float maxHealth, int embers)
        {
            Assert.Equal(embers, EmberRules.DropFor(maxHealth));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(15)]
        [InlineData(13)]
        [InlineData(40)]
        public void Kor_taslara_bolunurken_toplam_korunur(int total)
        {
            int[] pieces = EmberRules.Split(total);
            Assert.Equal(total, pieces.Sum());
            Assert.True(pieces.Length <= EmberRules.MaxPieces);
            Assert.All(pieces, p => Assert.True(p >= 1));
            Assert.Empty(EmberRules.Split(0));
        }

        // Bir tam run'ın düşmanları: Arena dalgaları 3+4+5 A, Oda 2 dalgaları 3+4+5+6 B, bir boss C
        // (ArenaSceneBuilder.SetWaves, Oda2SceneBuilder.SetWaves; sahne değişirse burası da değişir).
        private const int RunSmall = 12, RunMid = 18, RunBoss = 1;

        [Fact]
        public void Tumunu_doldurmak_dort_bes_run_surer()
        {
            int perRun = EmberRules.RunTotal(RunSmall, RunMid, RunBoss);
            Assert.Equal(63, perRun);
            Assert.Equal(2 * (Smithy.UpgradePrice(0) + Smithy.UpgradePrice(1) + Smithy.UpgradePrice(2)), Smithy.FullGearCost());
            Assert.Equal(240, Smithy.FullGearCost());
            Assert.InRange(Smithy.RunsToFill(perRun), 4, 5);
            Assert.Equal(2, Smithy.RunsToFill(184));   // eski 3/6/40: Emre'nin "2 run"u
        }

        [Fact]
        public void Ilk_kademe_ilk_runda_alinir()
        {
            // tam run kademe 1'i rahat alır; ölünce bile Oda 1 ve Oda 2'nin ilk iki B'si yeter
            Assert.True(EmberRules.RunTotal(RunSmall, RunMid, RunBoss) >= Smithy.UpgradePrice(0));
            Assert.True(EmberRules.RunTotal(RunSmall, 2, 0) >= Smithy.UpgradePrice(0));
            Assert.True(EmberRules.RunTotal(RunSmall, 1, 0) < Smithy.UpgradePrice(0));
        }

        [Fact]
        public void Miknatis_yakinda_ceker_ve_hizlanir()
        {
            Assert.True(EmberRules.Pulls(2.9f));
            Assert.False(EmberRules.Pulls(3.2f));
            Assert.True(EmberRules.PullSpeed(0.5f) > EmberRules.PullSpeed(0f));
        }

        [Fact]
        public void Kor_olunce_kalir_iksir_etkisi_biter()
        {
            RunProgress run = new RunProgress();
            run.AddEmbers(25);
            run.Belt.Add(Potion.Rage);
            run.Belt.Add(Potion.Rage);
            run.Belt.Drink(Potion.Rage, 10f);
            run.Died();
            Assert.Equal(25, run.Embers);
            Assert.Equal(1, run.Belt.Count(Potion.Rage));
            Assert.False(run.Belt.Active(Potion.Rage, 11f));
        }

        [Fact]
        public void Satin_alma_koru_dusurur_yetmeyince_olmaz()
        {
            RunProgress run = new RunProgress();
            run.AddEmbers(14);
            Assert.Equal(Deal.Poor, Smithy.Upgrade(run, Gear.Sword));
            Assert.Equal(0, run.SwordLevel);
            Assert.Equal(14, run.Embers);

            run.AddEmbers(1);
            Assert.Equal(Deal.Ok, Smithy.Upgrade(run, Gear.Sword));
            Assert.Equal(1, run.SwordLevel);
            Assert.Equal(0, run.Embers);

            run.AddEmbers(11);
            Assert.Equal(Deal.Poor, Smithy.Buy(run, Potion.Wind));
            run.AddEmbers(1);
            Assert.Equal(Deal.Ok, Smithy.Buy(run, Potion.Wind));
            Assert.Equal(1, run.Belt.Count(Potion.Wind));
            Assert.Equal(0, run.Embers);
        }

        [Fact]
        public void Kademe_ucte_durur_fiyatlar_artar()
        {
            RunProgress run = new RunProgress();
            run.AddEmbers(1000);
            Assert.Equal(new[] { 15, 35, 70, 0 }, Enumerable.Range(0, 4).Select(Smithy.UpgradePrice));
            for (int i = 0; i < 3; i++)
                Assert.Equal(Deal.Ok, Smithy.Upgrade(run, Gear.Sword));
            Assert.Equal(Deal.Top, Smithy.Upgrade(run, Gear.Sword));
            Assert.Equal(3, run.SwordLevel);
            Assert.Equal(1000 - 15 - 35 - 70, run.Embers);
        }

        [Fact]
        public void Yay_alinmadan_yukseltilmez()
        {
            RunProgress run = new RunProgress();
            run.AddEmbers(100);
            Assert.Equal(Deal.Locked, Smithy.Upgrade(run, Gear.Bow));
            run.HasBow = true;
            Assert.Equal(Deal.Ok, Smithy.Upgrade(run, Gear.Bow));
            Assert.Equal(1, run.BowLevel);
        }

        [Fact]
        public void Yukseltme_hasar_carpanlari()
        {
            Assert.Equal(1f, Smithy.DamageScale(Gear.Sword, 0));
            Assert.Equal(1.2f, Smithy.DamageScale(Gear.Sword, 1), 3);
            Assert.Equal(1.4f, Smithy.DamageScale(Gear.Sword, 2), 3);
            Assert.Equal(1.65f, Smithy.DamageScale(Gear.Sword, 3), 3);
            Assert.Equal(1.25f, Smithy.DamageScale(Gear.Bow, 1), 3);
            Assert.Equal(1.8f, Smithy.DamageScale(Gear.Bow, 3), 3);
            Assert.Equal("+%65", Smithy.PercentText(Smithy.Bonus(Gear.Sword, 3)));
        }

        [Fact]
        public void Dukkan_kademe_ve_fiyat_yazilari()
        {
            Assert.Equal("Kademe 0 → 1: hasar +%20", Smithy.LevelText(Gear.Sword, 0));
            Assert.Equal("Kademe 1 → 2: hasar +%20 → +%40", Smithy.LevelText(Gear.Sword, 1));
            Assert.Equal("Kademe 2 → 3: hasar +%50 → +%80", Smithy.LevelText(Gear.Bow, 2));
            Assert.Equal("Kademe 3: hasar +%65 · en üst", Smithy.LevelText(Gear.Sword, 3));
            Assert.Equal("15 kor", Smithy.PriceText(15, 15));
            Assert.Equal("15 kor", Smithy.PriceText(15, 80));
            Assert.Equal("30 kor daha", Smithy.PriceText(35, 5));
            Assert.Equal("12 kor daha", Smithy.PriceText(12, 0));
        }

        [Fact]
        public void Iksir_en_cok_uc_tasinir()
        {
            RunProgress run = new RunProgress();
            run.AddEmbers(100);
            for (int i = 0; i < 3; i++)
                Assert.Equal(Deal.Ok, Smithy.Buy(run, Potion.Stone));
            Assert.Equal(Deal.Full, Smithy.Buy(run, Potion.Stone));
            Assert.Equal(100 - 36, run.Embers);
        }

        [Fact]
        public void Iksir_45_saniye_surer_yeniden_icmek_sureyi_yeniler()
        {
            PotionBelt belt = new PotionBelt();
            belt.Add(Potion.Rage);
            belt.Add(Potion.Rage);
            Assert.True(belt.Drink(Potion.Rage, 100f));
            Assert.Equal(1.35f, belt.DamageScale(130f));
            Assert.Equal(1f, belt.DamageScale(145.01f));
            Assert.True(belt.Drink(Potion.Rage, 140f));
            Assert.Equal(1.35f, belt.DamageScale(170f));
            Assert.Equal(15f, belt.Remaining(Potion.Rage, 170f), 3);
            Assert.False(belt.Active(Potion.Rage, 185.01f));
            Assert.False(belt.Drink(Potion.Rage, 200f));   // adet 0
        }

        [Fact]
        public void Iksir_etkileri_kendi_alanina_isler()
        {
            PotionBelt belt = new PotionBelt();
            belt.Add(Potion.Wind);
            belt.Add(Potion.Stone);
            belt.Drink(Potion.Wind, 0f);
            Assert.Equal(1.3f, belt.MoveScale(1f));
            Assert.Equal(0.8f, belt.DashCooldownScale(1f));
            Assert.Equal(1f, belt.DamageScale(1f));
            Assert.Equal(1f, belt.TakenScale(1f));
            belt.Drink(Potion.Stone, 0f);
            Assert.Equal(0.6f, belt.TakenScale(44f));
            Assert.Equal(1f, belt.TakenScale(46f));
        }

        [Fact]
        public void Ilk_iksir_bir_kez_bedava()
        {
            RunProgress run = new RunProgress();
            Assert.True(Smithy.TakeGift(run));
            Assert.False(Smithy.TakeGift(run));
            Assert.Equal(1, run.Belt.Count(Smithy.Gift));
            Assert.Equal(Potion.Stone, Smithy.Gift);
            Assert.Equal(0, run.Embers);
        }

        [Fact]
        public void Hud_dairesi_beklemeyle_dolar()
        {
            Assert.Equal(0f, HudMath.Fill(1f));
            Assert.Equal(0.75f, HudMath.Fill(0.25f), 3);
            Assert.Equal(1f, HudMath.Fill(0f));
            Assert.Equal("64 / 100", HudMath.HealthText(63.2f, 100f));
            Assert.Equal("0 / 100", HudMath.HealthText(-3f, 100f));
        }
    }
}
