# 11 · Monetizasyon

## Model: "Dene, beğen, bir kez öde"
Oyun ücretsiz indirilir. İlk 2 ada (30 seviye) ve aile modu herkese açıktır. v2 tasarımı "ilk ada ve ikinci adanın bir kısmı" önerir; kapsam pazar araştırmasıyla netleşene kadar 2 ada korunur. Günlük bulmaca ve düello online açıldığında herkese ücretsizdir. Kalan içerik **tek seferlik** satın alma ile açılır. Abonelik, enerji, can, reklam yok.

## Ürünler
| Ürün ID | Tip | Fiyat (öneri) | İçerik |
|---|---|---|---|
| `lumo.all_islands` | Non-consumable | $4.99 / ₺149 | Ada 3–7, Usta Adaları, final |
| `lumo.costume_pack_1` | Non-consumable | $1.99 / ₺59 | 4 kostüm (Korsan, Astronot, Aşçı, Sihirbaz) |
| `lumo.costume_pack_2` | Non-consumable | $1.99 / ₺59 | 4 kostüm (Dinozor, Arı, Kar Tanesi, Şövalye) |
| `lumo.supporter` | Non-consumable | $9.99 / ₺299 | Hepsi + "Fener Dostu" rozeti + özel altın Lumo kostümü |

- **v2 (mağaza yokken):** `store_enabled` Remote Config anahtarı varsayılan olarak `false`; bu durumda "Tüm Adalar" kilidi
  uygulanmaz ve Ada 3–7 herkese açıktır. Satın alınamayan bir kilit oyunu 2. adada bitirirdi. Mağaza gelince anahtar
  açılır, kilit geri gelir (o zamana kadar ilerleyenlerin açtığı adaların ne olacağı mağaza paketinde karara bağlanır).
- Kostümlerin 4'ü kristal tozuyla da açılabilir (para ödemeden ulaşılabilir yol her zaman var): Kaptan Şapkası 100,
  Çiçek Tacı 200, Kırmızı Atkı 300, Kristal Taç 400 (`Lumo.Core.Wardrobe`). v2'de mağaza kapalı olduğu için kostüm
  ekranı yalnız bunları ve sahip olunanları gösterir; satın alınamayan paket kostümleri gösterilmez.
- Kristal tozunun ikinci harcama yeri "Lumo'nun Kıyısı" süsleridir (40–200); toz hiçbir zaman parayla satılmaz. Her
  harcama onay sorar (çocuğun yanlış dokunuşu kavanozu boşaltmasın).
- Fiyatlar ülke bazlı App Store / Play fiyat kademeleriyle yerelleştirilir.
- **Aile Paylaşımı** (iOS) ve Play Family Library açık.

## Etik kurallar (pazarlık konusu değil)
1. Satın alma ekranı oyuncunun kendisi açmadıkça **gösterilmez**. Tek istisna: Ada 2 bitince bir kez, kapatılabilir bilgilendirme.
2. 13 yaş altında her satın alma ebeveyn kapısı arkasında.
3. Kristal tozu satılmaz. Rastgele ödül / loot box yok.
4. Geri sayım, "sınırlı süre", "arkadaşların aldı" mesajları yok.
5. Ödeme yapan oyuncu leaderboard'da avantaj kazanmaz (ipucu kullanımı skoru etkilemez, ama Usta modunda ipucu kullanılan seviye leaderboard'a "💡" işaretiyle düşer).

## Gelir tahmini (kaba)
| Senaryo | İndirme (1. yıl) | Dönüşüm | Ort. gelir/ödeyen | Net (mağaza payı %15 sonrası) |
|---|---|---|---|---|
| Kötümser | 50k | %2.5 | $5.5 | ~$5.8k |
| Gerçekçi | 200k | %4 | $6 | ~$40k |
| İyimser | 1M | %5 | $6.5 | ~$275k |
Küçük geliştirici programları (Apple Small Business, Google ilk $1M için %15) varsayılmıştır.

## Gelecek seçenekler (lansmandan sonra değerlendirilir)
- Yeni ada paketleri (DLC, $2.99).
- **Rewarded reklam sadece 13+ için ve sadece ek ipucu karşılığı**: varsayılan kapalı, A/B ile değerlendirilir; Families politikası nedeniyle çocuk profillerinde asla açılmaz.
- Okullar/kurumlar için eğitim lisansı (renk teorisi, mantık).

## Teknik
- Unity IAP; makbuzlar `verifyPurchase` Function'ı ile sunucuda doğrulanır ve `players/{uid}/entitlements` yazılır.
- Offline: satın alınan ürünler yerel kayıtta da tutulur; doğrulama bağlantı gelince yapılır. Doğrulanamayan hak 7 gün tolere edilir (ağı olmayan aile tatili senaryosu).
- "Satın alımları geri yükle" butonu Ayarlar'da (Apple zorunluluğu).
