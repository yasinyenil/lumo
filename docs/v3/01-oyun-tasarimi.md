# v3 · 01 · Oyun Tasarımı

## Çekirdek döngü
```
Keşfet (yürü, koş) → İz sür (ışıkla ipucu bul) → Çöz (dünya bulmacası / Fener Odası)
      ↑                                                        ↓
Yeni bölge açılır ← Adalıya yardım et ← Birleştir (atölye) ← Topla
```
Bir tur 3–5 dakika. Ada döngüsü: 3–4 bölge → ana tarif → ada feneri yanar → kristal parçası → Bay Kabuk yeni adaya taşır.

## Kamera ve kontroller (yatay, iki başparmak)
| Girdi | Eylem |
|---|---|
| Sol yarı: yüzen çubuk | Yürü. Çubuk %80'in ötesinde: **koş** (otomatik, düğme yok) |
| Sağ alt: **Işık** düğmesi | Dokun: feneri aç/kapat. Basılı tut + sürükle: ışığı nişanla |
| Sağ alt: bağlam düğmesi | Yakındaki şeye göre ikon değişir: konuş, al, it, gir, birleştir |
| Sağ üst: Defter | Görevler, ipuçları, tarifler, ada haritası |

- **Kamera:** Cinemachine takip, sabit 3/4 açı, otomatik. Oyuncu kamerayı yönetmez; dar yerlerde ve bulmacalarda kamera
  kendisi çerçeveler. İki parmakla yakınlaştırma isteğe bağlı.
- **Dokun-yürü** (erişilebilirlik, tek el): zemine dokun, Lumo oraya gider; nesneye dokun, gidip etkileşir.
- **Koşma** yalnızca hızdır: dayanıklılık çubuğu, yorgunluk yok. Lumo koşarken arkasında ışık izi bırakır.
- **Düşmek yok:** kenarlar görünmez korkulukludur; suya giren Lumo son güvenli noktaya "pıt" diye döner.
- Hareket hedefi: yürü 3 m/sn, koş 5,5 m/sn, 0,15 sn'de hızlanır. His, playtest ile ayarlanır.

## Fener: ışığın fiilleri
Her ada bir fiil ekler; öncekiler kalır. v2 mekaniklerinin dünyadaki karşılığıdır, böylece Fener Odaları öğretilen şeyi
tekrar eder.

| Ada | Fiil | Dünyada ne yapar | v2 karşılığı |
|---|---|---|---|
| 1 Kırmızı Mercan | **Aydınlat** | Gizli izleri, işaretleri, çatlakları gösterir; uyuyan mercanı açar | Kaynak, fener |
| 1 | **Yansıt** | Aynalara tutulan ışık seker; uzaktaki düğmeyi yakar | Ayna |
| 2 Turuncu Hasat | **Zamanla** | Dönen değirmen aynası doğru anda ışığı geçirir (bekle, sonra tut) | Döner ayna |
| 3 Sarı Kum | **Böl / Odakla** | Prizma ışığı ikiye böler; mercek ışığı toplar ve ısıtır (güneş fırını) | Prizma |
| 4 Yeşil Orman | **Renklendir** | Fenere takılan cam ışığı boyar; renkli çiçek kendi rengini ister | Renk camı |
| 5 Mavi Buzul | **Isıt** | Parlak ışık buzu eritir, kısık ışık dondurulmuş köprüyü korur | Buz bloğu |
| 6 Lacivert Mağara | **Kıs** | Kısık ışıkta ürkek canlılar yaklaşır; ateş böcekleri yol gösterir | Yoğunluk |
| 7 Mor Saat Kulesi | **Sırala** | Kapılar doğru sırayla aydınlanınca açılır | Sıralı kapı |

Kurallar: ışık dünyada 45° adımlarla kenetlenir (okunur, parmakla nişan kolay); ışığın bir enerji ölçeri yoktur;
ışık hiçbir canlıya zarar vermez, yalnızca rahatsız eder (Sisli geri çekilir).

## İpucu sistemi: doğru yolu bulmak
Her bölgenin çıkışı bir **iz zinciri**yle bulunur: 3–5 ipucu, her biri bir sonrakine götürür.

| Tür | Örnek | Nasıl okunur |
|---|---|---|
| **İz** | Kumda ayak izi, ıslak pati izi | Yalnız ışık altında parlar; yön gösterir |
| **İşaret** | Kayadaki sembol, kapıdaki aynı sembol | Eşleştirilir; Defter çizer |
| **Resimli not** | Yırtık mektup parçası, çocuk çizimi | Yazı gerektirmez; parçalar birleşince yer gösterir |
| **Canlı** | Ateş böceği, kuş, Kıskaç | Doğru yöne uçar ya da bakar; ışığa tepki verir |
| **Ses + ışık** | Uzaktan çan, aynı anda yanıp sönen parıltı | Ses tek başına ipucu olmaz, hep görsel eşi vardır |

Kurallar:
- Her yol ayrımında doğru yön **en az iki farklı türde** ipucuyla işaretlidir.
- Yanlış yol çıkmaz değil, kısa bir **ödüllü sapaktır** (toplanabilir, yan tarif malzemesi), sonra geri döner.
- Bulunan her ipucu **Defter**'e resim olarak düşer; Defter "sıradaki iz" için yön oku verebilir.
- Yardım merdiveni (Nine Tüla'nın sesi): 1) "Işığını şuraya tut" bölge parlatması, 2) Lumo'nun ayağından çıkan ışık izi,
  3) Hikâye modunda Lumo bir sonraki ipucuna kendisi yürür. Hikâye'de 30 sn takılınca 1. kademe kendiliğinden gelir.

## Bulmacalar: üç sınıf
| Sınıf | Süre | Nerede | Kural kaynağı |
|---|---|---|---|
| **Dünya bulmacası** | 1–2 dk | Yolda: ayna çevir, kutu it, köprü büyüt, renk eşle | `Lumo.Core.World` (durum makinesi, doğrulanabilir) |
| **Fener Odası** | 3–5 dk | Adaya dağılmış taş odalar; girince kamera tahtaya iner | Mevcut `Lumo.Core` (v2 seviyeleri, değişmeden) |
| **Atölye** | 3–6 dk | Her adanın merkezindeki tezgâh | `Lumo.Core.Craft` |

Fener Odaları: zorunlu 5 oda bölge kapılarını açar; isteğe bağlı 10 oda yan yollarda, yıldız ve kristal tozu verir.
Oda içi arayüz, ipucu, par ve yıldız v2 ile aynıdır.

## Atölye: bir araya gelince yeni bir şey
Her adanın bir **ana tarifi** vardır; bitince adanın sorunu çözülür ve dünya gözle görülür biçimde değişir.

Akış:
1. **Tarif kartı** bulunur: resimli, bazı yuvaları boş ("? + ? + portakal"). Boş yuvaların ipuçları dünyadadır.
2. **Topla:** malzemeler adadan toplanır (ağaçtan düşür, ışıkla olgunlaştır, adalıdan al, küçük bulmacayla kazan).
3. **Birleştir:** tezgâhta malzemeleri yuvalara sürükle, sonra 2–4 adım: **kes · sık · karıştır · dök · ışıkla pişir**.
   Her adım tek bir büyük, tatmin edici harekettir; süre ve hassasiyet puanı yoktur.
4. **Sonuç büyüktür:** ev boyunda bardak, üç katlı pasta. Adalılar toplanır, sahne oynar, yeni bölge açılır.

Yanlış birleşim hata vermez: **Tuhaf Karışım** çıkar (mor köpüklü çorba, zıplayan jöle), Lumo güler, karışım albüme
bir çıkartma olarak girer. 14 yan tarif ve bütün tuhaf karışımlar koleksiyondur.

| Ada | Ana tarif | Malzemeler | Işığın rolü | Dünyadaki sonuç |
|---|---|---|---|---|
| 1 | **Mercan Çayı** | Deniz yosunu + sıcak su | Suyu ısıt | Nine Tüla'nın ocağı yanar; atölye açılır (öğretici) |
| 2 | **Dev Meyve Suyu** | Portakal + havuç + bal | Meyveyi olgunlaştır | Kuruyan değirmen çarkı döner, hasat şenliği başlar |
| 3 | **Güneş Pastası** | Hurma + un + yumurta | Mercekle güneş fırınını yak | Hızlı'nın kayıp mektuplarını getirenlere ikram; postane açılır |
| 4 | **Gökkuşağı Boyası** | Kırmızı + sarı + mavi çiçek | Renkleri karıştır | Solmuş orman yeniden boyanır, gizli patika görünür |
| 5 | **Sıcak Kakao** | Kakao + süt + kar şekeri | Isıt ama taşırma (kıs) | Kar ve Tane'nin donan köprü bekçileri ısınır |
| 6 | **Yumuşak Fener** | Ateş böceği ışığı + sis camı + ip | Kısık ışıkla doldur | Sisli'nin gözlerini acıtmayan ilk ışık |
| 7 | **Alacakaranlık Saati** | Yedi kristal parçası + Sisli'nin sisi | Yedi rengi sırayla ver | Final: ışık ve karanlık birlikte |

## Ada oyunları (oyun içinde oyun)
Her adada tarifin bir malzemesini veren, tekrar oynanabilen küçük bir oyun. Refleks istemez, kaybedilmez.

| Ada | Oyun | Özü |
|---|---|---|
| 1 | Kıskaç'la Saklambaç | Işığı tut, saklanan yengeçleri bul |
| 2 | Hasat Arabası | Meyveleri doğru sepete taşı, en kısa yolu seç |
| 3 | Postacı Turu | Mektupları resimli adreslere dağıt (yol bulma) |
| 4 | Renk Bahçesi | Işık renklerini karıştırıp çiçek açtır |
| 5 | Buz Kızağı | Kaydır ve dur: v2 buz bloklarının büyük hali |
| 6 | Ateş Böceği Şarkısı | Işık dizisini hatırla ve tekrarla (kendi hızında) |
| 7 | Dişli Ustası | Dişlileri yerleştir, saat çalışsın |

## Ada yapısı (şablon)
```
İskele → Köy (merkez: atölye, Nine Tüla noktası, kayıt) → Bölge A → Bölge B → Bölge C → Fener Tepesi
```
- Bölge kapısı = zorunlu Fener Odası ya da iz zincirinin sonu. Her bölgede 1–2 zorunlu oda, 2–3 isteğe bağlı oda,
  1 dünya bulmacası, 1 malzeme, 3–5 toplanabilir.
- Köye dönüş kısayolları ilerledikçe açılır (köprü iner, kapı içeriden açılır): geri yürümek sıkmaz.
- Ada bitince serbest dolaşım kalır; eksik odalar ve toplanabilirler Defter haritasında işaretlenir.

## İlerleme ve ekonomi
| Şey | Nereden | Ne işe yarar |
|---|---|---|
| Kristal parçası (7) | Ada feneri | Hikâye ilerlemesi |
| Yıldız | Fener Odaları | Usta odalarının kapısı (yalnız Usta modu) |
| Kristal tozu | Odalar, toplanabilirler, ada oyunları | Kostüm, kıyı süsleri (v2 ile aynı) |
| Malzeme | Dünya | Tarifler; tükenmez, yeniden toplanır |
| Çıkartma | Tarifler, tuhaf karışımlar, görevler | Albüm |

Envanter sınırsızdır ve yalnız resimlidir. Kayıt otomatik: her bölge girişi, her çözüm, her birleştirme.

## Modlar
| | Hikâye | Macera | Usta |
|---|---|---|---|
| İz yardımı | Kendiliğinden, 3 kademe | İstenince, 2 kademe | Kapalı (Defter yine tutar) |
| Fener Odaları | Zorunlu odalar atlanabilir | Normal | Hamle + süre, yıldız kapısı, Usta odaları |
| Dokun-yürü | Varsayılan açık (13 yaş altı) | Seçmeli | Seçmeli |

## Güvenlik ve erişilebilirlik kuralları (değişmez)
Serbest metin yok, sohbet yok, kişisel veri yok; korkutucu kovalamaca, karanlıkta sıçratma yok. Karanlık bölgelerde
Lumo'nun kendi parıltısı hep yeterli görüşü verir. Ayrıntı: [03](03-ui-ux.md), `docs/10`.

## v2'den kalanlar
`Lumo.Core` ışın kuralları, 140 seviye, çözücü, ipucu, Günlük Işık (Köy'deki günlük tahtası olur), kostümler,
Lumo'nun Kıyısı, albüm, Atölye editörü (Köy'de "Kendi Odan"), Gece Bulmacaları (Ada 6 gece odaları).
