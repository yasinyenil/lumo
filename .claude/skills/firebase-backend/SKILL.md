---
name: firebase-backend
description: Lumo'nun Firebase tarafında Cloud Function eklerken/değiştirirken, Firestore veri modelini veya Security Rules'u değiştirirken, Remote Config anahtarı eklerken, leaderboard/anti-cheat/düello/günlük bulmaca mantığı üzerinde çalışırken ya da deploy hazırlarken kullan.
---

# Firebase Backend

## Önce oku
- `docs/07-online-backend.md`: veri modeli, fonksiyon listesi, `submitScore` doğrulama adımları, Rules özeti
- `docs/10-cocuk-guvenligi-gizlilik.md`: hangi verinin tutulabileceği

## Değişmez kurallar
- Leaderboard, defter (`ledger`), `entitlements`, `daily`, `duels` **sadece Functions** tarafından yazılır; Rules'ta `allow write: if false`.
- Her callable: Auth zorunlu, App Check zorunlu, girdi `zod` şemasıyla doğrulanır, oyuncu başına hız sınırı.
- Yeni alan kişisel veri içeriyorsa (ad, e-posta, konum, serbest metin) **ekleme**, kullanıcıya sor.
- `deleteAccount` yeni eklenen her oyuncu koleksiyonunu da silmeli; yeni koleksiyon eklersen bu fonksiyonu ve testini güncelle.

## Prosedür: yeni Function
1. `functions/src/<ad>.ts`, `functions/src/index.ts`'ten export.
2. Test: `functions/test/<ad>.test.ts`, emulator'e karşı. Kabul + her red senaryosu.
3. Gerekirse Firestore index'i `firebase/firestore.indexes.json`.
4. Unity tarafında karşılığı: `Lumo.Services.Firebase` + Offline davranışı (`unity-feature` skill'i).
5. `docs/07` fonksiyon tablosunu güncelle.

## Prosedür: Rules değişikliği
1. `firebase/firestore.rules` düzenle.
2. `functions/test/rules/*.test.ts` içinde hem izin verilen hem reddedilen durumlar için test.
3. `firebase emulators:exec --project lumo-dev "npm --prefix functions test"`

## Simülasyon portu
`functions/src/sim/` ışın simülasyonu C# `Lumo.Core` ile birebir aynı davranmalı. Core değiştiyse burayı da değiştir ve `npm --prefix tools/sim-parity test` çalıştır. Ayrışma = leaderboard'da haksız red.

## Deploy
- **Yerelden prod deploy yapılmaz.** dev projesine deploy da kullanıcı onayı ister:
  ```bash
  firebase deploy --project lumo-dev --only functions,firestore:rules
  ```
- staging/prod deploy'u CI `staging`/`production` ortamlarından yapılır (bkz. `docs/14`).
- Remote Config değişiklikleri `firebase/remoteconfig.template.json`'da tutulur; konsoldan elle değişiklik yapılırsa şablona geri yazılır.

## Kontrol listesi
- [ ] Emulator testleri yeşil (çalıştırılamadıysa açıkça belirt)
- [ ] Rules testleri hem izin hem ret içeriyor
- [ ] Maliyet etkisi düşünüldü (okuma sayısı, önbellek)
- [ ] `docs/07` güncel
