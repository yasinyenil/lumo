# Lumo ve Sönen Fenerler · Doküman Dizini

Her yaştan oyuncu için, Android + iOS, offline-first, online leaderboard'lu ışık bulmacası macerası.
**Yığın:** Unity 6 LTS (C#) · Firebase · GitHub Actions + GameCI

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
- 2 zorluk modu (Keşif / Usta), 6 oyun modu (Hikaye, Günlük, Haftalık, Düello, Aile, Editör*)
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

Yeni kararlar bu tabloya eklenir; bir dokümanla çelişen karar alınırsa doküman da aynı PR'da güncellenir.
