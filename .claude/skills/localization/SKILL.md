---
name: localization
description: Lumo'da kullanıcıya görünen bir metin eklerken, değiştirirken, çeviri yaparken, yeni dil eklerken veya eksik/yetim loc anahtarı kontrolü yaparken kullan. Unity Localization string tablolarını ve anahtar adlandırma kurallarını uygular.
---

# Lokalizasyon

## Yapı
- Tablolar düz metin: `unity/Assets/Localization/Tables/<Tablo>.txt`, satır başına bir anahtar, sekmeyle ayrılmış `anahtar, tr, en` (Dialogue'da `anahtar, konuşan anahtarı, tr, en`). Unity Localization paketi kullanılmıyor (karar günlüğü, 2026-10-28).
  - `UI` (menüler, butonlar, konuşan adları, takma ad kelimeleri), `Dialogue` (DLG_*, TUT_*), sonra `Levels` (LVL_*), `Feedback` (FB_*), `Store`
- C#'ta `LocTable.Get("UI_...")` ya da `Get(key, ("moves", n))`. Tablo eklenince `Lumo → Game → Create Game Scene` yeniden çalıştırılır.
- `docs/03` diyalog tabloları ile `Dialogue.txt` aynı kalmalı; `LocTableTests.DocsAndDialogueTableAgree` denetler.
- Diller: `tr` (kaynak), `en`. Yeni dil eklemek kullanıcı kararıdır.

## Anahtar formatı
| Önek | Örnek | Tablo |
|---|---|---|
| `UI_<EKRAN>_<ÖĞE>` | `UI_RESULT_NEXT` | UI |
| `DLG_<AA>_<SAHNE>_<NN>` | `DLG_04_MID_02` | Dialogue |
| `TUT_<AA>_<NN>` | `TUT_03_01` | Dialogue |
| `LVL_<AA>_<SS>_TITLE` | `LVL_01_03_TITLE` | Levels |
| `FB_<TÜR>_<NN>` | `FB_WIN_04` | Feedback |
| `NAME_ADJ_<NN>` / `NAME_ANIMAL_<NN>` | Takma ad kelime listesi | UI |

Anahtarlar BÜYÜK_HARF, ASCII, Türkçe karakter içermez.

## Prosedür
1. Kodda sabit metin bulursan anahtara çevir; C#'ta `LocalizedString` veya `LocalizationSettings.StringDatabase` üzerinden eriş.
2. Her yeni anahtar için **TR ve EN birlikte** gir. Çeviri birebir değil, aynı tonda ve aynı uzunluk sınırında olmalı.
3. Yer tutucular: adlandırılmış (`{moves}`, `{rank}`), iki dilde aynı küme (test denetler).
4. Çoğullar: şimdilik çoğul gerektirmeyen kalıp kullan ("{moves} hamle" / "Moves {moves}").
5. Takma ad kelime listesine eklenen her kelime, diğer listedeki tüm kelimelerle birleşince istenmeyen bir anlam oluşturmamalı. Bunu kontrol et ve not düş (`docs/10`).

## Eksik anahtar kontrolü
- `dotnet test tools/core-tests` (`LocTableTests`): her anahtarda TR + EN dolu, yer tutucular eşit, koddaki her `"UI_..."`/`"NAME_..."` tabloda var, her hikaye tetikleyicisinin sahnesi var.

## Kontrol listesi
- [ ] TR + EN dolu
- [ ] Metin, en küçük desteklenen ekranda ve "Çok büyük" metin boyutunda taşmıyor
- [ ] Yer tutucular iki dilde de aynı
