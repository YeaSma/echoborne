# Echoborne

Unity 6.3 (URP) ile geliştirilen 3D boss oyunu. Boss oyuncuyla dövüştükçe öğrenir: aynı silahla oynayan oyuncuya alışır. Boss ölünce beyni bir sonrakine geçer.

> Yapım aşamasında. Görseller, oynanış videosu ve oynanabilir sürüm bağlantısı eklenecek.

## Ana menü
Oyun ana menüde açılır (`Assets/Scenes/AnaMenu.unity`, build listesinde ilk sahne). Golemlerin yapay zekâsının nasıl başlayacağı burada seçilir:
- **Eğitimsiz başla:** golemler sıfırdan, rastgele bir ağla başlar ve oynadıkça öğrenir.
- **Eğitimli başla:** golemler her açılışta ön eğitimli modelden (`Assets/Resources/AI/golem.bytes`) başlar, oynadıkça öğrenmeyi sürdürür; oyun açıkken öğrendikleri o oturumda sürer (yeniden başla ya da ana menüden yeniden seçince kalır).
- **Çıkış.**

İki modda da golemler aynı ağı kullanır ve oyun boyunca öğrenir. Her mod kendi kaydına yazar (`persistentDataPath` altında `egitimsiz/` ve `egitimli/`); bu kayıt açılışta okunmaz, eğitimsiz oyun eğitimli kayda hiç dokunmaz. Seçim fareyle, klavyeyle (W/S ya da oklar, Enter ya da boşluk) ya da gamepad'le yapılır.

Oyun içinde **Esc** (gamepad'de Start) oyunu durdurur: Devam, Yeniden başla (zindanın başına, Oda 1'e döner; yay ve ilerleme kalır, ölüm sayılmaz), Ana menü; altında efekt sesi, müzik ve ekran sarsıntısı ayarları. Ayarlar kalıcıdır. Açılış yazısı, öğretici, konuşma, sahne geçişi ve ölüm ışığı sürerken Esc durdurmaz.

## Oynanış
1. Ana menüden sonra oyun Oda 1'de açılır: siyah ekranda kısa hikâye, sonra öğretici. Dalga dalga gelen taş golemleri yen. Son dalgadan sonra sandıktan anahtar çıkar (ilk seferde ruh yayı da); sağ duvardaki parmaklığı aç, merdivenden Oda 2'ye in.
2. Oda 2 bir lav mağarasıdır. İndiğin yol kayalarla kapanır, mob dalgaları gelir. Son mob ölünce yerde dağınık yatan taşlar toplanır, boss dirilir.
3. **Ölürsen** düşüşün bitince ruh kolundan bir ışık yayılır, gövden o ışıkta kaybolur ve ekran aydınlığa geçer. Köyün meydanındaki akı kayası parlar, haresinden yeniden çıkarsın; köylüler her ölümde başka bir şey söyler. Zindan baştan başlar; yay sende kalır, golemlerin öğrendikleri de.
4. **Boss'u yenince** lav nehrinin kıyısındaki büyük kaya sarsılır, çatlar ve parçalanır; içinden akı kayasının lav eşi çıkıp parlar. Kayaya dokun (E) ya da açılan merdivenden yukarı çık: ikisi de seni ışıkla köye getirir. Köylülerin sözünden sonra teşekkür yazısı çıkar. Oyun köyde sürer, zindan ağzından (E) yeniden inebilirsin.
5. Köyde dört köylüyle konuşabilirsin (E); her biri sırayla başka bir öğüt verir.

## Klasörler
- `Assets/Scripts/AI/Core/`: DQN çekirdeği (`Echoborne.AI`). UnityEngine'e bağlı değildir.
- `Assets/Scripts/Gameplay/Core/`: Oyun kuralları (bekleme süresi, kombo, can, kamera çerçevesi; `Echoborne.Gameplay`). UnityEngine'e bağlı değildir.
- `Assets/Scripts/Gameplay/Runtime/`: Unity bileşenleri (oyuncu, silahlar, kamera).
- `Assets/Editor/`: Sahneleri kuran Editor scriptleri.
- `ci/`: Motorsuz çekirdekleri Unity'siz derleyen proje ve xUnit testleri. GitHub Actions bunları `dotnet test` ile çalıştırır.

## Kontroller
| Tuş | İş |
| --- | --- |
| WASD / oklar | Yürü |
| Fare | Nişan |
| Sol tık | Saldırı: kılıçla üç vuruşluk kombo, yayla ruh oku |
| Sağ tık | Beceri: kılıçla dönen kesik, yayla delici ok |
| Boşluk | Atılma (o an hasar almaz) |
| Q | Silah değiştir (ruh yayı Oda 1'in sandığından çıkar) |
| E | Etkileşim: sandık, kapı, köylüyle konuşma, zindana inme, boss kayasına dokunma |
| Tık / boşluk / E / sağ ok | Öğreticide sonraki sayfa |
| Esc ya da basılı tutma | Açılış yazısını geç |
| Esc / gamepad Start | Oyunu durdur, durmuşken devam et |
| W / S, oklar, Enter / boşluk | Menülerde seç ve onayla; A / D ya da sol / sağ ok ayarı değiştirir |

## Varlıklar ve kaynaklar
- **Duvarlar, meşale, mangallı sütun:** [Forma/Sculta](https://github.com/wrong-nebula/sculta) ile koddan modellendi. Kaynak `ArtSource/Forma/` (duvar modülleri `duvar_uret.py` ile tohumdan üretilir), çıktı GLB olarak `Assets/Art/Forma/`, Unity'ye glTFast ile alınır. Renkler Unity'de malzeme adına göre atanır.
- **Zemin dokusu, kayalar, su birikintileri, paçavralar:** Editor'da koddan üretilir (`Assets/Editor/Art/ArtGen.cs`), çıktısı `Assets/Art/Generated/`.
- **Taş golemler (Oda 1'in golemi, Oda 2'nin mobu ve boss'u, yedek kor golemi):** [Meshy](https://www.meshy.ai) ile yapay zekâ kullanılarak üretildi (konsept görseli, görüntüden 3D model, iskelet ve animasyonlar). Taşlar ayrı parçalara bölünüp `Assets/Art/Meshy/` altına GLB olarak alındı (`GolemA`, `MobB`, `BossC`, `GolemKor`); prefablar `Assets/Editor/Art/DungeonKit.GolemKor.cs` ile kurulur. Mobun yere saplanma hareketi (`Sapla`) ve lav topu, hüzme gibi saldırı parçaları koddan üretildi (`DungeonKit.Saldirilar.cs`).
- **Oyuncu, yadigâr kılıç ve ruh yayı:** [Meshy](https://www.meshy.ai) ile yapay zekâ kullanılarak üretildi (konsept görseli, 3D model, iskelet, animasyonlar). Klipler tek `Oyuncu.glb` içinde birleştirildi; gövde `Assets/Editor/Art/DungeonKit.Oyuncu.cs` ile prefab olarak kurulur, hareketleri `PlayerBody` oynatır. Savuruş izi, yayın ipi ve ruh oku koddan çizilir (`SwordTrail`, `BowView`, `DungeonKit.Yay.cs`).
- **Öğretici ve açılış yazısı:** arayüz, tuş ve fare çizimleri koddan kurulur (`Lesson`, `StoryIntro`, `UiIcons`). Karakter resimleri oyuncunun kendi modelinden `Echoborne > Öğretici resimlerini çek` ile çekilir (`Assets/Art/Ui/`).
- **Köy (akı kayası, dükkân, ağaçlar, dört köylü):** [Meshy](https://www.meshy.ai) ile yapay zekâ kullanılarak üretildi (konsept görseli, 3D model; köylülerde iskelet ve klipler). Dokular GLB'den ayrılıp `Assets/Art/Meshy/*_Renk.png` olarak sıkıştırılır. Kayanın lav eşi aynı modelin yeniden boyanmış dokusudur. Zemin, çim, çit, ocak, kuyu, masa ve küçük eşya koddan kurulur (`DungeonKit.Koy.cs`, yerleşim `KoyEnvironment.cs`).
- **Diyaloglar:** metinler `Assets/Resources/Dialogue/diyaloglar.json`, portreler aynı köylülerin konsept görsellerinden. Kuralları (`DialogueBook`) CI'da sınanır.
- **Sesler ve müzik:** hazır örnek kullanılmadı, yapay zekâ yardımıyla koddan sentezlendi. Müzik aynı anda çalan üç katmandır (keşif, savaş, boss); `GameSound` duruma göre kısıp açar.
- **Arka plan (kaya çukuru, kristaller, zincirler) ve yedek golem:** Editor'da koddan üretilir (`DungeonKit.Backdrop.cs`, `DungeonKit.Golem.cs`).
- Ana menü sahnesi `Echoborne > Ana menüyü kur` ile kurulur (akı kayası, zemin ve taşlar var olan varlıklardan; arayüz koddan, `MainMenu`, `PauseMenu`). Sahneler `Echoborne > Arena sahnesini kur` ve `Echoborne > Oda 2 sahnesini kur` menüleriyle, köy `Echoborne > Köy sahnesini kur` ile baştan kurulur. Ölüm ve dönüş ışığı, köydeki karşılama ve Oda 2'nin boss kayası `Echoborne > Oyun döngüsünü kur` ile kayıtlı sahnelere eklenir (sahneleri baştan kurmaz). Yalnız oyuncunun görünüşü ya da silahları değiştiyse `Echoborne > Oyuncu modelini kur`, yalnız saldırı ayarı değiştiyse `Echoborne > Oda 2 düşmanlarını kur` yeter.

## Testleri yerelde çalıştırma
```
dotnet test ci/Core.Tests/Echoborne.Core.Tests.csproj
```

## Demirci, kor ve iksirler
- **Kor parçası:** ölen golem yere parlayan kor taşları saçar (Oda 1'in golemi 1, Oda 2'nin mobu 2, boss 15; tam bir run 63 kor, iki silahın bütün kademeleri 240 kor, yani 4–5 run). Yaklaşınca (3 m) taşlar oyuncuya akar. Kor ölünce kaybolmaz, oyun kapanana dek kalır.
- **Demirci:** köyde demirciye E; kısa konuşmanın ardından dükkân açılır, oyun durur. Yadigâr kılıç 3 kademe (hasar +%20 / +%40 / +%65), ruh yayı 3 kademe (+%25 / +%50 / +%80; yay sandıktan alınmadıysa kilitli); fiyatlar 15 / 35 / 70 kor. İksir 12 kor, her türden en çok 3 taşınır. Fare, W/S ve Enter ile alınır; Esc, E ya da sağ tık kapatır.
- **İksirler (45 sn, yeniden içmek süreyi yeniler, birikmez):** 1 Öfke (hasar ×1,35), 2 Rüzgâr (hız ×1,3, atılma daha sık), 3 Taş Deri (alınan hasar ×0,6). Gamepad'de d-pad sol, yukarı, sağ. Köye ilk gelişte demirci bir Taş Deri iksirini bedava verir.
- **Sol alt köşe:** can barı, eldeki silahın becerisi ve atılma (bekleme daireyi saat yönünde doldurur), can barının üstünde 1 2 3 iksir yuvaları (adet ve kalan süre), kor sayacı.
- Yükseltmeler ve iksirler yalnız klavye-fareyle oynayan oyuncuya işler; eğitim ve ölçüm botunda her çarpan 1'dir, golemin gözlemine iksir girmez. Kor taşı `Echoborne > Kor taşını kur` ile kurulur (`Assets/Resources/KorParcasi.prefab`); dükkân, HUD ve simgeler koddan çizilir (`SmithShop`, `PlayerHud`, `GearIcons`), kurallar `Smithy.cs`'de ve CI'da sınanır.
