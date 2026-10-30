# 05 · Seviye Tasarımı

## Seviye veri şeması (JSON)
Dosya yolu: `Assets/Levels/<ada>/<ada>-<seviye>.json` (ör. `Assets/Levels/01/01-03.json`). Unity bunları `TextAsset` olarak içe aktarır, `LevelJson.Parse` (Lumo.Core) okur. Addressables'a geçişte (Faz 4) aynı JSON kullanılmaya devam eder. Aynı JSON, Cloud Functions tarafında skor doğrulamada da kullanılır; bu yüzden **tek kaynak JSON'dur**.

```json
{
  "id": "01-03",
  "version": 1,
  "island": 1,
  "titleKey": "LVL_01_03_TITLE",
  "size": { "w": 7, "h": 5 },
  "par": 2,
  "slack": 1,
  "mechanics": ["mirror"],
  "pieces": [
    { "type": "source", "x": 3, "y": 4, "dir": "S", "fixed": true },
    { "type": "mirror", "x": 3, "y": 2, "state": 0, "fixed": false },
    { "type": "wall", "x": 0, "y": 2 },
    { "type": "mirror", "x": 6, "y": 2, "state": 0, "fixed": false },
    { "type": "lamp", "x": 6, "y": 0, "color": "white" }
  ],
  "hints": [
    { "pieceIndex": 1, "targetState": 1 },
    { "pieceIndex": 3, "targetState": 1 }
  ],
  "storyTrigger": "DLG_01_MIRROR"
}
```

Örnekte iki ayna başta `/` durumunda: ışın sola sapar ve duvara çarpar. Oyuncu iki aynayı da `\` yapınca ışın sağa döner, aşağı iner ve fenere ulaşır (par = 2).

Izgara **yataydır** (genişlik > yükseklik), 7×5 ile 11×8 arası. Portre dönemindeki 140 seviye `tools/landscape/rotate.py`
ile çeyrek tur saat yönünde döndürüldü: hücre (x, y) → (y, W−1−x), yönler N→E→S→W→N, `/` ↔ `\`. Döndürme el yönünü
koruduğu için par'lar değişmedi (ayna görüntüsü/transpoze, saat yönündeki dokunuşları ters çevirdiği için kullanılmaz).

### Alanlar
| Alan | Tip | Açıklama |
|---|---|---|
| `id` | string | `AA-SS` biçiminde, benzersiz. Usta seviyeleri `AA-MS` (ör. `03-M2`) |
| `version` | int | Seviye değiştikçe artar; eski skorlar sürüm bazlı ayrılır |
| `size` | {w,h} | Izgara boyutu; koordinat (0,0) sol alttır |
| `par` | int | Minimum hamle. **Elle yazılmaz**, çözücü doldurur ve CI doğrular |
| `slack` | int | 2★ toleransı |
| `pieces[].type` | enum | `source, lamp, wall, mirror, rotor, prism, glass, slot, ice, portal, timedLamp, fog, gate, sisli, shade`. `slot` (kaide) camla aynı hücrede başlayabilen tek parçadır |
| `pieces[].dir` | enum | `N, E, S, W`. Kaynakta ışının yönü; prizmada sapın baktığı yön (varsayılan `S`: aşağıdan gelen ışığı böler) |
| `pieces[].state` | int | Ayna ve döner ayna için 0=`/` 1=`\`; prizma için 0–3 yön |
| `pieces[].running` | bool | Sadece döner ayna: başta çalışıyor mu (varsayılan `true`) |
| `pieces[].color` | enum | `white, red, yellow, blue, orange, green, purple`. Fenerde istenen renk; camda (zorunlu, beyaz olamaz) boyadığı renk |
| `pieces[].fixed` | bool | Oyuncu oynatamaz |
| `pieces[].mirror` | string | Sadece buz: donmuş ayna `"/"` ya da `"\\"`; yoksa düz buz (ışığı durdurur) |
| `pieces[].pair` | string | Portal eşi kimliği; aynı kimliği tam iki portal taşır. Portalda `fixed` varsayılanı `true` |
| `pieces[].window` | [int,int] | Zamanlı fener: yanmış sayıldığı tik aralığı `[from, to]` (dahil, `0 ≤ from ≤ to < period`) |
| `pieces[].period` | int | Zamanlı fener: döngü uzunluğu (≥ 2) |
| `pieces[].phase` | int | Zamanlı fener: başlangıç tiki (varsayılan 0) |
| `pieces[].intensity` | enum | Sadece kaynak: başlangıç yoğunluğu `bright` (varsayılan), `soft`, `dim` |
| `pieces[].dimmable` | bool | Sadece kaynak: oyuncu kısabilir mi (varsayılan `false`). Durumu yön + 4 × kısma adımı (0 parlak, 1 yumuşak, 2 kısık); parlak kaynağın durumu eskisi gibi yalnız yöndür |
| `pieces[].needs` | enum | Fener ve kapı: yakan en zayıf ışık. `bright` = uyuyan bitki; yoksa her ışık |
| `pieces[].order` | int | Sadece kapı: sıra numarası. Bir seviyedeki kapılar 1..n, her numara bir kez |
| `hints` | dizi | İsteğe bağlı; yoksa çözücü üretir. Döner ayna için `targetState` = yön + 2 × çalışıyor (0–3); cam, buz ve taşınabilir portal için hücre (y × w + x); kısılabilir kaynak için yön + 4 × kısma adımı |
| `storyTrigger` | string? | Seviye öncesi oynatılacak sahne öneki |

## Tasarım kuralları
1. **Bir seviye = bir fikir.** Her seviyenin "aha!" anı tek cümleyle yazılabilmeli (seviye tablosunda `Fikir` sütunu).
2. Yeni mekanik: ilk seviye **tek parça**, ikinci seviye **iki parça**, üçüncü seviye **önceki mekanikle birleşim**.
3. İlk 5 seviyede başarısız olmak mümkün değildir (her hamle ya ilerletir ya geri alınır).
4. Ekranda aynı anda en fazla **12 hareketli parça**.
5. Kırmızı-yeşil ayrımı tek başına bilgi taşımaz: her rengin bir **sembolü** vardır (bkz. `08-ui-ux-erisilebilirlik.md`).
6. Her adanın 15. seviyesi bir "fener gösterisi"dir: büyük, görsel olarak tatmin edici, ama zor değil.
7. Usta seviyeleri `par ≥ 8` ve en az 3 mekanik birleşimi içerir.

## Zorluk eğrisi
Her ada içinde testere dişi eğrisi: zorluk yükselir, yeni mekanikte düşer, yine yükselir.

```
Zorluk
  ▲            ╱╲          ╱╲
  │      ╱╲  ╱    ╲  ╱╲  ╱    ╲_ (x-15 gösteri)
  │ ╱╲ ╱    ╲╱      ╲╱  ╲╱
  └──────────────────────────────▶ Seviye 1..15
```

Hedef par aralıkları:
| Ada | Seviye 1–5 | 6–10 | 11–15 |
|---|---|---|---|
| 1 Kırmızı (ayna) | 1–2 | 2–4 | 3–5 |
| 2 Turuncu (döner ayna) | 2–3 | 3–5 | 4–6 |
| 3 Sarı (prizma) | 2–4 | 4–6 | 5–7 |
| 4 Yeşil (renk camı) | 2–4 | 4–7 | 6–8 |
| 5 Mavi (buz) | 3–5 | 5–7 | 6–9 |
| 6 Lacivert (portal) | 3–5 | 5–8 | 7–10 |
| 7 Mor (zamanlı) | 3–6 | 6–9 | 8–12 |

## Seviye tablosu (105 hikaye seviyesi + 35 Usta seviyesi dolu)
| ID | Fikir | Mekanik | Par |
|---|---|---|---|
| 01-01 | Lumo'ya dokun, ışık döner ve fenere gider | kaynak dönebilir | 1 |
| 01-02 | Işık fenerin içinden geçer: iki fener tek çizgide | kaynak dönebilir | 2 |
| 01-03 | İlk ayna | ayna | 2 |
| 01-04 | İki ayna, köşeden dönüş | ayna | 2 |
| 01-05 | Duvarın etrafından dolaş | ayna, duvar | 2 |
| 01-06 | Sabit ayna + hareketli ayna | ayna (fixed) | 2 |
| 01-07 | İki fener: tek ışın ikisinden de geçmeli | ayna | 3 |
| 01-08 | Tuzak ayna: dokunmaman gereken ayna | ayna | 2 |
| 01-09 | Zikzak koridor | ayna | 4 |
| 01-10 | Sis tanıtımı: düz yol sisde söner, aşağıdan dolaş | kaynak, ayna, sis | 3 |
| 01-11 | Kısa yollar iki sisten geçip söner: Lumo'yu çevir, tek sisli yoldan dolaş | kaynak, ayna, sis | 3 |
| 01-12 | Spiral: ışın ızgaranın içine doğru kıvrılır | ayna (fixed dahil) | 4 |
| 01-13 | Simetri: iki yol aynı görünür, iki fenere de uğrayanı kısa olan | ayna | 3 |
| 01-14 | Dokuz ayna, ama sadece beşi önemli: duvarın ardındaki yolu bul | ayna, duvar | 5 |
| 01-15 | Fener gösterisi: zikzak ışın beş fenerden geçer | ayna | 4 |
| 02-01 | Döner aynayı doğru anda durdur, sonra Lumo'yu çevir | kaynak dönebilir, döner ayna | 2 |
| 02-02 | Biri dönüyor biri duruyor: döneni doğru yerdeyken durdur, duranı çalıştır | döner ayna ×2 | 2 |
| 02-03 | Aynaya dokunmak da döner aynayı döndürür: onu bekleme aracı yap | döner ayna, ayna | 3 |
| 02-04 | Duvarın etrafından: iki döner ayna son hamlede birlikte doğru yere gelir | döner ayna, ayna, duvar | 3 |
| 02-05 | Kısa yol iki sisten geçer ve söner: döner aynayı aşağı bakarken durdur | döner ayna, ayna, sis | 3 |
| 02-06 | Durdurulamayan döner ayna: üç ayna düzelince o da kendiliğinden doğru yöne gelir | sabit döner ayna, ayna | 3 |
| 02-07 | İki fener, iki döner ayna: uzun tur ikisinden de geçmeli | döner ayna, ayna | 4 |
| 02-08 | Sis koridorları: dönen ve duran ayna ışını tek sisten geçirmeli | döner ayna, ayna, sis | 5 |
| 02-09 | Uzun koridor: döner aynayı ilk aynadan sonra durdurmak gerekir | döner ayna, ayna | 5 |
| 02-10 | Üç döner ayna: ikisi dönüyor biri duruyor, sırayla hizala | döner ayna ×3, ayna | 4 |
| 02-11 | İki durdurulamayan döner ayna: tek sayıda hamle gerekir | sabit döner ayna ×2, ayna | 5 |
| 02-12 | Lumo da döner: kaynak, iki döner ayna ve sis aynı anda hizalanmalı | kaynak dönebilir, döner ayna, ayna, sis | 5 |
| 02-13 | İki fener, üç döner ayna: dönenleri ayna hamleleriyle ayarla | döner ayna ×3, ayna | 5 |
| 02-14 | Duvar kısa yolu kapatır: sabit ve dönen aynalarla büyük tur, iki fener | döner ayna (sabit dahil), ayna, duvar | 6 |
| 02-15 | Fener gösterisi: tek ışın adanın dört fenerinden geçer | döner ayna, ayna | 4 |
| 03-01 | Prizma ışığı ikiye böler: iki fener birden yanar | prizma | 2 |
| 03-02 | Bölünen ışın yeniden bölünür: iki prizma, üç fener | prizma ×2 | 3 |
| 03-03 | Prizmanın bir kolu fenere gider, öbürü aynalarla dolaşıp ikinci fenere varır | prizma, ayna | 4 |
| 03-04 | Prizmanın bir kolu boşa gider, öbürü sisin iki yanındaki fenerleri yakar | prizma, ayna, duvar, sis | 3 |
| 03-05 | Döner ayna ışığı aşağı indirir, prizma onu yukarıdaki iki fenere böler | prizma, döner ayna, ayna | 4 |
| 03-06 | İki prizma, üç fener: bir kol öbür prizmayı besler | prizma ×2, ayna | 5 |
| 03-07 | Prizma tepede: bir kol aşağı dolaşır, fenerler ortada | prizma, ayna, sis | 5 |
| 03-08 | Köşedeki iki prizma ve döner ayna: dört koldan ikisi fenere | prizma ×2, döner ayna, ayna | 6 |
| 03-09 | Lumo'yu çevir: prizma iki uzak fenere giden yolları açar | kaynak dönebilir, prizma, ayna | 5 |
| 03-10 | Bölünen ışın kendi etrafından dolaşıp aynı köşeye ikinci kez gelir | prizma ×2, ayna | 5 |
| 03-11 | Duvarın altından: iki prizma, üç fener | prizma ×2, ayna, duvar | 6 |
| 03-12 | İki döner ayna, iki prizma: hizalama sırası önemli | prizma ×2, döner ayna ×2, ayna | 7 |
| 03-13 | Üç prizma: ızgaranın ortasında bölünen ışın dört feneri bulur | prizma ×3, ayna | 7 |
| 03-14 | Sis ve duvar arasında iki prizma, üç fener | prizma ×2, ayna, sis, duvar | 7 |
| 03-15 | Fener gösterisi: üç prizma beş feneri birden yakar | prizma ×3, ayna | 6 |
| 04-01 | Kırmızı fener kırmızı ışık ister: camı ışığın yoluna taşı | cam, ayna | 2 |
| 04-02 | Mavi cam ve iki ayna; cam sadece kaidelere konur | cam, kaide, ayna | 3 |
| 04-03 | Prizmanın iki kolu, iki renk: her kola kendi camı | cam ×2, kaide, prizma, ayna | 4 |
| 04-04 | Renk birleşimi: kırmızı ve sarı aynı fenerde turuncu olur | cam, prizma, birleşim | 2 |
| 04-05 | İki cam, tek doğru renk: kırmızı cam tuzak | cam ×2, kaide, ayna | 3 |
| 04-06 | Sarı ve mavi kollar: prizma iki cama, iki fenere | cam ×2, kaide, prizma, ayna | 5 |
| 04-07 | Beyaz fener her ışığı kabul eder, kırmızı fener sadece kırmızıyı | cam, kaide, prizma, ayna, sis | 5 |
| 04-08 | İki prizma, iki renk, üç fener | cam ×2, kaide, prizma ×2, ayna | 6 |
| 04-09 | Döner ayna ve prizma: mavi kol uzaktaki fenere | cam, kaide, prizma, döner ayna, ayna | 6 |
| 04-10 | Kırmızı ve mavi kollar: uzun dolaşan ışın | cam ×2, kaide, prizma, ayna | 7 |
| 04-11 | Mor fener: kırmızı ve mavi bir köşede buluşur | cam ×2, kaide, prizma ×2, ayna, birleşim | 7 |
| 04-12 | Duvarın yanında iki prizma, iki renk, üç fener | cam ×2, kaide, prizma ×2, ayna, duvar | 8 |
| 04-13 | Yeşil fener: sarı ve mavi buluşur; döner ayna ve üç cam | cam ×3, kaide, prizma ×2, döner ayna, ayna, birleşim | 8 |
| 04-14 | Üç cam, üç prizma, iki sis | cam ×3, kaide, prizma ×3, ayna, sis | 8 |
| 04-15 | Fener gösterisi: kırmızı ve mavi halkada ters yönde döner, altı fener mora boyanır | cam ×2, kaide, prizma, ayna, birleşim | 6 |
| 05-01 | Donmuş aynayı kaydır: buz ışığın yoluna kayıp durur | buz, ayna | 3 |
| 05-02 | İki buz bloğu: biri dönüş noktasına, öbürü fenerin önüne | buz ×2, ayna | 3 |
| 05-03 | Buz ışığı çevirir, cam boyar: kırmızı fenere iki adım | buz, cam, kaide, ayna | 3 |
| 05-04 | Prizmanın bir kolunu buzun aynası yakalar | buz, prizma, ayna | 4 |
| 05-05 | Duvar durdurucu: buz duvara çarpıp tam yerinde durur | buz ×2, ayna, duvar | 4 |
| 05-06 | Sıra önemli: önce bir buzu it, öbürü ona çarpıp dursun | buz ×2, ayna | 5 |
| 05-07 | Prizmanın kolları ve tek buz: üç fener bir sırada | buz, prizma, ayna | 6 |
| 05-08 | L çizen buz: iki itişte köşeyi döner | buz ×2, ayna | 6 |
| 05-09 | İki buz, prizma ve mavi cam | buz ×2, prizma, cam, kaide, ayna | 7 |
| 05-10 | Sis koridoru: iki buz uzun yolu kurar | buz ×2, ayna, sis | 5 |
| 05-11 | Buzlar birbirini durdurur; iki prizma, üç fener | buz ×2, prizma ×2, ayna | 8 |
| 05-12 | İki L itişi: iki buz da köşelerden dolaşır | buz ×2, ayna, duvar | 7 |
| 05-13 | L itişi, prizma ve mavi cam: iki mavi fener | buz ×2, prizma, cam, kaide, ayna, duvar | 9 |
| 05-14 | Duvarlar arasında iki L itişi ve prizma | buz ×2, prizma, ayna, duvar | 9 |
| 05-15 | Fener gösterisi: tek ışın beş fenerden geçer, buzlar son kapıyı açar | buz ×2, prizma, ayna | 8 |
| 06-01 | Işığı ilk kez kıs: Sisli yumuşak ışıkta yaklaşır | ışık yoğunluğu, Sisli, ayna, duvar | 1 |
| 06-02 | Kısılmış ışığı aynalarla Sisli'ye götür | ışık yoğunluğu, Sisli, ayna ×2, duvar | 2 |
| 06-03 | İki kaynak: parlak ışık bitkiyi uyandırır, yumuşak ışık Sisli'yi rahatlatır | ışık yoğunluğu, uyuyan bitki, Sisli, ayna ×2, duvar | 3 |
| 06-04 | İlk karanlık köşe: ışığı uyuyanın etrafından dolaştır | karanlık köşe, ayna ×3 | 2 |
| 06-05 | İki karanlık köşe: ya dolaş ya kıs | ışık yoğunluğu, karanlık köşe ×2, ayna ×2, duvar | 4 |
| 06-06 | Dönen ve kısılan kaynak, sisin ardındaki Sisli | ışık yoğunluğu, Sisli, ayna ×2, sis, duvar | 5 |
| 06-07 | Prizmayla bölünen yumuşak ışık: bir kol fenere, bir kol Sisli'ye | ışık yoğunluğu, Sisli, prizma, ayna ×2 | 6 |
| 06-08 | Prizmanın kolları uyuyan köşeye değmeden iki feneri yakar | karanlık köşe, prizma, ayna ×2, duvar | 5 |
| 06-09 | Kırmızı cam ve Sisli: iki kaynak, iki ihtiyaç | ışık yoğunluğu, Sisli, cam, ayna ×2, duvar | 4 |
| 06-10 | Buz ve karanlık köşe: donmuş aynayla kestirme | karanlık köşe, buz ×2, ayna ×2, duvar | 7 |
| 06-11 | Döner ayna ve iki kaynak: bitki parlak, Sisli yumuşak ister | ışık yoğunluğu, uyuyan bitki, Sisli, döner ayna, ayna ×2, duvar | 4 |
| 06-12 | Bitki, Sisli ve uyuyan köşe aynı odada | ışık yoğunluğu, uyuyan bitki, Sisli, karanlık köşe, ayna ×3, duvar | 5 |
| 06-13 | Prizma, mavi cam ve sis; Sisli kolun ucunda | ışık yoğunluğu, Sisli, prizma, cam, ayna ×3, sis | 6 |
| 06-14 | Prizma, karanlık köşe ve Sisli: her kola doğru ışık | ışık yoğunluğu, Sisli, karanlık köşe, prizma, ayna ×3, duvar | 7 |
| 06-15 | Yüzleşme: kısılan ışık, uyanmayan köşe, uyanan bitki | ışık yoğunluğu, uyuyan bitki, Sisli, karanlık köşe, prizma, döner ayna, ayna ×2, duvar | 8 |
| 07-01 | İlk sıralı kapılar: önce 1, sonra 2, sonra fener | sıralı kapı ×2, duvar | 6 |
| 07-02 | Aynalarla kapıları sırayla aç | sıralı kapı ×2, ayna ×2 | 5 |
| 07-03 | Üç kapı, tek dönen kaynak | sıralı kapı ×3, ayna, duvar | 7 |
| 07-04 | Gündüz ve gece: sarı ışık 1. kapıyı, mavi ışık 2. kapıyı açar | sıralı kapı ×2, cam ×2, ayna ×2 | 8 |
| 07-05 | Prizmanın kolları kapıları sırayla açar | sıralı kapı ×2, prizma, ayna ×2, duvar | 7 |
| 07-06 | Döner ayna kapıların sırasını tutturur | sıralı kapı ×2, döner ayna, ayna ×2, duvar | 7 |
| 07-07 | Buzu kaydırıp kapılara yeni yol aç | sıralı kapı ×2, buz, ayna ×2, duvar, sis | 9 |
| 07-08 | Kısık ışık ve kapılar: Sisli de sırasını bekler | ışık yoğunluğu, sıralı kapı ×2, Sisli, ayna ×2, duvar | 6 |
| 07-09 | Üç kapı ve uyuyan köşe | sıralı kapı ×3, karanlık köşe, ayna ×2 | 9 |
| 07-10 | Kırmızı ve mavi kapı: renkli sıra | sıralı kapı ×2, cam ×2, prizma, ayna ×2 | 10 |
| 07-11 | Parlak ışık isteyen kapı, yumuşak ışık isteyen Sisli | ışık yoğunluğu, sıralı kapı ×2, Sisli, ayna ×2, duvar, sis | 10 |
| 07-12 | Final 1 · Yolları birleştir: üç fener tek kaynaktan | prizma, ayna ×4, duvar | 6 |
| 07-13 | Final 2 · Renkleri dağıt: kırmızı ve sarı fenerler | prizma, cam ×2, ayna ×3, duvar | 5 |
| 07-14 | Final 3 · Zamanı ayarla: üç kapı sırayla | sıralı kapı ×3, döner ayna, ayna ×3 | 6 |
| 07-15 | Final 4 · Sisli için yer aç: kapılar, kısık ışık, karanlık köşe | ışık yoğunluğu, sıralı kapı ×2, Sisli, karanlık köşe, ayna ×3, duvar | 6 |

01-01..07-15 (105 seviye) dosyaları `unity/Assets/Levels/01/`..`07/` altında, par değerleri çözücüyle doğrulandı. Döner ayna seviyelerinde `optimal` sütunu, aynı yöndeki çalışan ve duran döner aynayı ayrı durum saydığı için 2 olabilir (02-02, 02-08, 02-12). Cam seviyelerinde aynı işi gören birden çok kaide/hücre olabilir (04-01: 3, 04-04: 6); bunlar giriş seviyeleri olduğu için bilerek affedici bırakıldı. Kalan seviyeler için bu tablo, `level-design` skill'i ile seviye üretilirken doldurulur. Tablo ile `Assets/Levels` her zaman senkron tutulur.

### Usta seviyeleri
Final sonrası, sadece Usta modunda ve her adada sırayla açılır (`Progression.IsLevelOpen`). Kural 7: `par ≥ 8`, en az 3 mekanik. Ada 1–2 seviyeleri yol noktalarından elle kuruldu (yılan, sütun, spiral: ışın her satırdan geçmek zorunda, kestirme yok); Ada 3–7 yerleşimleri aramayla bulundu ve çözücüyle doğrulandı. v2'de **portal ve zamanlı fener yalnızca burada** yaşar: 06-M1 portal sahnesini (`DLG_06_PORTAL`), 07-M1 saat sahnesini (`DLG_07_CLOCK`) oynatır.

| ID | Mekanikler | Par |
|---|---|---|
| 01-M1 | ayna, sis, duvar | 8 |
| 01-M2 | ayna, sis, duvar | 8 |
| 01-M3 | ayna, duvar, sis | 8 |
| 01-M4 | kaynak, ayna, sis, duvar | 10 |
| 01-M5 | ayna, duvar, sis | 9 |
| 02-M1 | ayna, döner ayna, sis | 8 |
| 02-M2 | ayna, döner ayna, duvar | 8 |
| 02-M3 | ayna, döner ayna, sis | 8 |
| 02-M4 | kaynak, ayna, döner ayna, sis, duvar | 8 |
| 02-M5 | döner ayna, ayna, duvar | 8 |
| 03-M1 | prizma, ayna, döner ayna, sis | 8 |
| 03-M2 | ayna, prizma, döner ayna, sis | 8 |
| 03-M3 | döner ayna, prizma, ayna, duvar | 9 |
| 03-M4 | ayna, döner ayna, prizma, duvar | 9 |
| 03-M5 | ayna, döner ayna, prizma, duvar | 10 |
| 04-M1 | ayna, döner ayna, prizma, cam | 10 |
| 04-M2 | prizma, ayna, döner ayna, cam | 10 |
| 04-M3 | prizma, döner ayna, ayna, cam | 10 |
| 04-M4 | prizma, ayna, cam, duvar | 10 |
| 04-M5 | ayna, prizma, cam, duvar | 11 |
| 05-M1 | buz, ayna, prizma, cam, duvar | 9 |
| 05-M2 | ayna, buz, prizma, cam | 9 |
| 05-M3 | ayna, buz, prizma, cam | 10 |
| 05-M4 | buz, ayna, prizma, döner ayna | 10 |
| 05-M5 | buz, ayna, prizma, döner ayna, duvar | 10 |
| 06-M1 | ayna, prizma, portal | 8 |
| 06-M2 | portal, ayna, prizma | 8 |
| 06-M3 | ayna, portal, buz, prizma | 9 |
| 06-M4 | ayna, portal, prizma, buz | 9 |
| 06-M5 | buz, ayna, portal, prizma, duvar | 9 |
| 07-M1 | ayna, döner ayna, prizma, buz, portal, zamanlı fener, duvar | 9 |
| 07-M2 | buz, ayna, portal, döner ayna, prizma, zamanlı fener, duvar | 9 |
| 07-M3 | ayna, buz, döner ayna, portal, prizma, zamanlı fener, duvar | 9 |
| 07-M4 | döner ayna, ayna, buz, portal, prizma, zamanlı fener, duvar | 9 |
| 07-M5 | ayna, prizma, buz, portal, döner ayna, zamanlı fener, cam | 10 |

07-M5 çözücüde ~130 bin durum tarıyor (sınır 200 bin); cihazdaki canlı ipucu bu seviyede yavaş olabilir, Faz 2'de ölçülmeli.

## Doğrulama hattı
1. Tasarımcı JSON'u yazar (`par` alanını boş ya da tahmini bırakır).
2. Doğrulayıcı çözücüyü çalıştırır. Üç giriş noktası aynı Core kodunu kullanır:
   - Unity'siz: `dotnet run --project tools/level-validator` (par yazmak için `-- --write`)
   - Editör: **Lumo → Levels → Validate All (and Write Par)**
   - Batchmode: `-executeMethod Lumo.Editor.LevelValidator.ValidateAllCli [-writePar]`

   Kontroller:
   - Çözülebilir mi? Değilse hata.
   - Minimum hamle → `par` yazılır.
   - Alternatif çözüm sayısı raporlanır (çok fazla alternatif = seviye fazla kolay olabilir).
3. CI'da `Lumo.Core.Tests.LevelCorpusTests` (`dotnet test tools/core-tests`) tüm seviyeleri tekrar çözer; `par` eksik ya da uyuşmazsa, başlangıç durumu zaten çözülmüşse veya dosya adı id ile uyuşmazsa build kırılır.
4. Functions tarafında aynı JSON `functions/levels/` altına kopyalanır (build adımı), `submitScore` buradan okur.

### Seviye üretimi (Ada 6–7)
Ada 6 ve 7'nin hikaye seviyeleri `tools/level-gen` ile üretildi: her seviyenin kısa bir spesifikasyonu var (boyut,
parça listesi, par aralığı, "neyi kanıtlamalı"). Üretici sabit tohumla rastgele yerleşimler dener, her birini Core'un
çözücüsüyle çözer ve şunları sağlayanlar arasından en iyisini yazar: par aralıkta, en fazla 2 en kısa çözüm, oyuncunun
oynatabildiği parçaların (en fazla biri hariç) hepsi çözümde kullanılıyor, ve seviyenin mekaniği gerçekten gerekli
(`dim`: çözüm ışığı kısıyor; `order`: kapılar en az iki farklı hamlede açılıyor; `shade`: karanlık köşeler kaldırılınca
seviye kısalıyor). Başlangıçta zaten açık kapı olan yerleşimler atılır.
```
dotnet run --project tools/level-gen                  # bütün spesifikasyonlar
dotnet run --project tools/level-gen -- 07-15 --budget=240
```
Üretilen dosya elle iyileştirilebilir; doğrulayıcı onu her seviye gibi denetler. Ada 1–5 seviyeleri elle tasarlandı ve
yatay ekrana `tools/landscape/rotate.py` ile döndürüldü.

## Kıvılcım yerleştirme
`dotnet run --project tools/level-validator -- --sparks` kıvılcımı olmayan her seviyeye bir tane koymayı dener
(`LevelCorpus.ChooseSpark`): boş hücre, başlangıçta yanmıyor, en kısa çözümün hiçbir adımında ışın geçmiyor ama en
fazla 4 hamlede bir ışın oraya ulaşabiliyor (`Solver.SparkReach`); 2 hamle uzaklıktaki hücreler tercih edilir. Basit
seviyelerde ışının gidebileceği başka yer olmadığından kıvılcım yoktur: ilk çalıştırmada 140 seviyenin 49'una kondu
(14'ü Usta). Doğrulayıcı kıvılcımı denetler (ızgarada, parçanın üstünde değil, 4 hamlede ulaşılabilir, başta sönük).
JSON: `"spark": { "x": 3, "y": 2 }`, `par`'ın hemen altında.

## Günlük bulmaca üretimi
**v2 (uygulanan):** `DailyPuzzle.Generate(tarih)` geriye doğru kurar: kenardaki kaynaklardan lambalara, her dönüşte bir
ayna olan ışık yolları çizilir; sonra aynalar bozulur (her biri ¾ olasılıkla ters çevrilir, birkaçı dönen aynaya döner),
yollardan uzağa yem ayna, duvar ve sis konur. Çözücü süzer: çözülebilir, başta çözülü değil, par günün aralığında, en kısa
çözümle aynı sonuca giden yapılandırma ≤ 3. Birkaç adaydan par × 10 − gevşeklik × 4 + yayılım puanı en yüksek olan seçilir;
şanssız bir tohumda aralık gevşetilir, yani her gün bir bulmaca vardır. Bir yıllık test: her gün çözülebilir, günler
tekrarlanmaz, en yavaş gün masaüstünde < 1 sn (ortalama ~30 ms). Gün/zorluk: Pzt–Sal 7×5 tek yol, Çar–Per 7×5 iki yol,
Cum–Cmt 8×5 iki yol + dönen ayna, Pazar 9×6 iki uzun yol + dönen ayna.

**Plan (online):**
- **Faz 3:** 365 adet elle tasarlanmış + doğrulanmış seviye havuzu, Firestore'a rastgele sırayla takvimlenir.
- **Sonrası:** Prosedürel üretici (rastgele yerleşim → çözücü → par 4–9 aralığı ve "ilginçlik" skoru filtresi), insan onayından sonra havuza eklenir.
