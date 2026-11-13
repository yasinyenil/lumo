# v3 · 00 · Özet ve Yön Değişikliği

**Durum:** Plan (onay bekliyor) · **Tarih:** 2026-11-11 · **Dal önerisi:** `feat/v3-kesif`

v3, Lumo'yu ızgara bulmaca oyunundan **yürüyerek keşfedilen bir ışık macerasına** çevirir. Oyuncu Lumo'yu adalarda
yürütür ve koşturur, fenerinin ışığıyla gizli izleri bulur, ipuçlarını takip ederek doğru yolu seçer, bulmaca çözer ve
topladığı şeyleri atölyede birleştirip yeni şeyler yapar (dev meyve suyu, güneşte pişen pasta, yumuşak fener).

Bu klasör v3'ün tek kaynağıdır. `docs/01`–`14` v2'yi anlatır; çelişki olursa **v3 geçerlidir**. Her faz bittiğinde
ilgili eski doküman v3'e göre güncellenir ([05](05-yol-haritasi.md)).

| # | Doküman | İçerik |
|---|---|---|
| 01 | [Oyun Tasarımı](01-oyun-tasarimi.md) | Döngü, kontroller, fener, ipuçları, bulmacalar, atölye, ada yapısı |
| 02 | [Hikaye](02-hikaye.md) | Logline, üç perde, karakter yayları, ada ada olay örgüsü, ipucu zinciri |
| 03 | [UI/UX](03-ui-ux.md) | Tasarım sistemi, HUD, Defter, atölye ekranı, erişilebilirlik |
| 04 | [Teknik Plan](04-teknik-plan.md) | Assembly'ler, veri şemaları, araçlar, performans, kayıt göçü |
| 05 | [Yol Haritası](05-yol-haritasi.md) | Fazlar, paketler, kabul kriterleri, riskler |

## Tek cümle
Küçük bir ışık ruhu, sisle kaplı yedi adayı yürüyerek dolaşır; ışığıyla saklı izleri bulur, adalıların dertlerini
birlikte bir şeyler yaparak çözer ve sonunda ışıkla karanlığı bir araya getirip alacakaranlığı kurar.

## Tasarım sütunları
1. **Işık tek fiildir.** Yürümek dışında her şey fenerle yapılır: aydınlat, yansıt, böl, renklendir, ısıt, kıs.
2. **İpucu okunur, tahmin edilmez.** Her doğru yol en az iki farklı türde ipucuyla işaretlidir; körlemesine dolaşmak yok.
3. **Bir araya gelen şeyler yeni bir şey olur.** Atölye mini oyunları da final de aynı fikri anlatır.
4. **Kaybetmek yok.** Düşman, can, süre baskısı, başarısız ekranı yok. Yanlış deneme komik ya da öğreticidir.
5. **Beş dakikada bir küçük zafer.** Kısa oturum mobilde korunur; her 3–5 dakikada bir şey açılır, yanar ya da pişer.

## Ne değişiyor, ne kalıyor
| Alan | v2 | v3 |
|---|---|---|
| Ana oynanış | Haritadan seviye seç, ızgara bulmaca çöz | Adada yürü, iz sür, bulmaca çöz, birleştir |
| Lumo | Sabit ışık kaynağı | Yürüyen, koşan, fener taşıyan karakter |
| Izgara bulmacalar (140) | Oyunun kendisi | **Fener Odaları**: adalara yerleşmiş odalar; 35'i hikâyede zorunlu, gerisi isteğe bağlı |
| Harita ekranı | Seviye seçimi | Bay Kabuk'un sırtında adalar arası yolculuk; ada içinde harita Defter'de |
| Hikâye | Bulmaca aralarında sahneler | Dünyada yaşanır; ipuçları hikâyenin kendisidir |
| Arayüz | Kâğıt kartlar, seviye HUD'u | Yeni tasarım sistemi, sade HUD, Defter, atölye |
| `Lumo.Core` ışın kuralları | — | **Değişmez** (par, çözücü, sim-parity, sunucu aynı) |
| Çocuk güvenliği, offline-first, TR + EN | — | **Değişmez** |

Karar günlüğündeki "Açık dünya yürüyüşü yok" (2026-10-28) kararı bu planla **geri alınır**. Tam açık dünya değil:
her ada, kapıları ipuçlarıyla açılan 3–4 bölgeden oluşan sınırlı bir alandır.

## Sayılarla v3
- 7 ada × (3–4 bölge, 5 zorunlu + 10 isteğe bağlı Fener Odası, 1 atölye tarifi, 1 ada oyunu, ~6 görev)
- Hikâye süresi: ada başına 30–40 dk, toplam **4–5 saat**; her şeyi toplamak 10+ saat
- 7 ana tarif + 14 yan tarif, 60+ toplanabilir, 35 Usta odası final sonrası

## Açık kararlar (kullanıcı onayı)
| # | Soru | Öneri |
|---|---|---|
| 1 | Oyunun adı kalsın mı? | Kalsın: "Lumo ve Kayıp Alacakaranlık" |
| 2 | Koşma düğmesi mi, otomatik mi? | Otomatik (çubuğu sonuna itince koşar) + ayarlarda "dokun-yürü" |
| 3 | v2'nin 105 hikâye seviyesinden kaçı zorunlu? | 35 (ada başına 5); kalanlar isteğe bağlı oda |
| 4 | Önce hangi dilim? | Kırmızı Mercan gri kutu prototipi (Faz V3-1) |
