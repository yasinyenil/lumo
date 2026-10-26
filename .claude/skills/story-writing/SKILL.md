---
name: story-writing
description: Lumo'nun hikayesi için diyalog, sahne, sinematik tarifi, yan karakter veya seviye içi geri bildirim metni yazarken kullan. Karakter seslerini, yaşa uygunluk kurallarını ve loc anahtarı formatını uygular. "Ada 4 diyaloglarını yaz", "Sisli sahnesi", "Bay Kabuk esprisi" gibi isteklerde tetiklenir.
---

# Hikaye ve Diyalog Yazımı

## Önce oku
- `docs/02-hikaye.md`: dünya, karakterler, olay örgüsü, temalar
- `docs/03-diyalog-senaryosu.md`: ses tonu kuralları, karakter sesleri, Ada 1 tam örnek, sahne iskeleti

## Kurallar
- Baloncuk başına en fazla 2 satır, satır başına ~40 karakter (TR). EN çeviri de aynı sınırda kalmalı.
- Her satırın yanında duygu ikonu; nesneden bahsediliyorsa nesne ikonu.
- **Lumo konuşmaz:** sadece `[SES: ...]` ve `[ANİM: ...]` notları.
- Yasak kelimeler: ölüm, öldürmek, yok etmek, canavar, aptal, korkunç. Sisli asla "kötü" diye anılmaz.
- Her ada sahnesi kalıbı: ARRIVE → MECH → MID → OUTRO (`docs/03` tablosu). Ana hikaye vuruşlarını değiştirme; değiştirmek gerekirse önce kullanıcıya sor ve `docs/02` ile karar günlüğünü güncelle.
- Mizah: Bay Kabuk yavaşlık/yaş, Nine Tüla atasözü, yan karakterler tek kelimelik ses espirisi.
- Mekanik öğreten satır, oyuncunun **yapacağı eylemi** söyler ("Aynaya dokun, çevir").

## Prosedür
1. Sahnenin amacını ve tetikleyen seviyeyi belirle.
2. Tabloyu `| Anahtar | Konuşan | Metin (TR) | Metin (EN) |` formatında yaz. Anahtar: `DLG_<AA>_<SAHNE>_<NN>`.
3. Sesli oku testi: 7 yaşındaki biri anlar mı? Tek satırda tek fikir mi?
4. `docs/03-diyalog-senaryosu.md`'ye ekle; metinleri string tablosuna eklemek için `localization` skill'ini uygula.
5. Sinematikse `docs/02` sinematik listesine kod, süre ve içeriği ekle.

## Kontrol listesi
- [ ] Karakter sesleri tutarlı
- [ ] Satır uzunluğu sınırları içinde (TR ve EN)
- [ ] Yasak kelime yok
- [ ] Hikaye vuruşlarıyla uyumlu
- [ ] Loc anahtarları benzersiz
