# Echoborne

Unity 6.3 (URP) ile geliştirilen 3D boss oyunu. Boss oyuncuyla dövüştükçe öğrenir: aynı silahla oynayan oyuncuya alışır. Boss ölünce beyni bir sonrakine geçer.

> Yapım aşamasında. Hikâye, oynanış, görseller, oynanış videosu ve oynanabilir sürüm bağlantısı eklenecek.

## Klasörler
- `Assets/Scripts/AI/Core/`: DQN çekirdeği (`Echoborne.AI`). UnityEngine'e bağlı değildir.
- `ci/`: Çekirdeği Unity'siz derleyen proje ve xUnit testleri. GitHub Actions bunları `dotnet test` ile çalıştırır.

## Testleri yerelde çalıştırma
```
dotnet test ci/Core.Tests/Echoborne.AI.Core.Tests.csproj
```
