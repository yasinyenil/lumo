---
name: localization
description: Lumo'da kullanıcıya görünen bir metin eklerken, değiştirirken, çeviri yaparken, yeni dil eklerken veya eksik/yetim loc anahtarı kontrolü yaparken kullan. Unity Localization string tablolarını ve anahtar adlandırma kurallarını uygular.
---

# Lokalizasyon

## Yapı
- Unity Localization paketi, string tabloları: `unity/Assets/Localization/Tables/`
  - `UI` (menüler, butonlar), `Dialogue` (DLG_*, TUT_*), `Levels` (LVL_*), `Feedback` (FB_*), `Store` (mağaza, store sayfası)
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
3. Yer tutucular: `{0}` yerine adlandırılmış Smart String (`{moves}`, `{rank}`).
4. Çoğullar: Smart String plural formatı (`{moves:plural:1 hamle|{} hamle}`; EN: `move|moves`).
5. Takma ad kelime listesine eklenen her kelime, diğer listedeki tüm kelimelerle birleşince istenmeyen bir anlam oluşturmamalı. Bunu kontrol et ve not düş (`docs/10`).

## Eksik anahtar kontrolü
- Editor menüsü `Lumo/Localization/Report Missing` (Faz 2'de yazılacak araç): kodda kullanılan ama tabloda olmayan, ya da bir dilde boş kalan anahtarları listeler.
- Araç yoksa: `grep -rhoE '"(UI|DLG|TUT|LVL|FB)_[A-Z0-9_]+"' unity/Assets/_Project` ile kullanılan anahtarları çıkar, tablolarla karşılaştır.

## Kontrol listesi
- [ ] TR + EN dolu
- [ ] Metin, en küçük desteklenen ekranda ve "Çok büyük" metin boyutunda taşmıyor
- [ ] Yer tutucular iki dilde de aynı
