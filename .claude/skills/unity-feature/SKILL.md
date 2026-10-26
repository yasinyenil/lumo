---
name: unity-feature
description: Lumo Unity projesinde yeni bir özellik, ekran, mekanik (parça tipi), servis veya sistem eklerken ya da mevcut olanı değiştirirken kullan. Doğru assembly'yi seçmeyi, Core determinizmini, offline davranışı, testleri ve çocuk profili kontrollerini adım adım uygular.
---

# Unity Özellik Geliştirme

## Önce oku
- `CLAUDE.md` altın kuralları
- `docs/06-teknik-mimari.md`: katmanlar, klasörler, Core tipleri, servis arayüzleri
- Özelliğin tasarımı: `docs/04` (oynanış) veya `docs/08` (UI)

## 1. Nereye ait?
| Değişiklik | Assembly | Klasör |
|---|---|---|
| Oyun kuralı, ışın, hamle, çözücü, skor | `Lumo.Core` | `Scripts/Core/` |
| Görsel sunum, animasyon, ses, sahne | `Lumo.Game` | `Scripts/Game/` |
| Kayıt, auth, leaderboard, ağ | `Lumo.Services.*` | `Scripts/Services/{Abstractions,Offline,Firebase}/` |
| Ekran, HUD | `Lumo.UI` | `Scripts/UI/` + `UI/*.uxml/uss` |
| Editör aracı | `Lumo.Editor` | `Editor/` |

## 2. Yeni mekanik (parça tipi) eklemek
1. `docs/04` tablosuna davranışı yaz (yoksa önce kullanıcıyla netleştir).
2. `Lumo.Core`: parça tipini `PieceType`'a, `LevelJson.ParsePiece`'e ve `BeamTracer.TraceOne`'a ekle; hamle türü gerekiyorsa `MoveKind`'a ekle.
3. Çözücü durum hash'ine yeni durumu dahil et.
4. **Önce test yaz** (`Tests/EditMode/Core/<Parça>Tests.cs`): her giriş yönü × her durum için beklenen çıkış.
5. Seviye şemasına (`docs/05`) alanı ekle.
6. **TS portu:** `functions/src/sim/` aynı davranış + `tools/sim-parity` testine örnek ekle.
7. `Lumo.Game`'de sunum (prefab, animasyon, ses).
8. 3 öğretici seviye için `level-design` skill'i.

## 3. Yeni servis / online özellik
1. Arayüz `Abstractions`'a, **önce Offline implementasyonu**, sonra Firebase implementasyonu.
2. Ağ yokken davranış: ne gösterilir, ne kuyruğa girer (`SyncQueue`)? Bunu kod yorumunda değil, `docs/06` veya `docs/07`'de yaz.
3. Yazma işlemi sunucu tarafı doğrulama gerektiriyorsa `firebase-backend` skill'ine geç.

## 4. Yeni ekran
1. UI Toolkit (`.uxml` + `.uss`), dokunma hedefi ≥ 56 dp, birincil buton başparmak bölgesinde.
2. Tüm metinler loc anahtarı (`localization` skill'i).
3. Erişilebilirlik: metin boyutu kademeleri, azaltılmış hareket, renk + sembol.
4. Çocuk profili: satın alma, dış bağlantı, hesap ve düello eylemleri `ParentalGate.Require(...)` arkasında.

## 5. Bitirme
```bash
dotnet test tools/core-tests                      # Core değişikliği her zaman
dotnet run --project tools/level-validator        # seviyeleri etkileyen değişiklik
"$UNITY" -batchmode -nographics -projectPath unity -runTests -testPlatform EditMode -testResults artifacts/editmode.xml
```
- Core testleri `unity/Assets/_Project/Tests/EditMode/Core/` altında; dotnet projesi bu klasörü olduğu gibi derler, ayrıca kayıt gerekmez. Testler sadece NUnit ve `Lumo.Core` kullanmalı (UnityEngine yok).
- Core değiştiyse: `npm --prefix tools/sim-parity test`
- Seviye etkilendiyse: `LevelValidator.ValidateAllCli`
- `CLAUDE.md` "Bitti" tanımını uygula; ilgili faz görevini `docs/12`'de işaretle.
- Unity'nin yerelde kurulu olmadığı veya çalıştırılamadığı durumda testlerin **çalıştırılmadığını** açıkça söyle.
