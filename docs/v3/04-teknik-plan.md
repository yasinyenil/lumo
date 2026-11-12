# v3 · 04 · Teknik Plan

Altın kurallar (CLAUDE.md) geçerli. Katman yönü aynı: UI → Game → Services → Core.

## İlke: kural Core'da, hareket Game'de
- **Oyun kuralları** (görev durumu, envanter, tarif, ipucu zinciri, dünya bulmacası durumu) `Lumo.Core`'dadır: saf C#,
  `float` yok, deterministik, `dotnet test` ile sınanır.
- **Hareket ve his** (yürüyüş, kamera, ışık konisi, animasyon) `Lumo.Game`'dedir ve gerçek zamanlıdır. Game, Core'a
  yalnız **ayrık olaylar** yollar: `Entered(zone)`, `Lit(target, color, intensity)`, `Picked(item)`,
  `Interacted(id)`. Core kuralı uygular, yeni durumu verir; Game gösterir.
- Sonuç: aynı olay dizisi her cihazda aynı kayda götürür; kare hızı ve fizik farkı oyun durumunu etkilemez.
- Fener Odaları mevcut `Board` / `Solver` / `BeamTracer` ile çalışır; ışın kuralları, TS portu ve sim-parity **değişmez**.

## Yeni Core modülleri
> **Adlandırma (uygulama):** `Lumo.Game.World` v2'de dolu olduğu için keşif kodu `Lumo.Core.Explore` ve
> `Lumo.Game.Explore` ad alanlarındadır; aşağıdaki `Lumo.Core.World` taslağı `Lumo.Core.Explore` olarak okunur.
> Olay ve nesne kimlikleri `string`'dir (JSON'daki id). Hız ve nişan sayıları motor bağımsız `Lumo.Game.Flow.Locomotion`'dadır.
```csharp
namespace Lumo.Core.World
{
    public sealed class IslandData      // Assets/Islands/<nn>.json'dan
    { public ZoneData[] Zones; public QuestData[] Quests; public ClueData[] Clues;
      public PuzzleData[] Puzzles; public ItemSpawn[] Items; public RoomRef[] Rooms; }

    public sealed class WorldState      // kaydedilen, değiştirilebilir durum
    { public bool Apply(WorldEvent e, out IReadOnlyList<WorldChange> changes); }

    public readonly struct WorldEvent   { public readonly WorldEventKind Kind; public readonly int Id; public readonly int Arg; }
    public enum WorldEventKind          { Enter, Light, Pick, Interact, RoomSolved, Crafted, GameWon }

    public static class WorldSolver     // içerik doğrulaması: ada bitirilebilir mi, kilitlenme var mı
    { public static WorldReport Check(IslandData island); public static WorldEvent? NextStep(IslandData i, WorldState s); }
}
namespace Lumo.Core.Craft
{
    public sealed class RecipeData      { public string Id; public string[] Inputs; public CraftStep[] Steps; public string Output; }
    public static class Crafting        // girdi kümesi → tarif ya da Tuhaf Karışım (deterministik tablo)
    { public static CraftResult Combine(RecipeBook book, IReadOnlyList<string> inputs); }
    public sealed class Inventory       { public int Count(string item); public void Add(string item, int n); }
}
```
`WorldSolver.NextStep` yardım merdiveninin ("sıradaki iz") kaynağıdır; v2'deki `Solver.NextHint` ile aynı fikir.

## Veri: ada JSON'u tek kaynaktır
`unity/Assets/Islands/01.json` (özet):
```json
{
  "id": "01", "zones": [{ "id": "kiyi", "opensWith": null }, { "id": "koy", "opensWith": "clue:01-c3" }],
  "clues":   [{ "id": "01-c1", "kind": "track", "zone": "kiyi", "needsLight": true, "leadsTo": "01-c2" }],
  "quests":  [{ "id": "QST_01_02", "needs": ["item:yosun", "puzzle:ocak"], "gives": ["recipe:mercan-cayi"] }],
  "rooms":   [{ "level": "01-01", "zone": "kiyi", "required": true, "opens": "zone:koy" }],
  "recipes": [{ "id": "mercan-cayi", "inputs": ["yosun", "sicak-su"], "steps": ["heat", "pour"], "output": "cay" }]
}
```
- Konumlar JSON'da değil, sahnede: her nesne bir `WorldAnchor` (id) taşır. Doğrulayıcı JSON'daki her id'nin sahnede,
  sahnedeki her anchor'ın JSON'da olduğunu denetler.
- Seviye JSON'ları (`Assets/Levels`) değişmez; `par` yine `LevelValidator` ile dolar.

**Uygulanan şema (2026-11-11):** `zones[].opensWith`, `quests[].needs` ve `gives` `tür:id` başvurularıdır:
`clue:` (bulundu), `quest:` (bitti), `craft:` (tarif yapıldı), `item:` (çantada; görevde teslim edilir),
`recipe:` (tarif kartı). `items[]` toplama noktalarıdır (`id`, `item`, `zone`); malzeme tükenmez, çanta bir
malzemeden en çok 9 taşır. `rooms[]` Fener Odalarıdır (`id`, `level`, `zone`, `required`); `room:` başvurusu oda
çözülünce karşılanır, ada yalnız zorunlu odalar çözülünce biter, çözülmüş oda yeniden oynanabilir. Tarif 2–4 girdi alır, sıra önemsizdir; eşleşmeyen karışım `odd-0..7` verir.

**HUD ve metin (uygulama, 2026-11-12):** `IInteractable` bağlam eylemini (`UseKind`: çevir, bak, topla, konuş, ver,
karıştır), konusunu ve işaret noktasını bildirir; `Lumo.UI.ExploreScreen` bunları nesne üstü işaret ve bağlam
düğmesi olarak gösterir, dokunuşu almaz (`ExploreInput` aynı yerleri dinler). Hedef kartı `ExploreGuide.Goal`
(`WorldSolver.NextStep`'ten) ile dolar. Ada id'leri loc anahtarına çevrilir: `UI_ITEM_<MALZEME>`, `UI_ZONE_<BÖLGE>`,
`UI_QUEST_<GÖREV>` (+ `_WHO`, `_ASK`, `_DONE`); `ExploreGuideTests` her ada JSON'u için TR + EN varlığını denetler.
Üretilen mesh'ler `World/Explore/` altındadır (`World/Generated` oyun sahnesi kurulurken silinir).

## Game katmanı (yeni)
| Bileşen | İş |
|---|---|
| `PlayerMotor` | `CharacterController` ile yürü / koş, eğim, kenar korkuluğu; `PlayerInput` (çubuk, dokun-yürü) |
| `LanternController` | Koni nişanı (45° kenetli), renk / yoğunluk, `ILightReceiver`'lara olay |
| `Interactable`, `WorldAnchor` | Bağlam eylemi, id ↔ Core eşlemesi |
| `WorldDirector` | Olayları `WorldState`'e iletir, `WorldChange`'leri sahneye uygular (kapı aç, nesne göster, sahne oynat) |
| `ClueView`, `TrailRenderer` | İzlerin ışık altında görünmesi, yardım izi |
| `RoomPortal` | Fener Odası'na giriş: kamera tahtaya iner, mevcut `PuzzleManager` devralır |
| `CraftTable` | Atölye sunumu; adımlar jest → `Crafting.Combine` |
| `IslandStreamer` | Ada sahnesini additive yükle / boşalt (Addressables) |
| `FollowCamera` | Cinemachine takip + bölge çerçeveleri |

Dokun-yürü NavMesh ile çalışır. **Uygulama (2026-11-12):** AI Navigation paketi yerine motorun kendi AI modülü
kullanılır; `ExploreNav` yürünebilir zemini sahne açılırken collider'lardan üretir (pişirilecek asset yok, bölge
açılınca yeniden üretir). Yeni paket ya da SDK eklenmedi (`docs/10` yükü yok).
Giriş Input System; gamepad haritası baştan tanımlanır.

## Sahne ve performans
- v2'nin "tek sahne, yedi ada" kurgusu yerine: `Bootstrap` + `Voyage` (takımada, uzaktan) + **ada başına bir sahne**
  (additive). Aynı anda bellekte tek ada.
- Bütçe (yürüme, orta segment): **≤ 80 draw call, ≤ 60k üçgen, ≤ 300 MB, 60 FPS hedef / 30 taban.** Tek palet atlası,
  static batching, GPU instancing, baked ışık + light probes sürer. Lumo'nun feneri tek gerçek zamanlı ışıktır
  (gölgesiz); ışık konisi mesh + shader'dır.
- `FrameBudget` (uyarlanır kalite) aynen kullanılır. Açılıştan kontrole ≤ 6 sn; adalar arası yükleme ≤ 3 sn
  (yolculuk sahnesi yüklemeyi gizler).

## Kayıt ve göç
`SaveData` v3: mevcut alanlara `Islands[]` (bölge, ipucu, görev, toplanan), `Inventory`, `Recipes`, `Position`
(ada + son güvenli nokta id'si) eklenir. v2 kaydı açılınca: çözülen seviyeler çözülmüş oda olur, yıldız, toz, kostüm,
kıyı ve albüm korunur; hikâye ilerlemesi en son bitirilen adanın köyünden başlar. Göç saf Core'dadır ve testlidir.

## Servisler ve online
Arayüzler aynı. Offline implementasyon tam; online (`online_enabled = false`) kapalı kalır. Leaderboard yalnız Usta
odaları içindir, `submitScore` değişmez. Yeni Remote Config anahtarı: `v3_world_enabled` (geçiş sürecinde v2 akışına
dönebilmek için; içerik tamamlanınca kaldırılır).

## Araçlar ve testler
| Araç / test | İş |
|---|---|
| `tools/core`, `tools/core-tests` | Yeni `World` ve `Craft` modülleri aynı projelerde; her kural için EditMode testi |
| `tools/island-validator` (yeni) | Her ada: bitirilebilir, kilitlenmez, her ayrımda ≥ 2 ipucu türü, her tarifin malzemesi ulaşılabilir, bütün loc anahtarları TR + EN |
| `Lumo.Editor.IslandAnchors` (yeni) | Sahne ↔ JSON id denetimi (batchmode, CI) |
| PlayMode testleri | `PlayerMotor` (eğim, kenar), bot: `WorldSolver.NextStep` ile adayı baştan sona yürütür |
| `tools/sim-parity`, functions testleri | Değişmez, yeşil kalmalı |

## Emekliye ayrılanlar
`GameApp` harita / ada paneli ekranları (→ Yolculuk + Defter), tek sahnelik `GameSceneBuilder` düzeni (→ ada
sahneleri), `Scripts/Game/Dev` gri kutu oynatıcı (kalır, yalnız oda testi için). Silme, yerine geçen parça
tamamlanınca aynı pakette yapılır.

## Teknik riskler
| Risk | Önlem |
|---|---|
| Koddan üretilen ortam yürünecek kalitede olmaz | Faz V3-1 gri kutuyla his doğrulanır; ada sahneleri elle dizilir, `Props` kiti parça sağlar |
| Yürüme hissi mobilde kötü | İlk hafta yalnız `PlayerMotor` + kamera; cihazda playtest olmadan içerik yok |
| İçerik kilitlenmeleri | `WorldSolver` + bot CI'da zorunlu |
| Performans (3× üçgen) | Ada başına sahne, bütçe testi, `FrameBudget` |
| Kapsam | Ada 1 dikey dilimi bitmeden Ada 2'ye başlanmaz ([05](05-yol-haritasi.md)) |
