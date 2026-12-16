# Echoborne

Unity 6.3 (URP) ile geliştirilen 3D boss oyunu. Boss oyuncuyla dövüştükçe öğrenir: aynı silahla oynayan oyuncuya alışır. Boss ölünce beyni bir sonrakine geçer.

> Yapım aşamasında. Hikâye, oynanış, görseller, oynanış videosu ve oynanabilir sürüm bağlantısı eklenecek.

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
| E | Etkileşim: sandık, kapı, köylüyle konuşma, zindana inme |
| Tık / boşluk / E / sağ ok | Öğreticide sonraki sayfa |
| Esc ya da basılı tutma | Açılış yazısını geç |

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
- Sahneler `Echoborne > Arena sahnesini kur` ve `Echoborne > Oda 2 sahnesini kur` menüleriyle, köy `Echoborne > Köy sahnesini kur` ile baştan kurulur. Yalnız oyuncunun görünüşü ya da silahları değiştiyse `Echoborne > Oyuncu modelini kur`, yalnız saldırı ayarı değiştiyse `Echoborne > Oda 2 düşmanlarını kur` yeter.

## Testleri yerelde çalıştırma
```
dotnet test ci/Core.Tests/Echoborne.Core.Tests.csproj
```
