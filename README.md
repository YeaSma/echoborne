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
| Sol tık | Saldırı |
| Sağ tık | Beceri |
| Boşluk | Atılma |
| Q | Silah değiştir |

## Varlıklar ve kaynaklar
- **Duvarlar, meşale, mangallı sütun:** [Forma/Sculta](https://github.com/wrong-nebula/sculta) ile koddan modellendi. Kaynak `ArtSource/Forma/` (duvar modülleri `duvar_uret.py` ile tohumdan üretilir), çıktı GLB olarak `Assets/Art/Forma/`, Unity'ye glTFast ile alınır. Renkler Unity'de malzeme adına göre atanır.
- **Zemin dokusu, kayalar, su birikintileri, paçavralar:** Editor'da koddan üretilir (`Assets/Editor/Art/ArtGen.cs`), çıktısı `Assets/Art/Generated/`.
- Arena sahnesi `Echoborne > Arena sahnesini kur` menüsüyle baştan kurulur.

## Testleri yerelde çalıştırma
```
dotnet test ci/Core.Tests/Echoborne.Core.Tests.csproj
```
