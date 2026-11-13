# v3 · 03 · UI/UX

Hedef: mağazadaki üst düzey aile oyunlarıyla aynı rafta duran, sade ve tutarlı bir arayüz. Dünya öndedir; arayüz
gerektiğinde gelir, işini yapar, çekilir.

## İlkeler
1. **Dünya önce.** Yürürken ekranın en az %85'i boş. HUD öğeleri 3 sn kullanılmayınca %40 saydamlığa iner.
2. **Tek sistem.** Her renk, boşluk, yarıçap, süre bir belirteçtir (`Tokens.uss`). Satır içi stil yok.
3. **Resim önce, yazı sonra.** Her eylem ikonla anlaşılır; yazı pekiştirir. Okumayan çocuk oynayabilir.
4. **Bir ekranda bir birincil eylem.** Tek dolu düğme; gerisi ikincil.
5. **Her dokunuş cevap alır.** 100 ms içinde görsel + (açıksa) haptik + ses.

## Tasarım sistemi: "Alacakaranlık"
v2'nin kâğıt sıcaklığı korunur, ama kartlar incelir, gölgeler yumuşar, ikonlar tek bir aileden gelir.

### Renk belirteçleri
| Belirteç | Açık (gündüz) | Koyu (mağara, gece) | Kullanım |
|---|---|---|---|
| `--surface` | `#FFF8EA` | `#1F2440` | Kart zemini |
| `--surface-2` | `#F4E7CC` | `#2B3158` | İç kart, yuva |
| `--ink` | `#3E2A1C` | `#F3EEE2` | Yazı |
| `--ink-soft` | `#8A6F55` | `#A9AECB` | İkincil yazı |
| `--accent` | `#F29C38` | `#FFC46B` | Birincil eylem, ışık |
| `--dusk` | `#6C5CE7` | `#9B8CFF` | Alacakaranlık, Sisli, ipucu |
| `--ok` / `--warn` | `#3DB39E` / `#F0705F` | aynı | Tamam / dikkat (hata rengi yok) |

Tema, bulunulan bölgeye göre açık ↔ koyu arasında 400 ms'de geçer. Ada renkleri v2'deki gibi vurgu olarak kalır.
Kontrast: yazı ≥ 4.5:1, ikon ≥ 3:1 (dünyanın üzerinde ikonların arkasında koyu yumuşak disk).

### Yazı
Baloo 2 (TR tam). Ölçek (1920×1080 panel): 28 etiket · 34 gövde · 44 başlık · 64 ekran başlığı · 120 logo.
En çok iki ağırlık (Medium, Bold). Satır ≤ 42 karakter. Metin boyutu ayarı ölçeği ×1 / ×1,15 / ×1,35 çarpar.

### Ölçü
8 birimlik ızgara; boşluklar 8/16/24/32/48. Yarıçap 16 (çip), 28 (kart), tam (düğme). Dokunma hedefi ≥ 112 birim
(≈ 56 dp). Güvenli alan (çentik, ana ekran çizgisi) her ekranda uygulanır; tablet için en-boy 4:3 düzeni ayrı.

### Bileşenler
`Button` (birincil / ikincil / ikon) · `Chip` (sayaç) · `Card` · `Sheet` (yandan ya da alttan gelen panel) ·
`Toast` · `Bubble` (konuşma) · `Slot` (malzeme yuvası) · `Tabs` · `Toggle` · `Segmented` · `Progress` ·
`Marker` (dünyadaki işaret). Her bileşenin durumları: normal, basılı, pasif, odak (gamepad / ekran okuyucu).
Bileşenler UXML + USS; bir **galeri sahnesi** hepsini yan yana gösterir (görsel regresyon için ekran görüntüsü).

### İkonlar
Tek set: 2,5 birim yuvarlak uçlu çizgi + tek dolgu, 96×96 ızgara. ~60 ikon (eylemler, malzemeler, ipucu türleri).
`Painter2D` ile çizilir (v2 altyapısı) ya da sanatçıdan SVG → atlas; ikisi aynı adları kullanır.

### Hareket
| Belirteç | Süre | Eğri | Nerede |
|---|---|---|---|
| `--t-fast` | 120 ms | ease-out | Basma, çip |
| `--t-base` | 240 ms | ease-out-back | Kart, panel girişi |
| `--t-slow` | 480 ms | ease-in-out | Ekran geçişi, tema |

Ödül anları (tarif bitti, fener yandı) 1,2 sn'lik koreografidir: kamera + parçacık + ses + başlık. "Efektleri azalt"
açıkken hepsi 120 ms'lik yumuşak geçişe iner.

## HUD (yürürken)
```
┌──────────────────────────────────────────────────────────────┐
│ [⏸]  ● Görev: Portakalı bul                    [🎒 3] [📖 •] │
│                                                              │
│                                                              │
│                         (dünya)                              │
│                                                              │
│  ( çubuk )                                        [ bağlam ] │
│   yüzen                                        [ IŞIK ]      │
└──────────────────────────────────────────────────────────────┘
```
- **Görev çipi** (sol üst): tek satır, ikon + 3–4 kelime. Dokununca Defter'in o sayfası açılır.
- **Çanta** ve **Defter** (sağ üst): yeni bir şey gelince nokta ve küçük sıçrama.
- **Işık düğmesi:** en büyük öğe (176 birim). Açıkken parlar; basılı tutunca etrafında nişan halkası. Ada 4+ renk,
  Ada 6+ kısma kademesi halkadan seçilir (basılı tut, kaydır).
- **Bağlam düğmesi:** yalnız etkileşim varken görünür, ikon eyleme göre değişir. Dünyadaki nesnenin üstünde de aynı
  ikonlu `Marker` belirir.
- Çubuk görünmezdir; parmak sol yarıya değince altında belirir.
- Dokun-yürü modunda çubuk ve bağlam düğmesi yoktur; yalnız Işık, Çanta, Defter kalır.

## Ekranlar
| Ekran | İçerik |
|---|---|
| **Başlık** | Canlı sahne (Lumo kıyıda yürür), logo, **Devam et** (birincil), Oyuncular, Ayarlar |
| **Oyuncular** | 4 profil kartı: kostümlü Lumo, ada ilerlemesi, oyun süresi |
| **Defter** (4 sekme) | **Görevler** · **İz panosu** (resimli ipuçları, aralarında ip) · **Tarifler** · **Harita** (adanın çizimi, bölgeler, eksik oda ve toplanabilir sayıları) |
| **Çanta** | Resimli ızgara, adet rozetleri; malzemeye dokununca hangi tarife girdiği |
| **Atölye** | Solda tarif kartı, ortada tezgâh (yuvalar + kap), altta çanta şeridi; adım ilerledikçe tek büyük hareket ipucu |
| **Diyalog** | Altta ince kart, solda canlı portre (3D karakter, duygu mimiği), ad, metin, devam; **Geç** sağ üstte |
| **Fener Odası** | v2 seviye HUD'u, yeni bileşenlerle (araç çubuğu, hamle / par, ipucu) |
| **Ödül** | Tam ekran değil: dünyada kutlama + ortada başlık şeridi + kazanılanlar çipleri |
| **Yolculuk** | Bay Kabuk'un sırtında takımada; açık adalara git, her adanın tamamlanma yüzdesi |
| **Duraklat** | Devam, Defter, Ayarlar, Başlığa dön |
| **Ayarlar** | Dil, mod, kontrol (çubuk / dokun-yürü), metin boyutu, renk görüşü, efektleri azalt, ses, titreşim; ebeveyn bölümü kapı arkasında |

## İlk 5 dakika (onboarding)
Yazısız öğretim: 1) hayalet parmak çubuğu gösterir, Lumo yürür; 2) karanlık geçitte Işık düğmesi nabız atar;
3) ışıkta izler parlar, Defter'e düşer; 4) ilk ayna, ilk bağlam düğmesi; 5) ilk Fener Odası (01-01).
Her adım oyuncu yapınca geçer; öğretici penceresi yoktur.

## Erişilebilirlik
`docs/08` tablosu geçerli; v3 ekleri:
| Konu | Çözüm |
|---|---|
| Tek el / motor | Dokun-yürü; basılı tutma gerektiren her eylemin dokun-aç-kapa eşi |
| Yön bulma | Defter oku, isteğe bağlı sürekli "sıradaki iz" pusulası |
| Karanlık bölgeler | Lumo'nun parıltısı asgari görüşü garanti eder; "yüksek görünürlük" ayarı izleri kalın çizer |
| Renk | Renkli ışık ve çiçekler v2 sembollerini taşır (● ▲ ■ ◆ ✚ ★) |
| Kamera hareketi | "Efektleri azalt" kamera sallantısını ve hızlı geçişleri kapatır |
| Ekran okuyucu | Bütün menüler etiketli; bağlam düğmesi eylemi ve nesneyi okur |

## Çocuk güvenliği (arayüzde)
Serbest metin alanı yok; profil adı üretilmiş listeden. Mağaza, hesap, dış bağlantı ebeveyn kapısı arkasında.
Kristal tozu harcayan düğme önce onay sorar. 13 yaş altında analitik olayı gönderilmez.

## Kabul ölçütleri
- Galeri sahnesindeki her bileşen 3 metin boyutunda ve 2 temada taşmadan görünür (TR ve EN).
- 6 yaşındaki bir çocuk ilk 5 dakikayı yardımsız geçer (playtest).
- Yürürken HUD ekranın %15'inden azını kaplar; hiçbir ekranda birden çok birincil düğme yoktur.
