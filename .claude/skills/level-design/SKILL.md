---
name: level-design
description: Lumo için yeni bulmaca seviyesi tasarlarken, mevcut seviyeyi değiştirirken veya docs/05 seviye tablosunu doldururken kullan. Seviye JSON'u üretir, kurallara uyar, çözücüyle par değerini doğrular. "Seviye yap", "Ada 3 seviyeleri", "01-07'yi zorlaştır", "usta seviyesi" gibi isteklerde tetiklenir.
---

# Seviye Tasarımı

## Önce oku
- `docs/05-seviye-tasarimi.md`: şema, tasarım kuralları, zorluk eğrisi, seviye tablosu
- `docs/04-oyun-tasarimi-gdd.md`: parça davranışları (özellikle yeni mekanik)

## Prosedür
1. **Konumu belirle:** Ada ve seviye numarası → hedef par aralığı (`docs/05` "Zorluk eğrisi" tablosu) ve adanın mekaniği.
2. **Fikri tek cümleyle yaz.** Yazamıyorsan seviye hazır değildir. Fikir, tablodaki komşu seviyelerle tekrar etmemeli.
3. **Kurgula:**
   - Yeni mekaniğin 1. seviyesi = tek parça, 2. = iki parça, 3. = önceki mekanikle birleşim.
   - En fazla 12 hareketli parça; ızgara 5×7 ile 8×11 arası.
   - Renkler her zaman sembolle ayırt edilebilir olmalı; sadece kırmızı/yeşil ayrımına dayanan bulmaca yapma.
   - Koordinat (0,0) sol alttır; `y` yukarı artar.
4. **Elle izle:** Işını kaynaktan adım adım takip et, başlangıç durumunun **çözülmemiş** olduğunu ve hedef çözümü doğrula. Bunu JSON'un yanına kısa bir "çözüm yolu" notuyla yaz (PR açıklamasına).
5. **JSON'u yaz:** `unity/Assets/Levels/<AA>/<AA>-<SS>.json`. `"par": -1` yaz (doğrulayıcı dolduracak); `version` yeni seviyede 1, mevcut seviye değişiyorsa +1.
6. **Doğrula ve par'ı yaz** (Unity gerekmez):
   ```bash
   dotnet run --project tools/level-validator -- --write
   dotnet test tools/core-tests
   ```
   Tablo sütunları: `par` = çözücünün minimum hamlesi, `optimal` = par hamlede ulaşılan farklı çözüm sayısı (1'den büyükse seviye gevşek olabilir), `explored` = taranan durum sayısı. Hata varsa (zaten çözülmüş başlangıç, çözülemez, par uyuşmazlığı, id/ada uyuşmazlığı) düzeltmeden bitirme. Par hedef aralığın dışındaysa seviyeyi değiştir, aralığı değil.
7. **Tabloyu güncelle:** `docs/05-seviye-tasarimi.md` seviye tablosuna ID, fikir, mekanik, par.
8. Hikaye sahnesi tetiklenecekse `storyTrigger` ekle ve `story-writing` skill'ine devret.

## Kontrol listesi
- [ ] Başlangıç durumu çözülmüş değil
- [ ] Par adanın hedef aralığında
- [ ] Henüz uygulanmamış parça tipi kullanılmadı (`LevelJson` "not implemented yet" der; önce `unity-feature` ile mekaniği ekle)
- [ ] Alternatif çözüm sayısı makul (çok fazlaysa seviye fazla kolay)
- [ ] Keşif modunda da eğlenceli (çocuk için tuzak hamle cezalandırıcı değil)
- [ ] `titleKey` için TR + EN metin (`localization` skill'i)
- [ ] Seviye tablosu güncel

## Örnek
`docs/05-seviye-tasarimi.md` içindeki `01-03` örneği: iki ayna başta `\`, ışın duvara gider; ikisi `/` yapılınca fenere ulaşır, par 2.
