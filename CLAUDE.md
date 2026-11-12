# CLAUDE.md · Lumo ve Kayıp Alacakaranlık

Her yaştan oyuncu (6–99) için Android + iOS, yatay ekran, düşük poligonlu 3D (URP + Cinemachine) ışık yönlendirme bulmacası macerası. Unity 6 (C#) + Firebase. Offline-first: hikayenin tamamı internetsiz oynanır. Online özellikler (günlük bulmaca, leaderboard, düello, bulut kayıt) kodda durur ama v2'de `online_enabled` Remote Config anahtarıyla kapalıdır.
Tüm tasarım kararları `docs/` altında: **önce [docs/00-index.md](docs/00-index.md) okunur.**
**v3 planı (onay bekliyor):** yürüyerek keşif, ışıkla iz sürme, atölye. [docs/v3/00-ozet.md](docs/v3/00-ozet.md); çelişkide v3 geçerlidir.

## Altın kurallar
1. **`Lumo.Core` saf C#'tır.** `UnityEngine` referansı yok (`noEngineReferences: true`), `float` yok, seed'siz rastgelelik yok. Simülasyon deterministiktir.
2. **Her oyun kuralı değişikliği EditMode testi ister.** Işın davranışı değişirse `functions/src/sim` TS portu da aynı PR'da güncellenir ve `tools/sim-parity` geçmelidir.
3. **Offline önce.** Her servis için Offline implementasyon olmalı. Ağ yokken hiçbir ekran hata vermez ya da kilitlenmez; online işlemler `SyncQueue`'ya girer.
4. **İstemci skoru asla doğrudan yazmaz.** Leaderboard, defter (kristal tozu) ve haklar sadece Cloud Functions tarafından yazılır. Firestore Rules bunu zorlar.
5. **Çocuk güvenliği pazarlık konusu değil:** serbest metin girişi yok, sohbet yok, oyuncudan kişisel veri yok; 13 yaş altında Analytics kapalı; mağaza, hesap bağlama, düello ve dış bağlantılar ebeveyn kapısı arkasında. Yeni SDK eklemeden önce [docs/10](docs/10-cocuk-guvenligi-gizlilik.md) kontrol listesi.
6. **Kodda sabit metin yok.** Kullanıcıya görünen her metin bir loc anahtarıdır, TR + EN birlikte eklenir. Tek istisna `Scripts/Game/Dev/` altındaki geliştirici araçları (gri kutu oynatıcı); bunlar oyuncuya gitmez.
7. **Seviye JSON'u tek kaynaktır.** `par` elle yazılmaz, `LevelValidator` doldurur.
8. **Doküman güncel kalır.** Tasarımı değiştiren PR ilgili `docs/` dosyasını ve gerekiyorsa `docs/00-index.md` karar günlüğünü de günceller.

## Proje yapısı
```
unity/          Unity projesi (Assets/_Project/Scripts/{Core,Game,Services,UI}, Assets/Levels, Tests/)
functions/      Cloud Functions (TypeScript): submitScore, generateDaily, duel, ...
firebase/       firestore.rules, indexes, remoteconfig şablonu
tools/          core (Lumo.Core'u Unity'siz derler), core-tests, level-validator, sim-parity
docs/           Tasarım dokümanları (00–14)
.claude/skills/ Bu proje için Claude skill'leri
```
Ayrıntı: [docs/06-teknik-mimari.md](docs/06-teknik-mimari.md).

## Kod kuralları
- Namespace `Lumo.<Katman>` (ör. `Lumo.Core`, `Lumo.Services.Firebase`). C#: PascalCase tipler/metotlar, `_camelCase` private alanlar, `camelCase` yereller.
- Bağımlılık yönü: UI → Game → Services → Core. Ters yön yasak.
- MonoBehaviour'larda oyun mantığı yok; mantık Core'da, MonoBehaviour sadece sunum yapar.
- Servislere `ServiceLocator` üzerinden erişilir; Firebase tipleri `Lumo.Services.Firebase` dışına sızmaz.
- Async: `Task` + `async/await`; ana thread'e dönüş için `UnitySynchronizationContext`. Çözücü ana thread'de çalışmaz.
- TypeScript (functions): strict mode, ESLint, her callable için giriş şeması doğrulaması (zod).
- Loc anahtarları: `DLG_<ada>_<sahne>_<sıra>`, `TUT_<ada>_<sıra>`, `UI_<ekran>_<öğe>`, `LVL_<ada>_<seviye>_TITLE`, `FB_<tür>_<sıra>`; v3 ada içeriği: `UI_ITEM_<malzeme>`, `UI_ZONE_<bölge>`, `UI_QUEST_<görev>[_WHO|_ASK|_DONE]`.

## Komutlar
```bash
# Unity olmadan (her değişiklikten sonra; CI da bunları çalıştırır)
dotnet test tools/core-tests                          # Core + seviye korpusu testleri
dotnet run --project tools/level-validator            # seviye doğrulama
dotnet run --project tools/level-validator -- --write # çözücünün par'ını dosyalara yaz
dotnet run --project tools/island-validator           # v3 ada doğrulama (bitirilebilirlik, başvurular); --steps yürüyüşü yazar
dotnet build tools/core                               # Core, Unity'nin API'siyle (netstandard2.1, C# 9) derleniyor mu
dotnet build tools/services                           # Services.Abstractions + Offline, aynı kısıtlarla
dotnet build tools/flow                               # Lumo.Game.Flow (ekran mantığı), aynı kısıtlarla
dotnet run --project tools/level-gen -- 06-04          # Ada 6–7 seviyelerini spesifikasyondan üret (çözücüyle süzülür)
# Oyun sahnesini kur + ışığı pişir (Unity kapalıyken; -noBake ile hızlı)
"$UNITY" -batchmode -projectPath unity -executeMethod Lumo.Editor.GameSceneBuilder.CreateCli -quit
# v3 yürüme prototipi sahnesi (gri kutu): Scenes/Explore.unity
"$UNITY" -batchmode -projectPath unity -executeMethod Lumo.Editor.ExploreGrayboxBuilder.CreateCli -quit
# Unity EditMode testleri (UNITY yolu ortama göre)
"$UNITY" -batchmode -nographics -projectPath unity -runTests -testPlatform EditMode -testResults artifacts/editmode.xml
# Seviye doğrulama
"$UNITY" -batchmode -nographics -projectPath unity -executeMethod Lumo.Editor.LevelValidator.ValidateAllCli -quit
# Functions
npm --prefix functions run build && npm --prefix functions test
# Emulator (Rules + Functions testleri)
firebase emulators:exec --project lumo-dev "npm --prefix functions test"
# Simülasyon eşdeğerliği
npm --prefix tools/sim-parity test
```
`firebase deploy` ve store yüklemeleri **asla kullanıcı onayı olmadan** çalıştırılmaz; prod deploy'ları CI'daki `production` ortamından yapılır.

## Hangi iş, hangi skill
| İş | Skill |
|---|---|
| Yeni seviye tasarlamak, seviye tablosunu doldurmak | `level-design` |
| Diyalog, sahne, hikaye metni yazmak | `story-writing` |
| Metin eklemek / çeviri / eksik anahtar kontrolü | `localization` |
| Unity tarafında yeni özellik veya mekanik | `unity-feature` |
| Function, Firestore Rules, Remote Config değişikliği | `firebase-backend` |
| Test çalıştırma, playtest raporu, release öncesi kontrol | `qa-playtest` |
| Android/iOS build, sürüm, store gönderimi | `release-build` |

## "Bitti" tanımı
- [ ] İlgili testler yazıldı ve yeşil (`dotnet test tools/core-tests`; Unity'ye özel kodda Unity Test Runner; backend ise emulator)
- [ ] Uçak modunda denendi veya offline davranışı testle kapsandı
- [ ] Yeni metinler TR + EN
- [ ] Çocuk profili (under13) davranışı düşünüldü
- [ ] İlgili `docs/` dosyası güncel
- [ ] Mevcut faz görev listesinde ([docs/12](docs/12-yol-haritasi.md)) işaretlendi

## Commit ve dal
- Dal: `feat/<kısa-ad>`, `fix/<kısa-ad>`, `content/<ada>-<konu>`, `docs/<konu>`.
- Commit mesajı: `<alan>: <ne yapıldı>` (ör. `core: prizma ışın bölme`, `levels: 02-01..02-05`, `functions: submitScore süre kontrolü`).
- Commit ve push kullanıcı istemedikçe yapılmaz.
