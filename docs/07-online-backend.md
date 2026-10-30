# 07 · Online Altyapı (Firebase)

> **v2 durumu (2026-10-28):** İlk sürüm tamamen offline; hesap, leaderboard, düello, günlük bulmaca ve bulut kayıt
> **kapalı**. Bu dokümandaki altyapı silinmedi: Functions, Rules ve `functions/src/sim` (yeni ışık yoğunluğu ve sıralı
> kapı kurallarıyla birlikte) güncel tutulur, sim-parity yeşil kalır. Oyun `online_enabled` Remote Config anahtarı
> açılana kadar (varsayılan `false`) yalnızca Offline servisleri kullanır. Gerçek oyuncu talebi oluşursa açılır.

## Ortamlar
| Proje | Amaç |
|---|---|
| `lumo-dev` | Geliştirme, emulator ile birlikte |
| `lumo-staging` | TestFlight / Play kapalı test |
| `lumo-prod` | Canlı |
Unity tarafında `google-services.json` / `GoogleService-Info.plist` build profiline göre seçilir. Bu dosyalar repoya **girmez** (CI secret).

## Kimlik doğrulama
1. İlk açılışta **Anonymous Auth** (kullanıcıya hiçbir şey sorulmaz).
2. İsteğe bağlı hesap bağlama: **Sign in with Apple** (iOS'ta zorunlu seçenek), **Google Sign-In**. 13 yaş altı profillerde bağlama ekranı ebeveyn kapısı arkasındadır.
3. E-posta/şifre yok, telefon yok.
4. **Görünen ad:** Sunucu, `adjectives × animals × 2 hane` listesinden üretir ("Cesur Martı 42"). Oyuncu sadece listeden yeniden üretebilir, serbest metin yazamaz.

## Firestore veri modeli
```
players/{uid}
  displayName: "Cesur Martı 42"
  ageBand: "under13" | "13plus"
  costume: "default"
  createdAt, lastSeenAt
  flags: { banned: false }

players/{uid}/save/main          # bulut kayıt (istemci yazar, Rules şema kontrolü yapar)
  schemaVersion, progress{...}, settings{...}, updatedAt

players/{uid}/ledger/{entryId}   # kristal tozu defteri (sadece Functions yazar)
  delta, reason, ref, at

leaderboards/{boardId}           # boardId: level:01-03:v1 | daily:2026-10-26 | weekly:2026-W44
  meta: { type, levelId, opensAt, closesAt }
leaderboards/{boardId}/entries/{uid}   # sadece Functions yazar
  score, moves, timeMs, displayName, costume, submittedAt

daily/{yyyy-mm-dd}
  levelJson, par, publishedAt

duels/{code}
  levelId, createdBy, createdAt, expiresAt (7 gün)
  results/{uid}: { moves, timeMs, reaction }
```
**Neden ayrı leaderboard dokümanları?** Firestore'da `orderBy(score).limit(100)` sorgusu ucuz ve hızlıdır. Oyuncunun sıralaması için `count()` aggregation sorgusu kullanılır (`score < myScore`).

## Cloud Functions
| Fonksiyon | Tip | Görev |
|---|---|---|
| `submitScore` | Callable, App Check zorunlu | Skoru doğrular ve yazar |
| `getRank` | Callable | `count()` ile oyuncunun sırası + çevresindeki 5 kişi |
| `generateDaily` | Scheduled (her gün 23:30 UTC) | Ertesi günün bulmacasını havuzdan seçer, `daily/`'e yazar |
| `rollWeekly` | Scheduled (Pazartesi 00:00 UTC) | Haftalık seti açar, önceki haftanın rozetlerini dağıtır |
| `createDuel` / `joinDuel` | Callable | 6 haneli kod üretir (karışabilecek karakterler yok: 0/O, 1/I) |
| `grantDust` / `spendDust` | Callable | Defter üzerinden kristal tozu işlemleri |
| `rerollName` | Callable | Yeni görünen ad üretir (günde 3) |
| `deleteAccount` | Callable | Tüm oyuncu verisini siler (KVKK/GDPR "unutulma hakkı") |
| `verifyPurchase` | Callable | Apple/Google makbuz doğrulaması, `entitlements` yazar |

### `submitScore` doğrulama (anti-cheat)
İstek: `{ boardId, levelId, levelVersion, moves: Move[], timeMs, clientBuild }`
1. Auth + App Check token geçerli mi? Oyuncu banlı mı?
2. Board açık mı (`opensAt ≤ now ≤ closesAt`)? Günlük bulmaca için tolerans: UTC+36 saat (offline oynayanlar için).
3. Seviye JSON'u `functions/levels/` veya `daily/` içinden yüklenir, sürüm eşleşir mi?
4. **Hamle listesi TS simülasyonunda yeniden oynatılır.** Sonuç `IsSolved` değilse reddedilir.
5. `moves.length ≥ par` olmalı (par altı imkansızdır → anında red + şüpheli işaret).
6. `timeMs ≥ moves.length × 150` (insan sınırı) ve `timeMs ≤ 2 saat`.
7. Hız sınırı: oyuncu başına dakikada 10 gönderim.
8. Mevcut kayıttan daha iyiyse `entries/{uid}` güncellenir (transaction).

**C# ↔ TS eşdeğerliği:** `tools/sim-parity` tüm seviye korpusunu ve rastgele hamle dizilerini her iki simülasyonda çalıştırıp sonuçları karşılaştırır; CI'da zorunludur.

**Kod:** Doğrulama adımları 3–6 saf fonksiyondur: `functions/src/replay.ts` (`validateReplay`), Firestore'suz test edilir. Hamle biçimi `{ piece, kind, arg }`; `kind`: 0 dokun, 1 taşı (`arg` = hücre), 2 kaydır (`arg` = yön), 3 bekle (`piece` = -1). İstemci aynı listeyi `PendingScore.Solution` olarak SyncQueue'da tutar. Hız sınırı sayacı `players/{uid}/meta/rate` dokümanındadır (istemciye kapalı); `deleteAccount` bunu da silmelidir.

## Güvenlik kuralları (özet)
```
match /players/{uid} {
  allow read: if request.auth.uid == uid;
  allow create, update: if request.auth.uid == uid
    && request.resource.data.diff(resource.data).affectedKeys().hasOnly(['costume','lastSeenAt']);
}
match /players/{uid}/save/main {
  allow read, write: if request.auth.uid == uid && validSave(request.resource.data);
}
match /players/{uid}/ledger/{e}       { allow read: if request.auth.uid == uid; allow write: if false; }
match /leaderboards/{b}/entries/{u}   { allow read: if request.auth != null; allow write: if false; }
match /daily/{d}                      { allow read: if request.auth != null; allow write: if false; }
match /duels/{c}                      { allow read: if request.auth != null; allow write: if false; }
```
Kurallar `firebase/firestore.rules` içinde tutulur ve `@firebase/rules-unit-testing` ile emulator'de test edilir (`functions/test/rules/`). Listelenmeyen her yol kapalıdır; `entitlements` ve `meta` alt koleksiyonları da istemciye kapalıdır.

## Remote Config anahtarları
| Anahtar | Varsayılan | Amaç |
|---|---|---|
| `online_enabled` | false | v2 ana anahtarı: kapalıyken oyun hiçbir online özelliği göstermez ve ağa çıkmaz |
| `store_enabled` | false | Mağaza (docs/11) hazır mı. Kapalıyken "Tüm Adalar" kilidi uygulanmaz, Ada 3–7 herkese açıktır |
| `daily_enabled` | false | Günlük bulmacayı kapatma anahtarı (`online_enabled` açıkken anlamlı) |
| `duel_enabled` | false | |
| `hint_dust_cost` | 15 | Ekonomi ayarı |
| `min_supported_build` | 1 | Zorunlu güncelleme |
| `weekly_set_override` | "" | Elle haftalık set seçimi |
| `store_sale_active` | false | İndirim afişi |
İstemci her zaman **yerel varsayılanlarla** çalışabilir (offline).

## Maliyet tahmini (100 bin aylık aktif kullanıcı)
- Firestore: ~3M okuma/gün (leaderboard üst 100 önbellekli, 5 dk) → Blaze planında aylık ~$40–80
- Functions: ~500k çağrı/gün → aylık ~$20–40
- Leaderboard üst 100, CDN benzeri davranış için `leaderboards/{b}/cache/top100` dokümanına her 5 dakikada bir yazılır.

## İzleme
- Crashlytics (13+ ve anonim; çocuk profillerinde de çökme raporu **kişisel veri olmadan** açıktır, bkz. `10-cocuk-guvenligi-gizlilik.md`).
- Functions logları + alarm: `submitScore` red oranı > %5 olduğunda e-posta.
