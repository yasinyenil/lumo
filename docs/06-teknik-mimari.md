# 06 · Teknik Mimari

## Teknoloji yığını
| Alan | Seçim | Not |
|---|---|---|
| Motor | Unity 6 LTS (6000.x) | Android + iOS tek kod tabanı |
| Render | URP 17 (Universal Renderer), 3 kalite seviyesi (Low/Medium/High) | Gölgeler kapalı, Vulkan (Android) / Metal (iOS), ASTC, lineer renk; bloom + nötr tonemapping (`Lumo → Setup → URP, Quality and Platforms`) |
| Kamera | Cinemachine 3 (Unity 6.6 paketi) | Genel bakış / ada / bulmaca kameraları, yumuşak geçiş (`MobileCameraController`) |
| Dil | C# (.NET Standard 2.1) | |
| Girdi | Input System | Dokunma, fare (editör), gamepad (ileride) |
| UI | UI Toolkit | Menüler; oyun içi HUD da UI Toolkit |
| Asset yönetimi | Addressables | Ada paketleri ayrı indirilebilir grup |
| Lokalizasyon | Kendi tablo okuyucusu (`LocTable`), `Assets/Localization/Tables/*.txt` | TR + EN; Unity Localization'a geçiş açık (karar günlüğü) |
| Animasyon | Kodla basit hareketler (şimdilik); sanatçı modelleri gelince Animator | |
| Backend | Firebase Unity SDK | Auth, Firestore, Functions, Remote Config, Analytics, Crashlytics, App Check |
| Sunucu kodu | Cloud Functions for Firebase (Node 20, TypeScript) | |
| IAP | Unity IAP | Google Play Billing + StoreKit 2 |
| CI | GitHub Actions + GameCI | |
| Min. cihaz | Android 8 (API 26), 3 GB RAM · iOS 15, iPhone 8 | 60 FPS hedef, 30 FPS taban |

## Katmanlar ve assembly'ler
```
┌──────────────────────────────────────────┐
│ Lumo.UI        (UI Toolkit ekranları)     │
├──────────────────────────────────────────┤
│ Lumo.Game      (MonoBehaviour, sahne,     │
│                 sunum, ses, animasyon)    │
├──────────────┬───────────────────────────┤
│ Lumo.Services│ (arayüzler + Offline ve   │
│              │  Firebase implementasyon) │
├──────────────┴───────────────────────────┤
│ Lumo.Core      (saf C#: ızgara, ışın,     │
│                 hamle, çözücü, skor)      │
└──────────────────────────────────────────┘
```
- Bağımlılık yönü **sadece aşağı doğru**. `Lumo.Core` hiçbir şeye (UnityEngine dahil) bağımlı değildir: `noEngineReferences: true`.
- `Lumo.Services` arayüzleri `Lumo.Services.Abstractions` assembly'sindedir; Firebase implementasyonu `Lumo.Services.Firebase` ayrı assembly'dir. Böylece Firebase'siz (offline, test) build mümkündür.
- Bağımlılık enjeksiyonu: basit bir `ServiceLocator` (bootstrap sahnesinde kurulur). Harici DI çerçevesi yok.

## Klasör yapısı
```
Games/
├── unity/                         # Unity projesi (Faz 1'de oluşturulur)
│   ├── Assets/
│   │   ├── _Project/
│   │   │   ├── Scripts/
│   │   │   │   ├── Core/          # Lumo.Core.asmdef
│   │   │   │   ├── Game/          # Lumo.Game.asmdef
│   │   │   │   ├── Services/
│   │   │   │   │   ├── Abstractions/
│   │   │   │   │   ├── Offline/
│   │   │   │   │   └── Firebase/
│   │   │   │   └── UI/
│   │   │   ├── Scenes/            # Bootstrap, Map, Level, Cinematic
│   │   │   ├── Prefabs/
│   │   │   ├── Art/  Audio/  UI/
│   │   │   ├── Editor/            # LevelValidator, GrayboxSceneBuilder
│   │   │   └── Tests/
│   │   │       ├── EditMode/      # Lumo.Core.Tests (dotnet ile de çalışır)
│   │   │       └── PlayMode/      # Lumo.Game.Tests
│   │   ├── Levels/                # JSON seviyeler (tek kaynak)
│   │   └── Localization/
├── functions/                     # Cloud Functions (TypeScript)
│   ├── src/
│   │   ├── sim/                   # Işın simülasyonunun TS portu
│   │   ├── submitScore.ts
│   │   ├── generateDaily.ts
│   │   └── duel.ts
│   ├── levels/                    # build sırasında Assets/Levels'tan kopyalanır
│   └── test/
├── firebase/
│   ├── firestore.rules
│   ├── firestore.indexes.json
│   └── remoteconfig.template.json
├── tools/                    # core, core-tests, services, flow, level-validator, level-gen (Ada 6–7 üretici), landscape (yataya döndürme), sim-parity
│   ├── core/                      # Lumo.Core'u Unity'siz derleyen csproj (netstandard2.1, C# 9)
│   ├── core-tests/                # EditMode testlerini `dotnet test` ile çalıştırır
│   ├── level-validator/           # Seviye doğrulama + par yazma aracı
│   └── sim-parity/                # C# ↔ TS simülasyon eşdeğerliği (Faz 3)
├── docs/
└── .github/workflows/
```

## Lumo.Core ana tipleri
```csharp
namespace Lumo.Core
{
    public readonly struct Cell { public readonly int X, Y; }
    public enum Dir { N, E, S, W }
    // Üç ana rengin bit maskesi: karıştırmak = OR. Red=1, Yellow=2, Blue=4, Orange=3, Purple=5, Green=6, White=7
    public enum LightColor : byte { None, Red, Yellow, Orange, Blue, Purple, Green, White }

    public sealed class Board          // LevelData'dan kurulur, değiştirilebilir durum
    {
        public bool TryApply(Move move);    // hamle geçerli mi + uygula (Rules.Apply)
        public bool Undo();                 // hamle öncesi durum anlık görüntüsüne döner
        public BeamResult Simulate();       // deterministik ışın izleme
        public bool IsSolved { get; }
    }

    // dokun / taşı (Arg = hedef hücre) / buzu kaydır (Arg = Dir) / bekle / kaynağı kıs
    public enum MoveKind { Rotate, Place, Slide, Wait, Dim }
    public readonly struct Move { public readonly int PieceIndex; public readonly MoveKind Kind; public readonly int Arg; }
    public enum Intensity { Dim, Soft, Bright }   // kaynağın gücü; ışınlar ve segmentler taşır
    public static class SourceState { /* durum = yön | kısma adımı << 2; Facing, Intensity, Turn, Dim */ }
    public sealed class BeamResult    // hedef = fener, zamanlı fener, kapı, Sisli, karanlık köşe
    {
        public IReadOnlyList<BeamSegment> Segments; public IReadOnlyDictionary<int, LightColor> LampHits;
        public IReadOnlyDictionary<int, Intensity> IntensityHits; public bool IsSatisfied(int target);
    }

    public static class Rules         // tek hamle: dokunulan parça değişir, saat bir tik ilerler, sonra kapılar kilitlenir
    {
        public static bool Apply(LevelData level, int[] cells, int[] states, Move move);   // cam, buz ve portal durumu = bulunduğu hücre
        public static void Latch(LevelData level, int[] cells, int[] states);              // ışık alan, sırası gelmiş kapıları açar
    }

    public static class Solver        // BFS / A*; durum hash'i ile
    {
        public static SolveResult Solve(LevelData level, int[] startStates = null, int maxStates = 200_000);
        public static Move? NextHint(Board current);
    }

    public static class Scoring
    {
        public static int Stars(int moves, int par, int slack);
        public static long LeaderboardScore(int moves, int timeMs);
    }
}
```
**Seviye okuma:** `LevelJson.Parse` (Core içindeki bağımlılıksız `MiniJson` ile), kuralları `LevelValidation.Validate`, dosya işlemleri `LevelCorpus` yapar. Unity editörü, dotnet aracı ve testler aynı kodu kullanır.

**Unity'siz derleme:** `tools/core` aynı kaynak dosyaları .NET Standard 2.1 + C# 9 ile derler; Unity'nin desteklemediği bir API veya dil özelliği kullanılırsa derleme kırılır.

**Determinizm kuralları:** `float` yok (tamsayı ızgara), `Dictionary` iterasyon sırasına güvenilmez, rastgelelik sadece seed'li `System.Random` ile. Zamanlı fenerler "tik" sayacıyla çalışır, gerçek zamanla değil.

## Servis arayüzleri
```csharp
public interface ISaveService      { SaveData Load(); void Save(SaveData d); event Action<SaveData> RemoteMerged; }
public interface IAuthService      { string PlayerId { get; } bool IsLinked { get; } Task SignInAnonymously(); Task LinkApple(); Task LinkGoogle(); }
public interface ILeaderboardService { Task<SubmitResult> Submit(ScoreSubmission s); Task<IReadOnlyList<LeaderboardEntry>> Top(string boardId, int n); Task<LeaderboardEntry?> Mine(string boardId); }
public interface IDailyService     { Task<LevelData?> GetToday(); IReadOnlyList<LevelData> Cached { get; } }
public interface IDuelService      { Task<string> Create(string levelId); Task<DuelInfo> Join(string code); }
public interface IRemoteConfig     { T Get<T>(string key, T fallback); }
public interface IAnalytics        { void Log(string evt, params (string, object)[] p); }  // 13 yaş altında NoOp
public interface IConnectivity     { bool IsOnline { get; } event Action<bool> Changed; }
```
Her arayüzün bir **Offline** implementasyonu vardır (ör. `OfflineLeaderboardService` her gönderimi `RetryLater` ile SyncQueue'da bekletir). Uygulama Firebase başlatılamazsa otomatik olarak offline implementasyonlarla çalışır.

Mevcut kod (`Scripts/Services/`, ikisi de `noEngineReferences: true`, `tools/services` ile Unity'siz derlenir ve `tools/core-tests` ile test edilir):
- `Lumo.Services.Abstractions`: arayüzler, `ServiceLocator`, `ConfigKeys` (Remote Config anahtarları + varsayılanlar), `SyncQueue`, `GatedAnalytics` (13 yaş altında ve onaysız hiçbir olay göndermez).
- `Lumo.Services.Offline`: `FileSaveService` (geçici dosya → yer değiştirme, son sağlam kayıt `save.bak`; bozuk kayıtta yedeğe, o da bozuksa boş kayda döner, asla hata fırlatmaz), `MemorySaveService`, `OfflineConnectivity`, `NoOpAnalytics`, `DefaultRemoteConfig`, `OfflineLeaderboardService`, `OfflineAuthService`.
- Oyun kuralı olan kısımlar Core'dadır (`Scripts/Core/Progress/`): `SaveData`, `Progression` (yıldız, toz, kapılar, atlama, başarımlar), `AgeGate`, `SaveJson` (checksum + şema göçü).

## Sunum katmanları (Faz 2)
- `Lumo.Game.Flow` (`Scripts/Game/Flow/`, `noEngineReferences: true`, `tools/flow` ile Unity'siz derlenir): `LocTable`, `StoryCatalog` + `DialogueQueue` (hangi sahne ne zaman, bir kez), `MapModel` (ada/seviye durumu ve kilit nedeni), `LevelSession` (süre, ipucu politikası, sonuç kaydı; çözücü `Task.Run` ile ana thread dışında), `Nicknames`, `ParentalGate`, `Profiles`.
- `Lumo.Game`: `BoardView` ızgarayı yer tutucu şekillerle çizer, renkleri sembolle de gösterir; `Dev/LevelView` gri kutu aracıdır.
- `Lumo.UI` (v2): `GameApp` tek MonoBehaviour, ekran başına `partial` dosyalara bölünmüş (`GameApp.cs` ortak kurulum ve kare döngüsü; `.Players`, `.Map`, `.Daily`, `.Shore`, `.Workshop`, `.Album`, `.Story`, `.Level`, `.Settings`); ekranları UI Toolkit öğeleriyle kodla kurar, görünüm `Assets/_Project/UI/Lumo.uss` stil sayfasındadır (renk ve ölçü değişkenleri, `.lumo` köküyle temadan üstün seçiciler, `:hover`/`:active` geçişleri, metin boyutu ve "efektleri azalt" sınıfları). Yazı tipi Inter (SIL OFL, `UI/Fonts/`, lisansı yanında). İkonlar, yıldızlar, gece göğü, adalar, Lumo ve portreler `Painter2D` ve köşe renkli mesh ile çizilir (`Art.cs`): görüntü dosyası yok, her boyutta keskin. Düğmeler temanın `Button`'ı değil, `Clickable` taşıyan `Tap` öğesidir. Panel 1920×1080 yatay referans, yüksekliğe göre ölçeklenir; `Screen.safeArea` uygulanır. Tahta (`Lumo.Game.BoardView`) dünya uzayında çizilir ve HUD'un bıraktığı alana (`boardSlot` öğesinin dikdörtgeni) sığdırılır. Sahneyi `Lumo → Game → Create Game Scene` üretir (yatay yönlendirmeyi ve stil sayfasını da atar).
- **Unity açıkken derleme denetimi:** Unity batch modu açık proje üzerinde çalışmaz; `Scripts/` ağacı editörün kendi `UnityEngine.*.dll` dosyalarına karşı geçici bir dotnet projesiyle derlenerek denetlenebilir (yerel kontrol, repoda değil).

## 3D dünya ve sahne yapısı (v2)
Tek sahne `Scenes/Game.unity`, `Lumo → Game → Create Game Scene (build + bake)` ile üretilir (batch:
`-executeMethod Lumo.Editor.GameSceneBuilder.CreateCli`, `-noBake` ile pişirmesiz):
```
Game
├── World                     WorldDirector (ada seçimi, ilerleme, ortam hareketleri)
│   ├── Sea, Sun (Baked)
│   └── Island01_RedCoral … Island07_PurpleClockTower      IslandProgress
│       ├── Environment       Ground (static, MeshCollider), Lighthouse + LampRoom, Corals/Palms/… (mercan ve
│       │                     benzerleri GPU instancing, diğerleri static batching)
│       ├── Life              çiçekler, balıklar (ada kurtarılınca)
│       ├── Fog               sis bulutları (ada kurtarılana kadar)
│       ├── Puzzle            tahtanın çapası: bulmaca bu adanın düzlüğünde kurulur
│       └── Lighting          Lighthouse Light (Mixed, düşük yoğunluk), Light Probes
├── Cameras                   Main Camera (CinemachineBrain) + CM Overview / CM Island / CM Puzzle, MobileCameraController
├── Post                      Volume (Bloom, Tonemapping, Color Adjustments, Vignette)
├── UI                        UIDocument + GameApp
└── Managers                  PuzzleManager
```
- **Işık:** güneş *Baked*, fener *Mixed* + emissive lamba; lightmap CPU ile düşük çözünürlükte (3 texel/birim) pişirilir,
  dinamik parçalar (bulmaca, Lumo, çiçekler) light probe'lardan ışık alır. Occlusion culling hesaplanır.
- **Bulmaca betikleri** (`Scripts/Game/World/`): `LightRaySolver` ışının nereye gittiğini ve hedeflere ulaşıp
  ulaşmadığını dünya uzayında verir ama kuralları **Lumo.Core'un deterministik `BeamTracer`'ından** alır (çözücü, par,
  sunucu ve testlerle aynı); `MirrorController` dokunulabilir parçayı işaretler (dokun ya da yana sürükle = bir adım
  döndür); `PuzzleManager` oturumu, 3D tahtayı (`PuzzleView`) ve parmakları yönetir (sürükleyerek buz itme ve cam
  taşıma dahil); `IslandProgress` fener yanınca adayı dönüştürür; `MobileCameraController` kameraları HUD'un boş
  bıraktığı alana sığdırır, iki parmakla yakınlaştırma/hafif döndürme sağlar.
- **Kural değişmedi:** ızgara, hamle, par ve sim-parity aynı; 3D yalnızca sunum katmanıdır.
- **Performans hedefi:** orta telefonda 60 FPS, < 40 draw call, toplam < 15.000 üçgen (görünür sahne), < 200 MB bellek.
  Bir ada görünümünde: adanın statik meshleri 1–2 batch, mercanlar instancing, tahta karoları tek mesh. Cihazda
  ölçülmedi; Faz 6 kontrol listesinde.

## Kayıt ve senkronizasyon
- **Yerel kayıt:** `persistentDataPath/save.json` (bütün profiller tek dosyada), `schemaVersion` + SHA-256 checksum. Yazma atomik (geçici dosya → yer değiştirme), önceki sağlam kayıt `save.bak`.
- **SaveData:** profil (yaş grubu, mod, kostüm), seviye ilerlemesi (`levelId → {bestMoves, bestTimeMs, stars, version}`), kristal tozu, başarımlar, ayarlar, `SyncQueue`.
- **SyncQueue:** Bekleyen skor gönderimleri (hamle listesiyle, sunucu yeniden oynatır). `IConnectivity.Changed(true)` olunca sırayla gönderilir; kabul ya da kalıcı ret kuyruktan çıkarır, ağ hatası denemeyi durdurur (geri çekilme 2, 4, 8 … 300 sn).
- **Bulut kayıt:** Firestore `players/{uid}/save/main` dokümanı. Birleştirme kuralı: her seviye için **en iyi** değer alınır, kristal tozu için sunucu tarafında tutulan defter (`ledger`) esastır (çift harcama önlenir).
- **Cihaz değişimi:** Apple/Google hesabı bağlanmış oyuncu yeni cihazda giriş yapınca bulut kaydı çekilir ve yerelle birleştirilir.

## Sahne akışı
`Bootstrap` (servisleri kurar, yaş kapısı ilk açılışta) → `Map` (ada haritası, Bay Kabuk) → `Level` (additive yüklenen ızgara) ↔ `Cinematic` (additive).

## Performans bütçesi
- Açılış ≤ 4 sn (orta segment Android). İlk indirme ≤ 150 MB; Ada 3–7 Addressables ile isteğe bağlı indirilir (~40 MB/ada).
- Simülasyon < 1 ms/hamle; çözücü ipucu < 50 ms (ana thread dışı, `Task.Run`).
- Draw call < 80, bellek < 400 MB.
- **Kare hızı:** `FramePacer` (`Scripts/Game/World`) `Application.targetFrameRate = 60` ister (Unity'nin mobil varsayılanı 30). `FrameBudget` (`Lumo.Game.Flow`, EditMode testli) 2 sn'lik pencerelerde ortalama kare süresine bakar; art arda iki pencere bütçenin 1,2 katını aşarsa kalite seviyesini bir indirir (High → Medium → Low). Oturum içinde geri yükseltmez: kare hızı sınırlıyken boşluk ölçülemez ve seviyeler arası gidip gelme daha kötü görünür. 250 ms üstü tek kareler (yükleme, arka plandan dönüş) sayılmaz.
- **Kare başına iş yok:** tahta (`PuzzleView.Refresh`) yalnızca hamle, geri alma, sıfırlama ve ipucunda çizilir ve ışını bir kez izler; arada yalnızca işaret halkası nabız atar (`PuzzleView.Pulse`). HUD metinleri yalnızca değer değişince yazılır (süre saniyede bir), harita etiketleri yalnızca kamera/ekran değişince yerleşir, dokunma ışını `RaycastNonAlloc` kullanır.
- **Materyaller:** SRP Batcher açık olduğu için renk değiştiren parçalar kendi materyalini taşır (MaterialPropertyBlock SRP Batcher'ı bozardı); bu materyaller tahtayla birlikte yok edilir, seviye geçişlerinde sızmaz.
- **GPU:** ek ışıklar (fener lambaları) Low'da vertex başına, Medium'da nesne başına en fazla 2. Bloom çeyrek çözünürlükten başlar, en fazla 5 geçiş. Ayarlar `Lumo → Setup → URP, Quality and Platforms` ve sahne kurulumuyla uygulanır.

## Sürümleme
- Uygulama: `MAJOR.MINOR.PATCH` + platform build numarası (CI run numarası).
- Seviye verisi: her seviyenin kendi `version` alanı; leaderboard ID'si `level:<id>:v<version>`.
- Kayıt şeması: `SaveData.schemaVersion` + migration fonksiyonları (`SaveMigrations.cs`).
