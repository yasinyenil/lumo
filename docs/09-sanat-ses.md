# 09 · Sanat ve Ses

## Görsel stil (v2: düşük poligonlu 3D)
- **Sıcak, masalsı, düşük poligonlu 3D** (URP): düz gölgelendirilmiş yüzeyler, yumuşak pastel renkler, gün batımı
  gökyüzü (şeftali-pembe), turkuaz deniz. Referans görseller: mercan kumsalı, yosunlu ayna, kayalara sıkışmış yengeç,
  kırmızı-beyaz fener (kullanıcının 2026-10-29 eklediği dört görsel). Sulu boya 2D yerine bu stil seçildi çünkü
  modeller kodla üretilebiliyor, sanatçı modelleri geldiğinde aynı sahne yapısına yerleşir.
- **Low-poly kit** (`Scripts/Game/World/Props.cs`): her ada parçası ve bulmaca parçası koddan üretilen bir mesh; bütün
  renkler tek bir **16×16 palet atlası** (`World/Palette.png`) üzerindeki karelerden gelir, böylece bir adanın statik
  meshleri tek materyal ve tek batch olur. Bütçeler: ada zemini < 2000 üçgen (gerçekte ~350), mercan < 300, fener < 800.
- Sis altındaki ada **soluk atlas** (`PaletteFaded.png`) ile gri; adanın son seviyesi çözülünce fener yanar, atlas renkliye
  döner, çiçekler açar, balıklar döner, sis bulutları kalkar (`IslandProgress`). Oyunun en önemli ödül anı budur.
- Işın: parlak çekirdek + yumuşak bloom, renk camından geçince rengi değişir. Işın oyunun en kontrastlı öğesidir; hiçbir arka plan öğesi onunla yarışmaz.
- Karakterler: büyük göz, yuvarlak formlar, 3–4 renkli basit paletler. Lumo her ekranda en parlak nesnedir.
- **Lumo** (karakter kağıdı, 2026-10-29): yuvarlak sarı ışık ruhu, kocaman kehribar gözler, pembe yanaklar, küçük
  gülümseme, kısa kollar ve ayaklar, sıcak bir hale. 3D'de ışıldayan (emissive) gövde + yüz; arayüzde aynı tasarım
  Painter2D ile çizilir (`LumoArt`). Mutlu hâli kapalı gözler ve kalkık kollar.
- **Arayüz**: kâğıt hissi; krem kartlar, alt kenarı koyu (hafif kabartma), kahverengi yazı, bal turuncusu ana düğme,
  yuvarlak kâğıt düğmeler, yuvarlak hatlı Baloo 2 yazı tipi (SIL OFL, Türkçe karakterleri tam). Ayrıntı: [08](08-ui-ux-erisilebilirlik.md).

## Ada paletleri
| Ada | Ana renk | Destek | Atmosfer |
|---|---|---|---|
| 1 Kırmızı Mercan | #E8574B | kum #F2D6A2, deniz #3A8FB7 | Sabah, sıcak |
| 2 Turuncu Hasat | #F28C38 | buğday #E9C46A, toprak #8C5A3C | Öğleden sonra |
| 3 Sarı Kum | #F4C430 | gökyüzü #8ECAE6 | Parlak öğle |
| 4 Yeşil Orman | #4CAF50 | yosun #2E5E3A | Gölgeli, ışık hüzmeleri |
| 5 Mavi Buzul | #4FA3E0 | buz #DFF3FF | Soğuk, parlak |
| 6 Lacivert Mağara | #283C8C | ateş böceği #FFE66D | Karanlık, sıcak noktalar |
| 7 Mor Saat Kulesi | #8E5BD9 | pirinç #C9A227 | Alacakaranlık |

## Asset listesi (üretim)
| Kategori | Adet | Not |
|---|---|---|
| Karakter rig'leri | 4 ana + 7 yan | Spine benzeri 2D iskelet, her biri 6–12 animasyon |
| Lumo kostümleri | 12 (lansman) | Şapka/aksesuar katmanı, rig değişmez. v2.1: 4 toz kostümü koddan (`Wearables`, 3D) ve Painter2D'de (`LumoArt`) aynı tasarımla |
| Ada arka planları | 7 × (sisli + renkli) | 3 katman paralaks |
| Izgara parçaları | ~14 tip × 7 ada teması | Ortak silüet, ada temalı doku |
| Harita | 1 uzun dikey sahne | Addressables'ta ada bazlı bölünmüş |
| UI | ikon seti ~80, buton, panel | Vektör tabanlı (SVG → sprite) |
| VFX | ışın, bloom, fener yanma, sis dağılma, yıldız | Shader Graph |
| Sinematik | 10 sahne | Oyun içi animasyon (timeline) |
| Store görselleri | 8 ekran görüntüsü × 2 dil × 2 platform, 1 tanıtım videosu (30 sn) | |

## Ses
### Müzik
- Her ada için bir **katmanlı tema** (3 katman): sisli hâlde yalnız tek enstrüman, fenerler yandıkça katman eklenir (dinamik müzik, Unity Audio Mixer snapshot).
- Enstrümantasyon: kalimba, celesta, akustik gitar, yaylılar, hafif perküsyon. Ada 6'da hang drum, Ada 7'de saat tik-takları ritmin parçası.
- Ana tema motifi (5 nota) tüm adalarda varyasyonla geçer; finalde tam orkestra.
- Toplam: 7 ada teması + harita + menü + final = ~10 parça, her biri 2–3 dk loop.

### SFX listesi (çekirdek)
| Olay | Ses |
|---|---|
| Ayna döndürme | Cam "tınk" (ada başına perde değişir) |
| Işın yeni hücreye ulaştı | Çok hafif yükselen ton (arpej gibi; uzun ışın = melodi) |
| Fener yandı | Sıcak "vuuşş" + çan |
| Tüm fenerler | Kısa fanfar (ada motifinde) |
| Yıldız | Üç yükselen nota |
| Geri al | Ters "tınk" |
| Lumo duyguları | 6 cıvıltı çeşidi (mutlu, şaşkın, üzgün, kararlı, uykulu, dans) |
| UI | Yumuşak "pop" seti |

- Ses seviyesi kısıtları: SFX'ler ani yüksek ses içermez (çocuk kulakları), maksimum −6 dBFS.
- Ayrı müzik / SFX / ses kaydırıcıları; cihaz sessizdeyken müzik çalmaz.

### Şu anki uygulama (v2.1, yer tutucu ses)
Besteci dosyaları gelene kadar bütün sesler koddan üretilir (`Lumo.Game.Flow.Synth`); ses dosyası, lisans ya da indirme yoktur. `AudioDirector`'daki klip yuvalarına kayıtlı dosya atanınca o kullanılır.
- **Nota mantığı** (`Sonify`, testli): her ışık rengi majör pentatonik bir nota (kırmızı do … mor üst do, beyaz en üstte); hangi fenerler yanarsa yansın akor hoş duyulur. Her adanın kendi tonu var (harita Do, Ada 1 Do, Ada 2 Re, Ada 3 Fa…).
- **Katmanlı tema:** 84 BPM, 8 ölçü, I–vi–IV–V. Katman 1 pad, 2 kalimba arpeji, 3 beş notalı motif. Hedeflerin üçte biri yanınca arpej, üçte ikisinde melodi girer; çözülünce fanfarla tam tema. Harita ve menüler iki katman çalar. Temalar ana thread dışında üretilir (ada başına ~4 MB, en fazla harita + iki ada bellekte).
- **Efektler:** döndürme/taşıma "tınk" (ada tonunda), geri al daha pes "tınk", hedef yanınca o rengin çan notası (ışın ulaştığı an), çözülünce motif fanfarı, sonuç kartında yıldız başına yükselen nota, UI'da yumuşak "pop", seviyeye girerken rüzgâr.
- **Sınırlar:** her efekt ≤ −6 dBFS, üç katman birlikte ≤ −6 dBFS (testli). Uygulama arka plana geçince ses durur.
- Henüz yok: Işın hücre arpeji, Lumo cıvıltıları, Audio Mixer snapshot'ları, ayrı kaydırıcılar (şimdilik Açık/Kapalı).

### Oyun hissi (v2.1)
- Parçalar yeni konumuna/açısına hafif taşarak oturur (0,22 sn, `TweenSet`, harici SDK yok).
- Değişen ışın parçaları kaynaktan dışarı doğru sırayla büyür; değişmeyenler yerinde kalır.
- Hedef yandığında ışık oraya vardığı an parça "pop" yapar ve renginde kıvılcım saçar.
- Çözülünce bütün hedefler parlar, ışınlar kısa süre kalınlaşır, konfeti atılır ve kamera tahtaya hafifçe yaklaşır.
- "Efektleri azalt" açıkken bunların hepsi kapanır, her şey anında son hâline geçer; ses kalır.

## Seslendirme
Lansmanda yok (lokalizasyon maliyeti, okuma bilmeyen çocuk için ikonlar yeterli). Karakterler "Simlish" tarzı anlamsız ama duygulu kısa seslerle konuşur; bu sesler dilden bağımsızdır.

## Üretim yaklaşımı
- Konsept + stil rehberi: 1 illüstratör (Faz 0–2).
- Tekrarlayan parça varyasyonları: stil rehberine bağlı kalınarak üretim; tüm nihai sanat insan sanatçı onayından geçer.
- Ses: 1 besteci/ses tasarımcısı, ada başına teslim.
