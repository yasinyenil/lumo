# 04 · Oyun Tasarım Dokümanı (GDD)

## Çekirdek döngü
```
Harita → Seviye seç → Bulmacayı çöz → Yıldız + kristal tozu kazan → Yeni seviye / sahne açılır → Harita
                                      ↘ (online) skor leaderboard'a gider
```
Meta döngü: Ada bitir → kristal parçası → yeni ada + yeni mekanik → kostüm / rozet.

## Oyun alanı
- **Izgara:** Seviyeye göre 5×7 ile 8×11 hücre arası (dikey telefon ekranı). Hücre en az 56 dp (çocuk parmakları için).
- **Işın:** Kaynaktan dört ana yönde (↑→↓←) hücre hücre ilerler. Çapraz yön yok, bu sayede okunabilirlik korunur.
- **Çözüm koşulu:** Tüm hedef fenerler **aynı anda** doğru renkte ışık alıyorsa seviye biter.
- Simülasyon her hamleden sonra anında yeniden hesaplanır; ışın canlı görünür (deneme-yanılma teşvik edilir).

## Parçalar ve mekanikler
| Parça | Ada | Davranış | Oyuncu etkileşimi |
|---|---|---|---|
| Kaynak (Lumo) | 1 | Beyaz ışın yayar, yönü sabit veya dönebilir. Gelen ışını durdurur | Dönebilen kaynak: dokun → saat yönünde 90° |
| Fener (hedef) | 1 | Belirtilen rengi bekler (beyaz = herhangi). Işın fenerin içinden geçip devam eder | — |
| Duvar / kaya | 1 | Işını durdurur | — |
| Ayna `/` `\` | 1 | Işını 90° yansıtır | Dokun → 90° döner (iki durum) |
| Döner ayna | 2 | Çalışırken oyuncunun **her hamlesinde** kendiliğinden 90° döner (`/` ↔ `\`). Sabit (`fixed`) döner ayna hiç durmaz | Dokun → durdur/başlat (çalıştırınca hemen bir kez döner) |
| Prizma (bölücü) | 3 | T biçimli: sapın ucundan giren ışın çubuğun iki ucundan çıkar (iki yana böler). Diğer yönlerden gelen ışık engellenir. Her kol kendi sis sayacını taşır | Dokun → saat yönünde 90° döner (4 durum) |
| Renk camı | 4 | İçinden geçen ışın camın rengini alır (K, S, M temel). Sabit cam taşınamaz | Sürükle-bırak ile boş bir hücreye taşınır (1 hamle); seviyede **kaide** varsa sadece kaidelere. Gri kutuda: dokun → seç, boş hücreye dokun → bırak |
| Renk birleşimi | 4 | Bir fenere ulaşan ışınların renkleri birleşir: K+S=Turuncu, S+M=Yeşil, K+M=Mor, hepsi=Beyaz. Renkli fener tam kendi rengini ister (beyaz ışık kırmızı feneri yakmaz); beyaz fener her ışıkla yanar | — |
| Kaide | 4 | Işın üzerinden geçer; camın bırakılabileceği yer. Büyük seviyelerde bırakma hedeflerini gösterir | — |
| Buz bloğu | 5 | Kaydırılınca kenara ya da başka bir parçaya çarpana kadar gider. İçinde donmuş bir ayna (`/` ya da `\`) varsa ışını yansıtır; düz buz ışığı durdurur | Kaydır (4 yön, 1 hamle). Gri kutuda: buza dokun → seç, gitmesini istediğin yöndeki bir hücreye dokun |
| Portal çifti | 6 | Işın bir portala girip eşinden aynı yönde çıkar (iki yönde de çalışır). Varsayılan sabittir | Taşınabilir portal (beyaz çerçeveli) cam gibi sürükle-bırak ile taşınır; seviyede kaide varsa sadece kaidelere |
| Zamanlı fener | 7 | Saat her hamlede bir tik ilerler; zamanlı fener `period` tiklik döngüsünün yalnızca `window` aralığındaki tiklerinde yanmış sayılır. Seviye, bütün fenerler aynı anda yanık sayıldığında biter | Zamanlayıcı düğmesi (**bekle**): hiçbir parçayı değiştirmeden saati bir tik ilerletir, 1 hamle. Sadece zamanlı feneri olan seviyelerde vardır |
| Sis hücresi | 1 | Işın tek sis hücresinden geçebilir, girdiği 2. sis hücresinde söner (sayaç aynalardan sonra da sürer) | — |

Her ada **bir yeni mekanik** tanıtır ve önceki mekaniklerle birleştirir. İlk 3 seviye yeni mekaniği tek başına öğretir.

### Hamle tanımı
- Bir parçayı döndürmek, taşımak veya kaydırmak = **1 hamle**.
- Her hamle bir **tik**tir: önce dokunulan parça değişir, sonra çalışan bütün döner aynalar bir kez döner. Durdurulan döner ayna o tikte dönmez; yeniden çalıştırılan döner ayna aynı tikte döner. Seviye, hamle sonunda bütün fenerler yanıyorsa biter; döner aynanın o anda çalışıyor olması fark etmez.
- Zamanlı fenerler de aynı tikle ilerler; "bekle" düğmesi saati boşuna ilerletmenin tek yoludur ve o da 1 hamledir.
- Döner ayna gerçek zamanlı dönmez: zamanlama refleks değil, hamle sırası bulmacasıdır. Bu sayede par, yıldız ve leaderboard deterministik kalır. Sunumda dönüş, hamleden hemen sonra kısa bir animasyonla gösterilir.
- Geri al (undo) hamle sayısını düşürür; sınırsızdır.
- "Sıfırla" seviyeyi baştan başlatır, süre devam eder.

## Zorluk katmanları
| | Keşif modu | Usta modu |
|---|---|---|
| Varsayılan | 12 yaş altı profil | 13+ profil (değiştirilebilir) |
| Hamle sayacı | Gizli | Görünür |
| Süre | Yok | Görünür, leaderboard'a gider |
| İpucu | Sınırsız, 20 sn takılınca otomatik öneri | Seviye başı 1 ücretsiz, sonrası kristal tozu |
| Yıldız | Çözünce otomatik 3★ görünümü (ama ayrı kaydedilir) | Gerçek yıldız hesabı |
| Leaderboard | Katılmaz | Katılır |
| Usta Adaları | Kapalı | Final sonrası açık |

Mod, profil ayarlarından her zaman değiştirilebilir. Aynı cihazda birden fazla profil olabilir (Aile Modu).

## Yıldız ve puanlama (Usta modu)
- **1★** çözüldü · **2★** hamle ≤ `par + slack` · **3★** hamle ≤ `par`
- `par`: çözücünün bulduğu minimum hamle. `slack`: seviye verisinde (varsayılan `ceil(par × 0.5)`).
- **Leaderboard skoru:** önce hamle (az olan iyi), eşitlikte süre (az olan iyi). Tek sayıya kodlanır: `skor = hamle × 100000 + min(süre_ms/10, 99999)`. Küçük skor üstte yer alır.

## İpucu sistemi
1. Seviye 1: Bir sonraki doğru parçayı parlatır.
2. Seviye 2: Parçanın doğru yönünü hayalet olarak gösterir.
3. Seviye 3 (sadece Keşif): Çözümü adım adım oynatır.
İpuçları çözücüden (`Lumo.Core.Solver`) mevcut duruma göre canlı hesaplanır.

## Ekonomi
| Kaynak | Nasıl kazanılır | Nerede harcanır |
|---|---|---|
| Yıldız | Seviye | Ada kapısı açma (ör. Ada 3 için 30★) |
| Kristal tozu | Seviye (ilk çözüm 10, 3★ +5), günlük bulmaca 20, haftalık 50 | Usta modunda ek ipucu (15), kostüm (100–400) |
| Rozet | Başarımlar, haftalık meydan okuma | Profilde gösterim |

- Kristal tozu **gerçek parayla satılmaz** (pay-to-win algısını önlemek ve çocuk güvenliği için).
- Ada kapısı yıldız eşikleri cömerttir: ortalama 2★ ile hepsi açılır. Keşif modunda kapı yoktur.

## Modlar (ayrıntı)
### Hikaye
7 ada × 15 seviye = **105 seviye** + final sonrası 7 × 5 = 35 Usta seviyesi. Tamamen offline.

### Günlük Bulmaca
- Sunucu her gün 00:00 UTC'de bir seviye yayınlar (önceden tasarlanmış havuzdan veya üretici + çözücü doğrulaması ile).
- Herkese aynı bulmaca. Sonuç emoji ile paylaşılabilir: `Lumo #142 🔦 7 hamle ⭐⭐⭐`
- Offline: Son 7 günün bulmacaları önbellektedir, oynanır ama skor ancak bağlantı gelince ve o günün penceresi kapanmadan (UTC+36 saat) gönderilir.

### Haftalık Meydan Okuma
Pazartesi açılan 5 seviyelik zor bir set. Toplam skor leaderboard'a gider. Derecelere göre rozet (Altın %1, Gümüş %10, Bronz %30).

### Arkadaş Düellosu (asenkron)
- Oyuncu bir seviye seçer, 6 haneli bir **davet kodu** veya QR alır. Arkadaş kodu girer, aynı seviyeyi oynar, sonuçlar karşılaştırılır.
- Mesajlaşma yok; sadece hazır tepki emojileri (👏 😮 🔥).
- 13 yaş altı profillerde düello ebeveyn kapısı arkasındadır.

### Aile Modu
Tek cihazda 2–4 profil sırayla aynı seviyeyi oynar; en az hamle kazanır. Tamamen offline.

### Seviye Editörü (yayın sonrası)
Yerel olarak seviye kurma, çözücü "çözülebilir" onayı verince kaydetme. Paylaşım sadece 13+ ve moderasyonlu (bkz. `10-cocuk-guvenligi-gizlilik.md`).

## İlerleme ve kilitler
- Ada içinde seviyeler doğrusal açılır, ancak takılan oyuncuya **2 seviye atlama hakkı** verilir (adanın son seviyesi atlanamaz; atlanan seviye sonradan çözülürse hak geri gelir).
- Usta seviyeleri (`AA-M1..M5`) sadece Usta modunda, final (7-15) çözüldükten sonra ve her adada sırayla açılır; atlanamaz.
- Hikaye sahneleri seviye eşiğine bağlıdır (bkz. `03-diyalog-senaryosu.md`).
- İlk 2 ada ücretsiz; Ada 3–7 "Tüm Adalar" satın alımıyla açılır (bkz. `11-monetizasyon.md`). Günlük bulmaca ve düello herkese ücretsizdir.

## Başarımlar (örnek)
| Kod | Ad | Koşul |
|---|---|---|
| ACH_FIRST_LIGHT | İlk Işık | 1-1'i bitir |
| ACH_MIRROR_MASTER | Ayna Ustası | Ada 1'de 45★ |
| ACH_NO_HINT | Kendi Yolum | Bir adayı ipucusuz bitir |
| ACH_DAILY_7 | Haftanın Işığı | 7 gün üst üste günlük bulmaca |
| ACH_FRIEND | Işık Paylaşımı | İlk düelloyu tamamla |
| ACH_FINALE | Alacakaranlık | Oyunu bitir |

Başarımlar isteğe bağlı olarak Game Center / Play Games'e de yansıtılır.
