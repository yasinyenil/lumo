# 04 · Oyun Tasarım Dokümanı (GDD)

## Çekirdek döngü
```
Harita → Seviye seç → Bulmacayı çöz → Yıldız + kristal tozu kazan → Yeni seviye / sahne açılır → Harita
                                      ↘ (online) skor leaderboard'a gider
```
Meta döngü: Ada bitir → kristal parçası → yeni ada + yeni mekanik → kostüm / rozet.

## Oyun alanı
- **Ekran yatay (landscape).** Işınlar, aynalar ve hedefler aynı anda görünür (karar günlüğü 2026-10-28).
- **Izgara:** Seviyeye göre 7×5 ile 11×8 hücre arası (genişlik × yükseklik). Hücre en az 56 dp (çocuk parmakları için).
  Portre dönemindeki seviyeler çeyrek tur döndürülerek yataya alındı (`tools/landscape/rotate.py`); par'lar aynı kaldı.
- **Işın:** Kaynaktan dört ana yönde (↑→↓←) hücre hücre ilerler. Çapraz yön yok, bu sayede okunabilirlik korunur.
- **Çözüm koşulu:** Tüm hedef fenerler **aynı anda** doğru renkte ışık alıyorsa seviye biter.
- Simülasyon her hamleden sonra anında yeniden hesaplanır; ışın canlı görünür (deneme-yanılma teşvik edilir).

## Parçalar ve mekanikler
| Parça | Ada | Davranış | Oyuncu etkileşimi |
|---|---|---|---|
| Kaynak (Lumo) | 1 | Beyaz ışın yayar, yönü sabit veya dönebilir. Gelen ışını durdurur. Bir **yoğunluğu** vardır: parlak (varsayılan), yumuşak, kısık; kaynağın bütün ışınları bu yoğunluktadır | Dönebilen kaynak: dokun → saat yönünde 90°. Kısılabilen kaynak (`dimmable`, Ada 6): **Işık** düğmesi ya da (dönmeyen kaynakta) kaynağa dokunmak → parlak → yumuşak → kısık → parlak, 1 hamle |
| Fener (hedef) | 1 | Belirtilen rengi bekler (beyaz = herhangi). Işın fenerin içinden geçip devam eder | — |
| Duvar / kaya | 1 | Işını durdurur | — |
| Ayna `/` `\` | 1 | Işını 90° yansıtır | Dokun → 90° döner (iki durum) |
| Döner ayna | 2 | Çalışırken oyuncunun **her hamlesinde** kendiliğinden 90° döner (`/` ↔ `\`). Sabit (`fixed`) döner ayna hiç durmaz | Dokun → durdur/başlat (çalıştırınca hemen bir kez döner) |
| Prizma (bölücü) | 3 | T biçimli: sapın ucundan giren ışın çubuğun iki ucundan çıkar (iki yana böler). Diğer yönlerden gelen ışık engellenir. Her kol kendi sis sayacını taşır | Dokun → saat yönünde 90° döner (4 durum) |
| Renk camı | 4 | İçinden geçen ışın camın rengini alır (K, S, M temel). Sabit cam taşınamaz | Sürükle-bırak ile boş bir hücreye taşınır (1 hamle); seviyede **kaide** varsa sadece kaidelere. Gri kutuda: dokun → seç, boş hücreye dokun → bırak |
| Renk birleşimi | 4 | Bir fenere ulaşan ışınların renkleri birleşir: K+S=Turuncu, S+M=Yeşil, K+M=Mor, hepsi=Beyaz. Renkli fener tam kendi rengini ister (beyaz ışık kırmızı feneri yakmaz); beyaz fener her ışıkla yanar | — |
| Kaide | 4 | Işın üzerinden geçer; camın bırakılabileceği yer. Büyük seviyelerde bırakma hedeflerini gösterir | — |
| Buz bloğu | 5 | Kaydırılınca kenara ya da başka bir parçaya çarpana kadar gider. İçinde donmuş bir ayna (`/` ya da `\`) varsa ışını yansıtır; düz buz ışığı durdurur | Kaydır (4 yön, 1 hamle). Gri kutuda: buza dokun → seç, gitmesini istediğin yöndeki bir hücreye dokun |
| Portal çifti | Usta | Işın bir portala girip eşinden aynı yönde çıkar (iki yönde de çalışır). Varsayılan sabittir. v2'de yalnızca Usta Adaları'nda (`06-M*`, `07-M*`) | Taşınabilir portal (beyaz çerçeveli) cam gibi sürükle-bırak ile taşınır; seviyede kaide varsa sadece kaidelere |
| Zamanlı fener | Usta | Saat her hamlede bir tik ilerler; zamanlı fener `period` tiklik döngüsünün yalnızca `window` aralığındaki tiklerinde yanmış sayılır. Seviye, bütün fenerler aynı anda yanık sayıldığında biter | Zamanlayıcı düğmesi (**bekle**): hiçbir parçayı değiştirmeden saati bir tik ilerletir, 1 hamle. Sadece zamanlı feneri olan seviyelerde vardır |
| Sis hücresi | 1 | Işın tek sis hücresinden geçebilir, girdiği 2. sis hücresinde söner (sayaç aynalardan sonra da sürer) | — |
| Uyuyan bitki (fener, `needs: bright`) | 6 | Fener gibidir ama yalnızca **parlak** ışıkla yanar (etrafında ışın halkası) | — |
| Sisli | 6 | Hedef: ışık almalı ama en fazla **yumuşak**. Parlak ışıkta geri çekilir (çözülmüş sayılmaz, ceza yok); karanlıkta da yalnızdır. Işık Sisli'de durur | — |
| Karanlık köşe (gölge) | 6 | Hedef: **hiç ışık almamalı ya da en fazla kısık**. Ay işaretli koyu hücre; ışık üzerinden geçer, uyuyanı uyandırırsa ay turuncuya döner | — |
| Sıralı kapı | 7 | 1, 2, 3 diye numaralı (nokta sayısı). Işık alınca **açılır ve açık kalır**, ama yalnızca daha küçük numaralı kapıların hepsi açıksa. Birlikte ışık alan 1 ve 2 birlikte açılır; tek başına 2 hiçbir şey yapmaz. Renkli kapı kendi rengini, `needs: bright` kapı parlak ışığı ister | — |

Her ada **bir yeni mekanik** tanıtır ve önceki mekaniklerle birleştirir. İlk 3 seviye yeni mekaniği tek başına öğretir.
Seviye, bütün **hedefler** (fenerler, kapılar, Sisli, karanlık köşeler) aynı anda memnun olduğunda biter; en az bir
ışık isteyen hedef olmalıdır (yalnız karanlık köşeli seviye olmaz).

### Işık yoğunluğu (Ada 6)
"Işığın her zaman daha parlak olması gerekmez" fikri oynanışın kendisidir. Üç kademe: **parlak** bitkileri uyandırır,
**yumuşak** Sisli'ye uygundur, **kısık** karanlık köşeleri rahatsız etmez. Işın kalınlığı ve parlaklığı kademeyle
azalır; kaynağın üzerindeki üç nokta kademeyi gösterir. Yoğunluk kaynağın durumunun parçasıdır, çözücü ve par ona göre
hesaplanır; bölünme ve yansıma yoğunluğu değiştirmez (kural sade kalsın diye).

### Sıralı kapılar (Ada 7)
"Önce gündüz, sonra gece, sonra alacakaranlık": oyuncu ışınların hangi sırayla ulaşacağını kurar. Hızlı olmak değil,
doğru sırayı kurmak istenir. Açılan kapı açık kalır, geri al (undo) kapıyı yeniden kapatır. Başlangıçta zaten ışık alan
kapılar seviye açılırken açılır (üretici bunu engeller).

### Hamle tanımı
- Bir parçayı döndürmek, taşımak, kaydırmak veya bir kaynağı kısmak = **1 hamle**.
- Her hamle bir **tik**tir: önce dokunulan parça değişir, sonra çalışan bütün döner aynalar bir kez döner. Durdurulan döner ayna o tikte dönmez; yeniden çalıştırılan döner ayna aynı tikte döner. Seviye, hamle sonunda bütün fenerler yanıyorsa biter; döner aynanın o anda çalışıyor olması fark etmez.
- Zamanlı fenerler de aynı tikle ilerler; "bekle" düğmesi saati boşuna ilerletmenin tek yoludur ve o da 1 hamledir.
- Hamlenin sonunda, ışık alan ve sırası gelmiş kapılar açılır (önce 1, sonra 2...).
- Döner ayna gerçek zamanlı dönmez: zamanlama refleks değil, hamle sırası bulmacasıdır. Bu sayede par, yıldız ve leaderboard deterministik kalır. Sunumda dönüş, hamleden hemen sonra kısa bir animasyonla gösterilir.
- Geri al (undo) hamle sayısını düşürür; sınırsızdır.
- "Sıfırla" seviyeyi baştan başlatır, süre devam eder.

## Zorluk katmanları
Üç mod; hepsi aynı hikayeyi ve aynı 105 seviyeyi oynar. Ana hikayeyi bitirmek için Usta zorunlu değildir.

| | Hikâye | Macera | Usta |
|---|---|---|---|
| Kimin için | Küçük çocuklar, ailece oynayanlar | Önerilen standart deneyim | Bulmaca meraklıları |
| Varsayılan | 13 yaş altı profil | 13+ profil | Seçilir |
| Hamle sayacı | Gizli | Görünür | Görünür |
| Süre | Yok | Yok | Görünür |
| İpucu | Sınırsız, 20 sn takılınca kendiliğinden | Sınırsız, istenince | Seviye başı 1 ücretsiz, sonrası kristal tozu |
| Yıldız | Çözünce 3★ görünümü (kaydedilmez) | Gerçek yıldız | Gerçek yıldız |
| Ada yıldız kapısı | Yok | Yok | Var |
| Leaderboard | — | — | Katılır (v2'de online kapalı, sonuç kuyrukta bekler) |
| Usta Adaları | Kapalı | Kapalı | Final sonrası açık |

Mod, ayarlardan her zaman değiştirilebilir. Aynı cihazda birden fazla profil olabilir (Aile Modu).

## Yıldız ve puanlama (Usta modu)
- **1★** çözüldü · **2★** hamle ≤ `par + slack` · **3★** hamle ≤ `par`
- `par`: çözücünün bulduğu minimum hamle. `slack`: seviye verisinde (varsayılan `ceil(par × 0.5)`).
- **Leaderboard skoru:** önce hamle (az olan iyi), eşitlikte süre (az olan iyi). Tek sayıya kodlanır: `skor = hamle × 100000 + min(süre_ms/10, 99999)`. Küçük skor üstte yer alır.

## İpucu sistemi
1. Seviye 1: Bir sonraki doğru parçayı parlatır.
2. Seviye 2: Parçanın doğru yönünü hayalet olarak gösterir.
3. Seviye 3 (sadece Keşif): Çözümü adım adım oynatır.
İpuçları çözücüden (`Lumo.Core.Solver`) mevcut duruma göre canlı hesaplanır.

Kademe, oyuncu hamle yapmadan ipucunu tekrar istedikçe yükselir (`LevelSession.HintTier`): 1. istek parçayı parlatır,
2. istek parçanın doğru dönüşünü veya yerini pembe, yarı saydam bir "hayalet" olarak gösterir, 3. istek (yalnızca
Hikâye) o adımı oyuncu yerine oynar; sonraki her istek bir sonraki adımı oynar. Oyuncunun kendi hamlesi, geri alma veya
sıfırlama kademeyi başa döndürür. Macera ve Usta en fazla hayalete kadar gider; Usta'da her istek bir ipucu sayılır (ilk
ücretsiz, sonra 15 toz). Hikâye'nin kendiliğinden gelen ipucu hiçbir zaman hamle oynamaz, en fazla hayaleti gösterir.

## Kıvılcım (opsiyonel görev)
Bazı seviyelerde boş bir hücrenin üstünde, ışın yüksekliğinde soluk bir kıvılcım süzülür. Denemenin herhangi bir anında
ışın o hücreden geçerse kıvılcım parlar (ses + kısa titreşim); seviye çözülünce **toplanmış** sayılır, ilk seferde
5 kristal tozu verir ve kaydedilir (`LevelRecord.Spark`). Geri alma onu söndürür ama "görüldü" bilgisini silmez. Par,
yıldız, ipucu ve leaderboard etkilenmez; ışın kuralı değişmediği için sunucu ve sim-parity aynı kalır. Kıvılcım, en kısa
çözüm oynanırken ışının hiç geçmediği bir hücreye konur: onu bulmak doğrudan yoldan sapmayı denemektir. Başarımlar:
İlk Kıvılcım, Kıvılcım Avcısı (20).

## Ekonomi
| Kaynak | Nasıl kazanılır | Nerede harcanır |
|---|---|---|
| Yıldız | Seviye | Ada kapısı açma (ör. Ada 3 için 30★) |
| Kristal tozu | Seviye (ilk çözüm 10, 3★ +5), günlük bulmaca 20, haftalık 50 | Usta modunda ek ipucu (15), kostüm (100–400) |
| Rozet | Başarımlar, haftalık meydan okuma | Profilde gösterim |

- Kristal tozu **gerçek parayla satılmaz** (pay-to-win algısını önlemek ve çocuk güvenliği için).
- Ada kapısı yıldız eşikleri cömerttir: ortalama 2★ ile hepsi açılır. Keşif modunda kapı yoktur.

## Modlar (ayrıntı)
> v2'de **online modlar kapalı** (Günlük, Haftalık, Düello): kod ve Functions duruyor, Remote Config varsayılanıyla
> arayüzde görünmüyor (karar günlüğü 2026-10-28, [07](07-online-backend.md)). İlk sürüm tamamen offline oynanır.

### Hikaye
7 ada × 15 seviye = **105 seviye** + final sonrası 7 × 5 = 35 Usta seviyesi. Tamamen offline.

### Günlük Bulmaca
> **v2: "Günlük Işık" (offline).** Bulmaca sunucudan gelmez, cihazda tarihten üretilir (`Lumo.Core.DailyPuzzle`, tohum =
> takvim günü, SplitMix64): herkes aynı gün aynı bulmacayı alır, internet gerekmez. 02-05 çözülünce (ya da atlanınca) açılır,
> yalnızca Ada 1–2 mekanikleri (ayna, dönen ayna, sis, duvar) kullanır, böylece ücretsiz adalarla oynanır. Zorluk haftaya
> yayılır: Pzt–Sal hafif (par ~3), Çar–Per orta (~4–5), Cum–Cmt zorlu (~5–6), Pazar ustası (~7). Günün ilk çözümü
> 20 kristal tozu; seri (art arda günler) haritada görünür, 7 gün `ACH_DAILY_7` "Haftanın Işığı". Bugün oynanmadıysa seri
> dünkü sayıda kalır, sabah düşmez. Tarih cihazın yerel takvimidir. Online açılınca aynı üretici leaderboard'a bağlanır
> (sunucu doğrulaması için TS portu ve sim-parity gerekir).
- Sunucu her gün 00:00 UTC'de bir seviye yayınlar (önceden tasarlanmış havuzdan veya üretici + çözücü doğrulaması ile).
- Herkese aynı bulmaca. Sonuç emoji ile paylaşılabilir: `Lumo #142 🔦 7 hamle ⭐⭐⭐`
- Offline: Son 7 günün bulmacaları önbellektedir, oynanır ama skor ancak bağlantı gelince ve o günün penceresi kapanmadan (UTC+36 saat) gönderilir.

### Gece Bulmacaları (v2.1)
Final (07-15) çözülünce Lacivert Mağara'nın ada kartında **Gece Bulmacaları** bölümü açılır; harita bunu bir kez
bildirir. 8 seviye (`06-N1`..`06-N8`), her modda açık, sırayla. Yeni kural yoktur: karanlık köşeler (en fazla kısık),
Sisli (en fazla yumuşak) ve kısma düğmesi öne çıkar; "ışığını gerektiği kadar yak" fikri. Sisli açılış sahnesiyle
(DLG_06_NIGHT) karşılar, son bulmacadan sonra kapanış sahnesi (DLG_06_NIGHT_END) gelir. Bulmaca oynanırken sahneye
"gece" görüntüsü iner (koyu, mavi; yanan fenerler bloom ile daha çok parlar). Gece sonuçları leaderboard'a gitmez;
yıldızları toplam yıldıza sayılır. Seviyeler `tools/level-gen` ile üretildi; başarım: Gece Bekçisi.

### Haftalık Meydan Okuma
Pazartesi açılan 5 seviyelik zor bir set. Toplam skor leaderboard'a gider. Derecelere göre rozet (Altın %1, Gümüş %10, Bronz %30).

### Arkadaş Düellosu (asenkron)
- Oyuncu bir seviye seçer, 6 haneli bir **davet kodu** veya QR alır. Arkadaş kodu girer, aynı seviyeyi oynar, sonuçlar karşılaştırılır.
- Mesajlaşma yok; sadece hazır tepki emojileri (👏 😮 🔥).
- 13 yaş altı profillerde düello ebeveyn kapısı arkasındadır.

### Aile Modu
Tek cihazda 2–4 profil sırayla aynı seviyeyi oynar; en az hamle kazanır. Tamamen offline. Bir cihazda en fazla
**4 oyuncu** olabilir (`Profiles.Max`); dördüncüden sonra "Oyuncu ekle" kartı görünmez.

### Seviye Editörü (yayın sonrası)
Yerel olarak seviye kurma, çözücü "çözülebilir" onayı verince kaydetme. Paylaşım sadece 13+ ve moderasyonlu (bkz. `10-cocuk-guvenligi-gizlilik.md`).

**v2.1 "Atölye" (uygulandı, yalnız yerel):** haritadaki Atölye düğmesi, 6 tasarım yuvası, 7×5 tahta, en fazla 14 parça.
Araçlar: Lumo, fener, ayna, sabit ayna, dönen ayna, prizma, kaya, sis, sil. Boş hücreye dokunmak seçili parçayı koyar;
aynı türden parçaya dokunmak onu çevirir (Lumo ve prizma döner, ayna çevrilir, dönen ayna dört görünüm arasında geçer),
başka araçla dokunmak değiştirir. Her değişiklikten sonra çözücü (ana thread dışında) durumu yazar: eksik parça, fener
zaten yanıyor, ışık ulaşamıyor ya da "Çözülebilir! En az N hamle". "Dene" tasarımı normal bir seviye gibi oynatır; yıldız
gösterilir ama kaydedilmez, toz verilmez (`Progression.Preview`). Tasarımlar kayıt dosyasında durur; paylaşım, isim
yazma, sunucu yok (`Lumo.Core.Workshop`).

## İlerleme ve kilitler
- Ada içinde seviyeler doğrusal açılır, ancak takılan oyuncuya **2 seviye atlama hakkı** verilir (adanın son seviyesi atlanamaz; atlanan seviye sonradan çözülürse hak geri gelir).
- Usta seviyeleri (`AA-M1..M5`) sadece Usta modunda, final (7-15) çözüldükten sonra ve her adada sırayla açılır; atlanamaz.
- Hikaye sahneleri seviye eşiğine bağlıdır (bkz. `03-diyalog-senaryosu.md`).
- İlk 2 ada ücretsiz; Ada 3–7 "Tüm Adalar" satın alımıyla açılır (bkz. `11-monetizasyon.md`). v2'de mağaza olmadığı
  için (`store_enabled` kapalı) Ada 3–7 herkese açıktır. Günlük bulmaca ve düello herkese ücretsizdir.

## Başarımlar (örnek)
| Kod | Ad | Koşul |
|---|---|---|
| ACH_FIRST_LIGHT | İlk Işık | 1-1'i bitir |
| ACH_MIRROR_MASTER | Ayna Ustası | Ada 1'de 45★ |
| ACH_NO_HINT | Kendi Yolum | Bir adayı ipucusuz bitir |
| ACH_DAILY_7 | Haftanın Işığı | 7 gün üst üste günlük bulmaca |
| ACH_FRIEND | Işık Paylaşımı | İlk düelloyu tamamla |
| ACH_FINALE | Alacakaranlık | Oyunu bitir |

**v2 albümü (`Lumo.Core.Achievements`, 22 çıkartma):** İlk Işık; her adanın feneri (7); Alacakaranlık (final); Kendi
Yolum (bir adanın 15 bulmacası da ipucusuz, `LevelRecord.NoHint`); Ayna Ustası; 100 ve 300 yıldız; ilk Usta seviyesi ve
35 Usta seviyesi; ilk Günlük Işık, 7 gün üst üste, 30 Günlük Işık; aynı anda 500 toz; ilk kostüm, dört toz kostümü;
kıyının 8 yeri dolu; yedi hatıra kıyıda. Her başarım profil durumuna bakan bir koşuldur ve her ilerlemeden sonra
(seviye, günlük, alışveriş, kıyı) yeniden denetlenir; eski kayıtlar hak ettiklerini kaçırmaz. Düello başarımı (ACH_FRIEND)
online açılınca eklenir. Haritadaki **Albüm** düğmesi hepsini gösterir: kazanılanlar renkli, diğerleri kilitli ve
hedefiyle.

Başarımlar isteğe bağlı olarak Game Center / Play Games'e de yansıtılır.
