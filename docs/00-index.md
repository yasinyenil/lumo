# Lumo ve Kayıp Alacakaranlık · Doküman Dizini

Her yaştan oyuncu için, Android + iOS, yatay ekran, düşük poligonlu 3D (URP), offline-first, hikaye odaklı ışık bulmacası macerası.
Önceki çalışma adı: *Lumo ve Sönen Fenerler* (v1).
**Yığın:** Unity 6 LTS (C#) · Firebase · GitHub Actions + GameCI

> **v3 yön değişikliği (plan, onay bekliyor):** oyun, yürüyerek keşfedilen bir ışık macerasına dönüşüyor (yürü, koş,
> ışıkla iz sür, bulmaca çöz, atölyede birleştir). Plan: **[v3/00-ozet.md](v3/00-ozet.md)**. Aşağıdaki dokümanlar
> v2'yi anlatır; çelişkide v3 geçerlidir.

## Dokümanlar
| # | Doküman | İçerik |
|---|---|---|
| 01 | [Vizyon](01-vizyon.md) | Pitch, hedef kitle, tasarım sütunları, rakipler, başarı ölçütleri |
| 02 | [Hikaye ve Dünya](02-hikaye.md) | Işıkadalar, karakterler, 7 ada olay örgüsü, sinematikler |
| 03 | [Diyalog Senaryosu](03-diyalog-senaryosu.md) | Ses tonu, loc anahtarları, Ada 1 tam senaryo, sahne iskeleti |
| 04 | [Oyun Tasarımı (GDD)](04-oyun-tasarimi-gdd.md) | Mekanikler, modlar, yıldız/skor, ipucu, ekonomi, başarımlar |
| 05 | [Seviye Tasarımı](05-seviye-tasarimi.md) | JSON şeması, kurallar, zorluk eğrisi, seviye tablosu, doğrulama |
| 06 | [Teknik Mimari](06-teknik-mimari.md) | Yığın, katmanlar, klasörler, Core tipleri, servisler, kayıt/senkron |
| 07 | [Online Altyapı](07-online-backend.md) | Firestore modeli, Functions, anti-cheat, Rules, Remote Config |
| 08 | [UI/UX ve Erişilebilirlik](08-ui-ux-erisilebilirlik.md) | Ekran akışı, etkileşim, erişilebilirlik, ebeveyn kapısı |
| 09 | [Sanat ve Ses](09-sanat-ses.md) | Stil, paletler, asset listesi, müzik, SFX |
| 10 | [Çocuk Güvenliği ve Gizlilik](10-cocuk-guvenligi-gizlilik.md) | Yaş kapısı, veri envanteri, mağaza politikaları |
| 11 | [Monetizasyon](11-monetizasyon.md) | Ürünler, etik kurallar, gelir tahmini |
| 12 | [Yol Haritası](12-yol-haritasi.md) | Fazlar, görev listeleri, kabul kriterleri, riskler |
| 13 | [Test ve QA](13-test-qa.md) | Test piramidi, senaryolar, cihaz matrisi, playtest |
| 14 | [Yayın ve Store](14-yayin-store.md) | Build, imzalama, CI/CD, store kontrol listeleri |

## Sayılarla oyun
- 7 ada × 15 seviye = **105 hikaye seviyesi** + 35 Usta seviyesi
- 3 zorluk modu (Hikâye / Macera / Usta); oyun modları Hikaye ve Aile (Günlük, Haftalık, Düello online açılınca; Editör*)
- 4 ana karakter: Lumo, Nine Tüla, Bay Kabuk, Sisli
- Diller: TR + EN (lansman)

\* Editör yayın sonrası.

## Karar günlüğü
| Tarih | Karar | Gerekçe |
|---|---|---|
| 2026-10-26 | Tür: ışık yönlendirme bulmaca-macera | Her yaşa okunabilir, kısa oturum, leaderboard'a uygun |
| 2026-10-26 | Motor: Unity 6 LTS (C#) | Android + iOS olgunluğu, ekosistem |
| 2026-10-26 | Backend: Firebase | Auth + Firestore + Functions tek pakette, ücretsiz katmanla başlangıç |
| 2026-10-26 | Asıl leaderboard Firebase'de, Game Center / Play Games sadece ayna | Platformlar arası tek sıralama, sunucu tarafı doğrulama |
| 2026-10-26 | Monetizasyon: ücretsiz + tek seferlik "Tüm Adalar" | Aile dostu, Families politikası uyumu |
| 2026-10-26 | App Store Kids kategorisine girilmez | Analitik ve dış bağlantı kısıtları; 4+ genel kategori |
| 2026-10-28 | Döner ayna gerçek zamanlı değil, oyuncunun her hamlesinde bir kez döner (tik); dokunmak durdurur/başlatır | Simülasyon deterministik kalır, par/leaderboard adil olur, çocuktan refleks beklenmez (`04`, `05`) |
| 2026-10-28 | Prizma yalnızca sapından gelen ışığı böler, diğer yönler engellenir | Yön okunur kalır (T şekli), 4 durum anlamlı olur, çözücü sonsuz döngüye girmez (`04`) |
| 2026-10-28 | Renk camı ışını camın rengine boyar; renkler fenerde birleşir, renkli fener tam rengini ister | Filtre fiziği yerine "boya" çocuk için okunur; birleşimi tek noktada tutmak simülasyonu basit tutar (`04`) |
| 2026-10-28 | Cam serbestçe taşınır, ama seviyede kaide varsa sadece kaidelere | Her hücre hedef olunca 2–3 camlı seviyelerde çözücü (ve cihazdaki canlı ipucu) patlıyor; kaide çocuğa bırakma yerini de gösterir (`04`, `05`) |
| 2026-10-28 | Buz bloğu donmuş ayna taşıyabilir ya da düz (ışığı durduran) olabilir; her parçaya ve kenara çarpıp durur | Kaydırma tek başına ışını etkilemez; donmuş ayna konumu bulmacanın kendisi yapar, düz buz durdurucu ve engel olur (`04`, `05`) |
| 2026-10-28 | Zamanlı fener ve "bekle" düğmesi döner aynayla aynı hamle-tiki kullanır; bekle sadece zamanlı fenerli seviyelerde | Tek saat modeli: deterministik, çözücüye uygun; önceki adaların par'ları değişmez (`04`, `05`) |
| 2026-10-28 | Portal varsayılan sabit; `fixed: false` olan cam gibi taşınır | GDD'deki "bazı portallar taşınabilir" kuralı, cam/kaide altyapısını yeniden kullanır (`04`) |
| 2026-10-28 | Metinler Unity Localization paketi yerine `Assets/Localization/Tables/*.txt` (sekmeyle ayrılmış, TR + EN) tablolarında; anahtarlar aynı | Paket tabloları editörde üretilen GUID'li asset'ler, Unity'siz üretilip test edilemez; düz tablo `dotnet test` ile kural 6'yı (eksik çeviri, koddaki anahtarlar) denetler. Pakete geçiş mekanik bir dönüşüm (`06`) |
| 2026-10-28 | Faz 2 ekranları UI Toolkit öğeleriyle C#'ta kuruluyor (UXML/USS yerine kod içi stil); ekran mantığı motor bağımsız `Lumo.Game.Flow`'da | Unity'siz derlenip test edilebilir; tema ve panel ayarlarını editör menüsü üretir. Görsel tasarım netleşince UXML/USS'e taşınabilir (`06`, `08`) |
| 2026-10-28 | v2: oyunun adı "Lumo ve Kayıp Alacakaranlık"; hikaye kristali bir denge sistemi olarak yeniden kurar, final sistemi yeniden tasarlamaktır | Mesaj (herkese yer açmak) oyuncunun hamlesiyle yaşanır; Sisli sorumluluk alır, eski düzen de kusursuz değildir (`01`, `02`, `03`) |
| 2026-10-28 | Ekran yatay (landscape); 140 seviye çeyrek tur saat yönünde döndürüldü | Işın, ayna ve hedefler aynı anda görünür. Döndürme el yönünü korur, par'lar değişmez; transpoze kullanılmaz çünkü saat yönündeki dokunuşları ters çevirir (`04`, `05`) |
| 2026-10-28 | Işık yoğunluğu: kaynağın durumu yön + kısma adımı; `Dim` hamlesi parlak → yumuşak → kısık → parlak; bölünme ve yansıma yoğunluğu değiştirmez | Ada 6'nın teması "ışığı gerektiğinde kullanmamak" oynanışın kendisi olur; parlak kaynağın durumu eskisiyle aynı kaldığı için eski seviyeler, hint'ler ve skorlar etkilenmez (`04`, `05`) |
| 2026-10-28 | Yeni hedefler: uyuyan bitki (`needs: bright`), Sisli (ışık ister ama en fazla yumuşak, ışığı durdurur), karanlık köşe (en fazla kısık); yalnız karanlık köşeli seviye geçersiz | Sisli'ye yaklaşmanın yolu ışığı yumuşatmaktır; yanlış deneme ceza değil, sadece çözülmemiş durumdur (`02`, `04`) |
| 2026-10-28 | Sıralı kapı: hamle sonunda, ışık alan ve küçük numaralıların hepsi açık olan kapı açılır ve açık kalır; aynı anda ışık alanlar birlikte açılır | Ada 7'nin "doğru sırayı kur" fikri deterministik ve çözücüye uygun; sıranın yanlışı hiçbir şeyi bozmaz (`04`) |
| 2026-10-28 | Portal ve zamanlı fener hikayeden Usta Adaları'na taşındı; Ada 6–7 hikaye seviyeleri `tools/level-gen` ile çözücü süzgecinden üretildi | Tasarımın ada-mekanik tablosuna tam uyum; üretici her seviyede par'ı, tek çözümlülüğü ve yeni mekaniğin gerçekten gerektiğini denetler (`05`) |
| 2026-10-28 | Üç mod: Hikâye (eski Keşif) / Macera (yeni, 13+ varsayılanı) / Usta; leaderboard'a yalnız Usta, yıldız kapısı yalnız Usta | Küçük çocuk hikayeyi yaşar, deneyimli oyuncu zorluk seçer, ikisi de aynı hikayeye erişir (`04`) |
| 2026-10-28 | v2'de online özellikler kapalı (`online_enabled = false`); Functions, Rules ve TS simülasyonu güncel tutulur | İlk sürümde hesap, canlı servis ve bulut ekonomisi gereksiz karmaşıklık; talep olursa açılır (`07`) |
| 2026-10-28 | Açık dünya yürüyüşü yok: harita + hikaye sahneleri + ızgara bulmacalar korunur | Mobilde kontrol kolay, hikaye sıkı, mevcut 140 seviye korunur (`02`) |
| 2026-10-28 | UI baştan, profesyonel görünüm: USS stil sayfası (belirteçler, geçişler), Inter (OFL), Painter2D ile çizilen ikon ve sahneler, tema `Button`'ı yerine `Tap`; yatay harita + ada paneli, araç çubuklu HUD | Önceki satır içi stilli arayüz yetersizdi; görüntü dosyası olmadan keskin ve tutarlı bir görünüm, sanat gelince sadece çizimler değişir (`06`, `08`) |
| 2026-10-29 | Görsel yön düşük poligonlu 3D (URP 17, Cinemachine); sulu boya 2D değil | Kullanıcının referans görselleri ve 3D brief'i; modeller koddan üretilebiliyor (`Props`), sanatçı modelleri aynı sahne yapısına girer (`06`, `09`) |
| 2026-10-29 | Kurallar ızgarada kalır, 3D yalnız sunum: bulmaca adanın düzlüğünde kurulur, `LightRaySolver` Core'un `BeamTracer`'ını kullanır | Par, çözücü, ipucu, sim-parity ve 140 seviye korunur; serbest açılı ışın deterministikliği ve sunucu doğrulamasını bozardı (`04`, `06`) |
| 2026-10-29 | Tek sahne, yedi ada birlikte; tek palet atlası + tek materyal, adada static batching, mercanlarda GPU instancing, güneş Baked + light probes, gölge yok | Mobil bütçesi (< 40 draw call, < 15k üçgen) ve harita-seviye arası kesintisiz kamera geçişi (`06`) |
| 2026-10-29 | Arayüz sıcak kâğıt temasına geçti, yazı tipi Baloo 2 (OFL); Fredoka Türkçe ğ/ş/İ içermediği için kullanılmadı | "Çok daha profesyonel ve şirin" isteği ve referans görsellerdeki kart dili (`08`) |
| 2026-10-29 | 60 FPS hedefi ve yalnızca aşağı inen uyarlanır kalite (`FrameBudget`); renkli parçalarda MaterialPropertyBlock değil kendi materyali | Unity mobilde varsayılan 30 FPS; SRP Batcher MPB ile bozulur, materyal başına maliyet SRP Batcher'da düşük (`06`) |
| 2026-10-29 | Yer tutucu sesler koddan üretilir (`Synth`), ışık rengi = pentatonik nota; tween ve haptik için SDK yok | Lisans/indirme yok, çocuk kulağı için −6 dBFS testle korunur; yeni SDK docs/10 yükü getirmez (`09`, `08`) |
| 2026-10-30 | Günlük bulmaca v2'de offline: cihazda tarihten üretilir (SplitMix64 + çözücü), Ada 1–2 mekanikleri, 02-05'ten sonra | Online kapalıyken de her gün yeni içerik ve geri dönüş sebebi; herkes aynı bulmacayı alır, sonradan leaderboard'a bağlanabilir (`04`, `05`) |
| 2026-10-30 | Kristal tozunun harcama yerleri: 4 kostüm ve "Lumo'nun Kıyısı" süsleri; her kurtarılan ada kıyıya bir hatıra bırakır; v2'de satın alınamayan paket kostümleri gösterilmez | Para ödemeden ulaşılan yol (`11`) ve ada ilerlemesine bağlı, ölçüsü belli bir meta; çocuğa ulaşamayacağı ürünü göstermemek (`10`) |
| 2026-10-30 | Mağaza yapılana kadar Ada 3–7 herkese açık (`store_enabled` = false) | v2'de satın alma yok; kilit 2. adadan sonra oyunu bitiriyordu (`11`, `07`) |
| 2026-10-30 | Bir cihazda en fazla 4 oyuncu | Aile Modu 2–4 profil; ekran tek sıraya sığar (`04`) |
| 2026-10-31 | Kıvılcım denemenin herhangi bir anında ışın geçince sayılır (yalnızca çözüm anında değil); en kısa çözüm yolunun dışına konur | Çoğu seviyede çözülmüş durum tek bir ışın yolu verir, "çözüm anında" kuralıyla kıvılcım neredeyse hiç konamıyordu; keşfi ödüllendirir, par'ı değiştirmez (`04`, `05`) |
| 2026-10-31 | Gece Bulmacaları yeni kural getirmez: Ada 6 mekanikleriyle 8 seviye (`06-N*`), final sonrası her modda, leaderboard'sız | Kural değişikliği sim-parity ve sunucu işi doğururdu; Sisli'nin "gerektiği kadar ışık" teması mevcut mekaniklerle anlatılıyor (`04`) |
| 2026-10-31 | Atölye yalnız yerel ve ödülsüz: paylaşım yok, isim yazma yok, tasarım oynamak yıldız/toz vermez | Çocuk güvenliği (`10`: serbest içerik ve paylaşım yok) ve ekonomiyi kendi kolay seviyeleriyle şişirmeyi önlemek (`04`) |
| 2026-10-31 | Renk körlüğü için 3D dünyaya daltonize kanal karıştırıcı; GameApp ekranlara göre partial dosyalara bölündü | Şekil işaretlerine ek olarak ışın renklerinin kendisini ayırt etmek (`08`); 1800 satırlık tek dosya bakımı zorlaştırıyordu (`06`) |
| 2026-11-11 | v3 (plan): ana oynanış yürüyerek keşif; "Açık dünya yürüyüşü yok" (2026-10-28) kararı geri alındı. Adalar 3–4 bölgeli sınırlı alanlar, tam açık dünya değil | Kullanıcı isteği: yürüme, koşma, ışıkla ipucu takibi, bulmaca ve birleştirme oyunları (`v3/00`, `v3/01`) |
| 2026-11-11 | v3: ızgara bulmacalar "Fener Odaları" olarak dünyaya yerleşir; ışın kuralları, 140 seviye, TS portu ve sim-parity değişmez | v2 yatırımı korunur; sunucu doğrulaması ve par aynı kalır (`v3/01`, `v3/04`) |
| 2026-11-11 | v3: kural Core'da (görev, ipucu, tarif, envanter; ayrık olaylar), hareket Game'de (gerçek zamanlı) | Kural 1 korunur: kare hızı ve fizik oyun durumunu etkilemez, içerik `WorldSolver` ile doğrulanır (`v3/04`) |
| 2026-11-11 | v3: atölye tarifleri (ada başına bir ana tarif), yanlış birleşim hata değil "Tuhaf Karışım" koleksiyonu; düşman, can, süre yok | "Bir araya gelince yeni bir şey olur" teması oynanışta; kaybetmek yok (`v3/01`, `v3/02`) |
| 2026-11-11 | v3: yeni tasarım sistemi "Alacakaranlık" (belirteçler, UXML + USS bileşenler, galeri sahnesi), sade HUD, Defter | "Gerçekten profesyonel arayüz" isteği; satır içi stil ve ekran başına özel çizim bakımı zorlaştırıyordu (`v3/03`) |
| 2026-10-29 | TextMeshPro eklenmedi | Arayüz UI Toolkit'te; kendi metin motoru var, TMP gereksiz bir ikinci metin sistemi olurdu (`06`) |

Yeni kararlar bu tabloya eklenir; bir dokümanla çelişen karar alınırsa doküman da aynı PR'da güncellenir.
