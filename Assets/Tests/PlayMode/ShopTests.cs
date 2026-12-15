using System;
using System.Collections;
using System.Linq;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echoborne.Tests
{
    // Demirci dilimi: kor parçası, dükkân ve yükseltmeler, iksirler, bedava ilk iksir, sol alttaki oyuncu HUD'u.
    // Klavye ve fare test aygıtıyla sürülür; klavye-fare oyuncusu (RestartsRun) ile bot ayrı ayrı denenir.
    public class ShopTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;

        [UnitySetUp]
        public IEnumerator Open()
        {
            while (SceneTravel.Busy)
                yield return null;
            RunProgress.Restart();
            InputSettings settings = InputSystem.settings;
            background = settings.backgroundBehavior;
            editorInput = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Dukkan Klavyesi");
            mouse = InputSystem.AddDevice<Mouse>("Dukkan Faresi");
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            EmberDrops.ForceInBatch = true;
            SmithShop.ForceInBatch = true;
            PlayerHud.ForceInBatch = true;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            EmberDrops.ForceInBatch = false;
            SmithShop.ForceInBatch = false;
            PlayerHud.ForceInBatch = false;
            SmithGift.ForceInBatch = false;
            DialogueBox.ForceInBatch = false;
            if (SmithShop.Current != null) Object.Destroy(SmithShop.Current.gameObject);
            if (GiftCard.Current != null) Object.Destroy(GiftCard.Current.gameObject);
            if (DialogueBox.Instance != null) Object.Destroy(DialogueBox.Instance.gameObject);
            foreach (EmberPiece p in EmberPiece.All.ToArray())
                Object.Destroy(p.gameObject);
            while (SceneTravel.Busy)
                yield return null;
            yield return null;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            RunProgress.Restart();
            Time.timeScale = 1f;
            Assert.IsFalse(GameFreeze.Active, "Donma asılı kaldı.");
        }

        // ---------------- yardımcılar ----------------

        // human: klavye-fare oyuncusu gibi (köye döner, iksir içer, kor toplar); keys: girişi gerçek klavye-fare okur
        private IEnumerator Load(string scene, bool human, bool keys = false)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.GetComponent<ScriptedPlayerInput>();
            if (bot == null)
                bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            if (keys)
                player.SetInput(player.GetComponent<KeyboardMouseInput>());
            else
                player.SetInput(bot);
            player.RestartsRun = human;
            foreach (GolemSpawner s in Object.FindObjectsByType<GolemSpawner>(FindObjectsSortMode.None))
                s.AutoRun = false;
        }

        private static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsTrue(done(), what);
        }

        private static IEnumerator Real(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
                yield return null;
        }

        private void Put(Transform who, Vector3 at)
        {
            CharacterController cc = who.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            who.position = at;
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Click(Vector2 at, MouseButton button)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(button));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return null;
            yield return null;
        }

        private static Vector2 Center(RectTransform r) { return r.TransformPoint(r.rect.center); }   // overlay canvas: dünya = ekran

        private Damageable Target(Vector3 at)
        {
            GameObject go = new GameObject("Hedef");
            go.transform.position = at;
            CapsuleCollider c = go.AddComponent<CapsuleCollider>();
            c.center = Vector3.up;
            c.height = 2f;
            c.radius = 0.4f;
            return go.AddComponent<Damageable>();   // takım: düşman, can 100
        }

        private float Lost(Damageable d) { return d.Health.Max - d.Health.Current; }

        private IEnumerator Swing(Damageable target)
        {
            target.ResetHealth();
            yield return Real(0.8f);   // kombo penceresi kapansın: her seferinde ilk vuruş (10)
            bot.HasAim = true;
            bot.AimPoint = target.transform.position;
            bot.PressAttack();
            yield return null;
            yield return null;
        }

        private IEnumerator Shoot(Damageable target)
        {
            target.ResetHealth();
            yield return Real(0.6f);
            bot.HasAim = true;
            bot.AimPoint = target.transform.position;
            bot.PressAttack();
            yield return Until(() => target.Health.Current < target.Health.Max, 3f, "Ok değmedi.");
        }

        // köylünün yanında, oyuncunun sığdığı ve en yakınında onun olduğu nokta (KoyTests ile aynı arama)
        private static Vector3 Beside(NpcTalk me)
        {
            Interactable[] all = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None);
            Transform npc = me.transform;
            for (float d = 0.95f; d <= me.Reach; d += 0.15f)
                for (int i = 0; i < 24; i++)
                {
                    Vector3 p = npc.position + Quaternion.Euler(0f, npc.eulerAngles.y + i * 15f, 0f) * Vector3.forward * d;
                    p.y = 0f;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.4f, 0.45f))
                        continue;
                    if (all.All(o => o == me || Flat(o.transform.position, p) > Flat(npc.position, p) + 0.1f))
                        return p;
                }
            Assert.Fail("Demircinin yanına varılamıyor.");
            return Vector3.zero;
        }

        private static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return (a - b).magnitude; }

        private Golem Spawn(Vector3 at)
        {
            Golem g = Object.FindAnyObjectByType<GolemSpawner>().SpawnAt(at);
            GolemDqnBrain brain = g.GetComponent<GolemDqnBrain>();
            if (brain != null)
                brain.enabled = false;
            return g;
        }

        // ---------------- kor ----------------

        [UnityTest, Timeout(60000)]
        public IEnumerator Golemden_kor_duser_insan_toplar_bot_toplamaz()
        {
            yield return Load("Arena", true);
            Put(player.transform, new Vector3(-6f, 0.05f, -4f));
            Golem g = Spawn(new Vector3(3f, 0f, 4f));
            yield return Until(() => g.IsActive, 8f, "Golem uyanmadı.");
            g.Health.TakeDamage(9999f, player.transform.position);
            Assert.AreEqual(EmberRules.SmallDrop, EmberPiece.All.Sum(p => p.Value), "A golemi küçük düşüşü bırakmadı.");
            Assert.IsTrue(EmberPiece.All.All(p => p.GetComponentInChildren<Collider>() == null), "Kor taşının çarpıştırıcısı var.");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, RunProgress.Current.Embers, "Uzaktaki kor kendiliğinden geldi.");
            Assert.IsTrue(EmberPiece.All.All(p => !p.Pulled));

            // 3 m içine girince ona akar: saçıldıkları yerin ortasına gelir
            Vector3 mid = Vector3.zero;
            foreach (EmberPiece p in EmberPiece.All)
                mid += p.transform.position / EmberPiece.All.Count;
            Put(player.transform, new Vector3(mid.x + 0.4f, 0.05f, mid.z));
            yield return Until(() => EmberPiece.All.Count == 0, 4f, "Kor toplanmadı.");
            Assert.AreEqual(EmberRules.SmallDrop, RunProgress.Current.Embers);

            // bot: düşmez; elle düşenler de toplanmaz
            player.RestartsRun = false;
            Golem g2 = Spawn(new Vector3(-3f, 0f, 5f));
            yield return Until(() => g2.IsActive, 8f, "İkinci golem uyanmadı.");
            g2.Health.TakeDamage(9999f, player.transform.position);
            Assert.AreEqual(0, EmberPiece.All.Count, "Bot oyuncuda kor düştü.");
            EmberDrops.Drop(player.transform.position + Vector3.right, 6);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(6, EmberPiece.All.Sum(p => p.Value), "Bot koru topladı.");
            Assert.AreEqual(EmberRules.SmallDrop, RunProgress.Current.Embers);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Kor_olunce_kalir()
        {
            yield return Load("Arena", true);
            RunProgress.Current.AddEmbers(17);
            player.Health.TakeDamage(9999f, Vector3.zero);
            yield return Until(() => SceneManager.GetActiveScene().name == "Koy" && !SceneTravel.Busy, 20f, "Ölen oyuncu köye dönmedi.");
            Assert.AreEqual(1, RunProgress.Current.Deaths);
            Assert.AreEqual(17, RunProgress.Current.Embers, "Kor ölünce kayboldu.");
        }

        // ---------------- yükseltme ----------------

        [UnityTest, Timeout(60000)]
        public IEnumerator Yukseltme_kilic_ve_yay_hasarini_artirir_botta_degismez()
        {
            RunProgress.Restart();
            RunProgress.Current.HasBow = true;
            yield return Load("Arena", true);
            Put(player.transform, new Vector3(0f, 0.05f, -4f));
            Damageable target = Target(new Vector3(0f, 0f, -2.6f));
            yield return null;

            yield return Swing(target);
            Assert.AreEqual(10f, Lost(target), 0.01f, "Temel kılıç vuruşu 10 değil.");
            RunProgress.Current.AddEmbers(50);
            Assert.AreEqual(Deal.Ok, Smithy.Upgrade(RunProgress.Current, Gear.Sword));
            Assert.AreEqual(Deal.Ok, Smithy.Upgrade(RunProgress.Current, Gear.Sword));
            yield return Swing(target);
            Assert.AreEqual(14f, Lost(target), 0.01f, "2. kademe kılıç +%40 vurmadı.");

            player.RestartsRun = false;
            yield return Swing(target);
            Assert.AreEqual(10f, Lost(target), 0.01f, "Bot oyuncuda yükseltme işledi.");
            player.RestartsRun = true;

            // yay
            bot.PressSwitch();
            yield return null;
            yield return null;
            Assert.IsInstanceOf<BowWeapon>(player.Weapons.Current);
            Put(target.transform, new Vector3(0f, 0f, 2f));
            yield return Shoot(target);
            Assert.AreEqual(9f, Lost(target), 0.01f, "Temel ok 9 değil.");
            RunProgress.Current.AddEmbers(15);
            Assert.AreEqual(Deal.Ok, Smithy.Upgrade(RunProgress.Current, Gear.Bow));
            yield return Shoot(target);
            Assert.AreEqual(9f * 1.25f, Lost(target), 0.01f, "1. kademe yay +%25 vurmadı.");
        }

        // ---------------- iksirler ----------------

        [UnityTest, Timeout(60000)]
        public IEnumerator Iksir_etkileri_isler_yeniden_icmek_sureyi_yeniler()
        {
            yield return Load("Arena", true);
            Put(player.transform, new Vector3(0f, 0.05f, -4f));
            Damageable target = Target(new Vector3(0f, 0f, -2.6f));
            PotionBelt belt = RunProgress.Current.Belt;
            for (int i = 0; i < 3; i++)
            {
                belt.Add(Potion.Rage);
                belt.Add(Potion.Wind);
                belt.Add(Potion.Stone);
            }

            // Öfke: hasar ×1,35, 45 sn
            Assert.IsTrue(player.Drink(Potion.Rage));
            Assert.AreEqual(2, belt.Count(Potion.Rage));
            Assert.AreEqual(PotionBelt.Duration, belt.Remaining(Potion.Rage, Time.time), 0.05f);
            yield return Swing(target);
            Assert.AreEqual(13.5f, Lost(target), 0.01f, "Öfke hasarı artırmadı.");
            float left = belt.Remaining(Potion.Rage, Time.time);
            Assert.Less(left, PotionBelt.Duration - 0.5f);
            Assert.IsTrue(player.Drink(Potion.Rage));
            Assert.AreEqual(PotionBelt.Duration, belt.Remaining(Potion.Rage, Time.time), 0.05f, "Yeniden içmek süreyi yenilemedi.");

            // Taş Deri: alınan hasar ×0,6
            Assert.IsTrue(player.Drink(Potion.Stone));
            yield return null;
            float before = player.Health.Health.Current;
            player.Health.TakeDamage(10f, target.transform.position);
            Assert.AreEqual(6f, before - player.Health.Health.Current, 0.01f, "Taş Deri hasarı azaltmadı.");

            // Rüzgâr: hız ×1,3, atılma beklemesi ×0,8
            bot.HasAim = false;
            bot.Move = Vector2.right;
            yield return new WaitForSeconds(0.5f);   // vuruşun yavaşlatması (0,35 sn) geçsin
            Assert.AreEqual(6f, player.PlanarVelocity.magnitude, 0.05f);
            Assert.IsTrue(player.Drink(Potion.Wind));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(7.8f, player.PlanarVelocity.magnitude, 0.05f, "Rüzgâr hızlandırmadı.");
            bot.Move = Vector2.zero;
            bot.PressDash();
            yield return null;
            yield return null;
            Assert.Greater(player.DashCooldown01, 0.9f, "Atılma olmadı.");
            yield return new WaitForSeconds(0.68f);
            Assert.AreEqual(0f, player.DashCooldown01, 0.001f, "Rüzgâr atılma beklemesini kısaltmadı (0,64 sn).");

            // bot içemez, ölünce etki biter
            player.RestartsRun = false;
            Assert.IsFalse(player.Drink(Potion.Wind));
            Assert.AreEqual(1f, player.SpeedScale);
            player.RestartsRun = true;
            Assert.IsTrue(belt.Active(Potion.Stone, Time.time));
            RunProgress.Current.Died();
            Assert.IsFalse(belt.Active(Potion.Stone, Time.time));
            Assert.AreEqual(2, belt.Count(Potion.Stone), "Ölünce şişe gitti.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Tus_1_2_3_dogru_iksiri_icer_adet_0_iken_icilmez_bot_icemez()
        {
            yield return Load("Arena", true, true);
            Assert.IsTrue(player.RestartsRun);
            PotionBelt belt = RunProgress.Current.Belt;
            belt.Add(Potion.Rage);
            belt.Add(Potion.Wind);
            yield return Press(Key.Digit3);
            Assert.IsFalse(belt.Active(Potion.Stone, Time.time), "Adet 0 iken içildi.");
            yield return Press(Key.Digit2);
            Assert.IsTrue(belt.Active(Potion.Wind, Time.time), "2 Rüzgârı içmedi.");
            Assert.IsFalse(belt.Active(Potion.Rage, Time.time));
            yield return Press(Key.Digit1);
            Assert.IsTrue(belt.Active(Potion.Rage, Time.time), "1 Öfkeyi içmedi.");
            Assert.AreEqual(0, belt.Count(Potion.Rage) + belt.Count(Potion.Wind));
            belt.Add(Potion.Stone);
            yield return Press(Key.Digit3);
            Assert.IsTrue(belt.Active(Potion.Stone, Time.time), "3 Taş Deriyi içmedi.");

            // bot: tuşlar işlemez, dükkân açılmaz
            belt.Add(Potion.Rage);
            player.SetInput(bot);
            Assert.IsFalse(player.RestartsRun);
            yield return Press(Key.Digit1);
            Assert.AreEqual(1, belt.Count(Potion.Rage), "Bot oyuncu iksir içti.");
            Assert.IsNull(SmithShop.Show(player), "Bot oyuncuya dükkân açıldı.");
            player.RestartsRun = true;   // bot girişini insan sayan test bile tuşla içemez: tuşlar yalnız klavye-fare girişinde
            yield return Press(Key.Digit1);
            Assert.AreEqual(1, belt.Count(Potion.Rage));
        }

        // ---------------- dükkân ----------------

        [UnityTest, Timeout(60000)]
        public IEnumerator Dukkan_oyunu_durdurur_fareyle_alinir_kapatan_tik_saldiri_olmaz()
        {
            yield return Load("Koy", true, true);
            yield return Until(() => !SceneTravel.Busy, 5f, "Köy açılmadı.");
            int used = 0;
            player.Weapons.Used += (w, skill) => used++;
            RunProgress.Current.AddEmbers(20);

            SmithShop shop = SmithShop.Show(player);
            Assert.IsNotNull(shop);
            Assert.IsTrue(GameFreeze.Active, "Dükkân açıkken oyun sürüyor.");
            Assert.AreEqual(0f, Time.timeScale);
            yield return Real(0.35f);

            // kılıç 15: alınır; yay kilitli; ikinci kademe 35: kor yetmiyor
            Assert.AreEqual("15 kor", shop.Price(0));
            Assert.IsFalse(shop.ButtonRect(1).gameObject.activeSelf, "Kilitli yay satılıyor.");
            yield return Click(Center(shop.ButtonRect(0)), MouseButton.Left);
            Assert.AreEqual(1, RunProgress.Current.SwordLevel, "Tıkla yükseltilmedi.");
            Assert.AreEqual(5, RunProgress.Current.Embers);
            Assert.AreEqual("30 kor daha", shop.Price(0), "Yetmeyen korda düğme eksik miktarı söylemiyor.");
            Assert.AreEqual("", shop.Note(0));
            Assert.IsFalse(shop.Lit(0), "Yetmeyen korda düğme pirinç (alınabilir) görünüyor.");
            yield return Click(Center(shop.ButtonRect(0)), MouseButton.Left);
            Assert.AreEqual(1, RunProgress.Current.SwordLevel, "Kor yetmeden yükseltildi.");
            Assert.AreEqual(5, RunProgress.Current.Embers);

            // klavye: S ile Taş Deri satırına in, Enter: kor yetmiyor (12 > 5)
            for (int i = 0; i < 4; i++)
                yield return Press(Key.S);
            Assert.AreEqual(4, shop.Focus);
            yield return Press(Key.Enter);
            Assert.AreEqual(0, RunProgress.Current.Belt.Count(Potion.Stone));
            RunProgress.Current.AddEmbers(10);
            yield return Press(Key.Enter);
            Assert.AreEqual(1, RunProgress.Current.Belt.Count(Potion.Stone), "Enter ile iksir alınmadı.");
            Assert.AreEqual(3, RunProgress.Current.Embers);
            Assert.AreEqual(0, used, "Dükkânda tık silaha geçti.");

            // sağ tık kapatır; aynı tık beceriye (sağ tık) geçmez
            yield return Click(new Vector2(20f, 20f), MouseButton.Right);
            Assert.IsTrue(shop == null || shop.Closed, "Sağ tık dükkânı kapatmadı.");
            yield return Real(0.3f);
            Assert.IsFalse(GameFreeze.Active);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNull(SmithShop.Current);
            Assert.AreEqual(0, used, "Kapatan tık saldırı oldu.");

            // E ve Esc de kapatır
            SmithShop.Show(player);
            yield return Real(0.35f);
            yield return Press(Key.E);
            yield return Real(0.2f);
            Assert.IsNull(SmithShop.Current, "E kapatmadı.");
            Assert.IsFalse(DialogueBox.IsOpen, "Kapatan E konuşma açtı.");
            SmithShop.Show(player);
            yield return Real(0.35f);
            yield return Press(Key.Escape);
            yield return Real(0.2f);
            Assert.IsNull(SmithShop.Current, "Esc kapatmadı.");
            Assert.IsFalse(GameFreeze.Active);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Demirci_ilk_konusmada_bedava_iksir_verir_sonra_dukkan_acilir()
        {
            DialogueBox.ForceInBatch = true;
            SmithGift.ForceInBatch = true;
            yield return Load("Koy", true);
            yield return Until(() => !SceneTravel.Busy, 5f, "Köy açılmadı.");
            NpcTalk smith = Object.FindObjectsByType<NpcTalk>(FindObjectsSortMode.None).First(n => n.name == "Demirci");
            Put(player.transform, Beside(smith) + Vector3.up * 0.05f);
            yield return Until(() => Interactable.Focused == smith, 2f, "Demirci seçilmedi.");

            bot.PressInteract();
            yield return Until(() => DialogueBox.IsOpen, 1f, "Demirci konuşmadı.");
            while (DialogueBox.IsOpen)
                DialogueBox.Advance();
            yield return Until(() => DialogueBox.IsOpen, 2f, "Hediye satırı gelmedi.");
            Assert.AreEqual("Demirci", DialogueBox.Speaker);
            while (DialogueBox.IsOpen)
                DialogueBox.Advance();
            yield return Until(() => GiftCard.Current != null, 2f, "Hediye kartı açılmadı.");
            Assert.IsTrue(GameFreeze.Active);
            Assert.AreEqual(1, RunProgress.Current.Belt.Count(Potion.Stone), "Taş Deri verilmedi.");
            Assert.IsTrue(RunProgress.Current.GiftGiven);
            GiftCard.Current.Close();
            yield return Until(() => SmithShop.Current != null, 2f, "Hediyeden sonra dükkân açılmadı.");
            SmithShop.Current.Close();
            yield return Until(() => SmithShop.Current == null && !GameFreeze.Active, 2f, "Dükkân kapanmadı.");

            // ikinci konuşma: hediye yok, doğrudan dükkân
            yield return Real(0.5f);
            bot.PressInteract();
            yield return Until(() => DialogueBox.IsOpen, 1f, "Demirci ikinci kez konuşmadı.");
            while (DialogueBox.IsOpen)
                DialogueBox.Advance();
            yield return Until(() => SmithShop.Current != null, 2f, "Dükkân açılmadı.");
            Assert.IsNull(GiftCard.Current);
            Assert.AreEqual(1, RunProgress.Current.Belt.Count(Potion.Stone), "Hediye iki kez verildi.");
            SmithShop.Current.Close();
            yield return Until(() => !GameFreeze.Active, 2f, "Dükkân kapanmadı.");

            // görüntüsüz (batch) yol da bir kez verir
            RunProgress.Restart();
            SmithGift.ForceInBatch = false;
            int then = 0;
            SmithGift.Offer(player, () => then++);
            SmithGift.Offer(player, () => then++);
            Assert.AreEqual(2, then);
            Assert.AreEqual(1, RunProgress.Current.Belt.Count(Potion.Stone));
        }

        // ---------------- HUD ----------------

        [UnityTest, Timeout(60000)]
        public IEnumerator Hud_bekleme_oranini_gosterir_Q_ile_simge_degisir_iksir_yuvalari()
        {
            RunProgress.Current.HasBow = true;
            yield return Load("Arena", true);
            PlayerHud hud = PlayerHud.Current;
            Assert.IsNotNull(hud, "HUD kurulmadı.");
            yield return Real(0.3f);
            Assert.AreEqual(1f, hud.Alpha, 0.01f, "HUD görünmüyor.");
            Assert.AreEqual(1f, hud.SkillFill, 0.001f);
            Assert.AreEqual(1f, hud.DashFill, 0.001f);
            Assert.AreEqual("100 / 100", hud.LifeText);
            Assert.AreSame(GearIcons.Spin, hud.SkillIcon);
            Assert.AreSame(GearIcons.Sword, hud.WeaponIcon);

            bot.PressSkill();
            bot.PressDash();
            yield return new WaitForSeconds(0.4f);
            WeaponBase sword = player.Weapons.Current;
            Assert.AreEqual(1f - sword.SkillCooldown01, hud.SkillFill, 0.02f, "Beceri dairesi oranı yanlış.");
            Assert.That(hud.SkillFill, Is.InRange(0.05f, 0.15f));
            Assert.AreEqual(1f - player.DashCooldown01, hud.DashFill, 0.03f, "Atılma dairesi oranı yanlış.");

            bot.PressSwitch();
            yield return null;
            yield return null;
            Assert.AreSame(GearIcons.Pierce, hud.SkillIcon, "Q ile beceri simgesi değişmedi.");
            Assert.AreSame(GearIcons.Bow, hud.WeaponIcon);

            // iksir yuvaları ve kor
            Assert.AreEqual("0", hud.CountText(Potion.Rage));
            Assert.Less(hud.SlotAlpha(Potion.Rage), 0.5f, "Boş yuva sönük değil.");
            RunProgress.Current.Belt.Add(Potion.Rage);
            RunProgress.Current.Belt.Add(Potion.Rage);
            RunProgress.Current.AddEmbers(12);
            yield return Real(0.3f);
            Assert.AreEqual("2", hud.CountText(Potion.Rage));
            Assert.AreEqual(1f, hud.SlotAlpha(Potion.Rage), 0.01f);
            Assert.AreEqual("12", hud.EmberText);
            Assert.IsTrue(player.Drink(Potion.Rage));
            yield return null;
            Assert.IsTrue(hud.Bursting, "İçme parıltısı yok.");
            Assert.AreEqual(1f, hud.PotionTimeFill(Potion.Rage), 0.01f);
            Assert.AreEqual("1", hud.CountText(Potion.Rage));

            // hasar: can yazısı; ölünce gizlenir
            player.Health.TakeDamage(36f, Vector3.zero);
            yield return null;
            Assert.AreEqual("64 / 100", hud.LifeText);
            player.Health.TakeDamage(999f, Vector3.zero);
            yield return Real(0.3f);
            Assert.AreEqual(0f, hud.Alpha, 0.01f, "Ölünce HUD gizlenmedi.");
            yield return Until(() => SceneTravel.Busy, 4f, "Işık başlamadı.");
            yield return Until(() => !SceneTravel.Busy, 20f, "Köye varılmadı.");
        }
    }
}
