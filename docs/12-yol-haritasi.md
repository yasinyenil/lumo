# 12 · Yol Haritası ve Görev Listesi

Toplam süre: **~30 hafta** ön üretimden global yayına (küçük ekip: 1–2 geliştirici + 1 sanatçı + yarı zamanlı ses). Haftalar takvim değil, efor tahminidir.

| Faz | Süre | Kilometre taşı |
|---|---|---|
| 0. Ön üretim | 2 hf | M0: Dokümanlar onaylı, kağıt prototip test edildi |
| 1. Prototip | 3 hf | M1: Gri kutu 10 seviye, çözücü çalışıyor, playtest yapıldı |
| 2. Dikey dilim | 4 hf | M2: Ada 1 "bitmiş kalitede" |
| 3. Online temel | 4 hf | M3: Günlük bulmaca + leaderboard staging'de |
| 4. İçerik üretimi | 8 hf | M4: 105 seviye, tüm hikaye, IAP |
| 5. Sosyal + cila | 3 hf | M5: Özellik tamam (feature complete) |
| 6. Soft launch | 3 hf | M6: KPI hedefleri tutuyor |
| 7. Global yayın | 1 hf + canlı | M7: Store'larda yayında |

---

## v3 — yürüyerek keşif (plan, onay bekliyor)
Fazlar, paketler ve kabul kriterleri: **[v3/05-yol-haritasi.md](v3/05-yol-haritasi.md)**. Onaylanınca aşağıdaki açık
v2 maddelerinden yalnız v3'te de geçerli olanlar (ses, cihaz ölçümü, sanatçı modelleri) taşınır.
- [x] v3 dokümanları (`docs/v3/00`–`05`)
- [ ] Açık kararların onayı (`v3/00`)

## v2 geçişi — "Lumo ve Kayıp Alacakaranlık" (dal `feat/v2-alacakaranlik`)
- [x] Yeni senaryo: kristal = denge sistemi, Sisli'nin sorumluluk alması, Tüla ve Kabuk yayları, sahneler 1.1–7.5, 4 aşamalı final (`02`, `03`, diyalog tablosu TR + EN)
- [x] `Lumo.Core`: ışık yoğunluğu (parlak/yumuşak/kısık, `Move.Dim`), uyuyan bitki (`needs: bright`), Sisli, karanlık köşe, sıralı kapı (`Rules.Latch`) + EditMode testleri
- [x] TS portu (`functions/src/sim`) ve sim-parity aynı kurallarla, 140 seviye
- [x] Ekran yatay: 140 seviye çeyrek tur döndürüldü (par'lar aynı), panel 1920×1080, oyuncu ayarları yalnız yatay
- [x] Ada 6 (yoğunluk/karanlık) ve Ada 7 (sıralı kapılar + final) seviyeleri yeniden üretildi (`tools/level-gen`); portal ve zamanlı fener Usta Adaları'na taşındı
- [x] Üç mod: Hikâye / Macera / Usta
- [x] UI baştan: stil sayfası, Inter yazı tipi, çizilen ikonlar ve sahneler, başlık ekranı, yatay harita + ada paneli, araç çubuklu seviye HUD'u, portreli diyaloglar, sonuç paneli, segmentli ayarlar
- [x] Online kapalı (`online_enabled = false`), kod ve Functions duruyor
- [ ] Unity'de Play ile uçtan uca deneme ve ekran görüntüleri (kullanıcı)

### v2.1 — düşük poligonlu 3D ve kâğıt arayüz
- [x] URP 17 + Cinemachine, Low/Medium/High kalite, Vulkan/Metal, ASTC, lineer renk, yatay
- [x] Low-poly kit (palet atlası, 7 ada, fener, mercan…, Lumo, yengeç, bütün bulmaca parçaları) koddan
- [x] Tek sahnede yedi ada (Environment/Puzzle/Lighting/Life/Fog), Baked güneş, light probes, occlusion culling
- [x] `LightRaySolver`, `MirrorController`, `PuzzleManager`, `IslandProgress`, `MobileCameraController`
- [x] Kâğıt temalı arayüz, Baloo 2, karakter kağıdındaki Lumo
- [x] Performans temeli: 60 FPS hedefi, uyarlanır kalite (`FrameBudget`), kare başına simülasyon/HUD/materyal işi kaldırıldı
- [x] Oyun hissi: parça tween'leri, büyüyen ışın, hedef "pop" + kıvılcım, çözülme kutlaması, kamera itişi, yıldızların tek tek düşmesi
- [x] Ses (yer tutucu, koddan): renk = pentatonik nota, ada başına katmanlı tema, efektler; Ses/Müzik/Titreşim ayarları
- [x] Haptik (iOS + Android, SDK'sız)
- [x] Günlük Işık (offline): tarihten üretilen günlük bulmaca, seri, haftalık takvim, günlük kristal tozu, `ACH_DAILY_7`
- [ ] Besteci müzikleri ve kayıtlı efektler `AudioDirector` yuvalarına; Lumo cıvıltıları; ses kaydırıcıları
- [ ] Cihazda performans ölçümü (60 FPS, < 40 draw call, < 15k üçgen, < 200 MB)
- [ ] Sanatçı modelleri ve animasyonlar (Lumo, Sisli, yan karakterler)
- [x] "Lumo'nun Kıyısı": 1. adanın batısında kumsal, 8 süs yeri; her kurtarılan adadan bir hatıra, 7 süs kristal tozuyla
- [x] Kostümler: 4 kristal tozu kostümü (Kaptan Şapkası, Çiçek Tacı, Kırmızı Atkı, Kristal Taç), bulmacada, kıyıda ve arayüzde giyilir
- [x] Opsiyonel kıvılcım görevi: 49 seviyede, araçla yerleştirilir, ilk seferde 5 toz
- [x] Atölye: yerel seviye editörü (6 yuva, 7×5, çözücü kontrolü, ödülsüz deneme)
- [x] Başarım albümü: 22 çıkartma (hikâye, yıldız, Usta, günlük, koleksiyon), haritada Albüm
- [ ] Mağaza kostümleri (Korsan … Altın Lumo) için modeller; mağaza açılınca
- [ ] Ada anıları (mektuplar, çizimler) ve tohum koleksiyonu
- [ ] Ada 5'te "fazla parlak ışık buzu çatlatır" bulmacası (şimdilik yalnızca anlatıda)
- [x] Gece Bulmacaları (Sisli rehberliğinde, final sonrası): 8 seviye, sahneler, gece görüntüsü
- [ ] Kırmızı Mercan dikey dilimi (10–15 dk, 3 ana bulmaca, CIN_00 + CIN_01) gerçek sanat ve sesle

## Faz 0 — Ön üretim (2 hafta)
- [ ] Bu doküman setini gözden geçir, `00-index.md` karar günlüğüne onayları yaz
- [ ] Kağıt prototip: kareli kağıt + ayna kartları ile 10 seviye; 2 çocuk (6–9) + 2 yetişkin ile dene
- [ ] Çalışma adının marka/alan adı kontrolü (App Store, Play, alan adı, marka tescili)
- [ ] Stil rehberi taslağı (Lumo, Nine Tüla, Ada 1 arka planı)
- [ ] Hesaplar: Apple Developer ($99/yıl), Google Play Console ($25), Unity, Firebase (3 proje), GitHub
- [ ] GitHub repo + branch stratejisi (`main` korumalı, `feat/*`), issue şablonları
**Kabul:** Kağıt prototipte çocuklar yardımsız 1-1..1-5'i çözebiliyor.

## Faz 1 — Prototip (3 hafta)
- [x] Unity projesi `unity/` altında açıldı, Input System kurulu; `ProjectSettings/`, `Packages/` commit edildi (bkz. `unity/README.md`)
- [ ] URP 2D ve Test Framework paketleri
- [x] asmdef yapısı: `Lumo.Core` (motor bağımsız), `Lumo.Game`, `Lumo.Editor`, `Lumo.Core.Tests`
- [x] `Lumo.Core`: `Board`, `Move`, ışın simülasyonu (kaynak, fener, duvar, ayna, sis), `LevelJson`
- [x] `Lumo.Core`: `Solver` (BFS), `Scoring`, `LevelValidation`
- [x] EditMode testleri: her parça tipi için ışın testleri, çözücü, skor, JSON, seviye korpusu (`dotnet test` ile geçiyor; Unity Test Runner'da henüz çalıştırılmadı)
- [ ] Core kapsam ölçümü (hedef ≥ %90)
- [x] `LevelValidator` (editör menüsü + batchmode) ve `tools/level-validator` (Unity'siz)
- [ ] Unity editöründe derlenip denendi
- [x] Gri kutu oynatıcı kodu (`Scripts/Game/Dev/LevelView.cs`) ve sahne üretici menüsü: dokun-döndür, geri al, sıfırla, ipucu, çözüldü ekranı
- [ ] Gri kutu sahnesi Unity'de oynandı
- [x] Ada 1'in 15 seviyesi (01-01..01-15) JSON, par'lar çözücüyle yazıldı
- [x] GitHub Actions: `test.yml` (dotnet Core testleri + seviye doğrulama)
- [ ] GitHub Actions: GameCI ile Unity EditMode testleri + Android geliştirme build'i (Unity lisans secret'ı gerekiyor)
- [ ] Playtest #1 (4 çocuk + 4 yetişkin), rapor `docs/playtest/` altına
**Kabul:** 10 seviye cihazda oynanıyor, CI yeşil, playtest bulguları önceliklendirildi.

## Faz 2 — Dikey dilim (4 hafta)
- [ ] Ada 1 sanatı (arka plan sisli/renkli, parçalar, Lumo + Nine Tüla + Kıskaç + Bay Kabuk rig)
- [ ] Ada 1 müzik teması (3 katman) + çekirdek SFX
- [x] Harita ekranı (7 ada, seviye düğmeleri, yıldız, kilit nedeni, Usta seviyeleri) — sanatı eksik
- [x] Diyalog sistemi (konuşan + metin, dokun-geç, bir kez oynar) + bütün adaların sahneleri ve öğretici baloncukları (duygu ikonları sanatla gelecek)
- [ ] CIN_00 ve CIN_01
- [x] Yerel kayıt, profiller (Aile Modu: çoklu oyuncu, üretilmiş takma ad), yaş kapısı
- [x] Keşif / Usta modu, ipucu (sonraki parçayı parlatır; Keşif'te 20 sn sonra kendiliğinden, Usta'da 1 ücretsiz sonra 15 toz), atlama hakkı
- [x] İpucunun 2. ve 3. kademesi (hayalet yön, adım adım oynatma)
- [x] Localization: TR + EN tablolar (UI 118, Dialogue 154 anahtar; eksik çeviri ve koddaki anahtarlar testle denetlenir); Levels 140 seviye adı
- [x] Erişilebilirlik temeli: renk sembolleri (ızgarada), metin boyutu (3 kademe), azaltılmış hareket, "seç + hedef hücreye dokun"
- [ ] iOS build hattı (Xcode, TestFlight dahili test)
- [ ] Playtest #2 (dikey dilim)
**Kabul:** Ada 1 baştan sona offline oynanıyor, iki platformda 60 FPS, playtest'te "tekrar oynamak ister misin?" ≥ %70 evet.

## Faz 3 — Online temel (4 hafta)
- [ ] Firebase projeleri, SDK entegrasyonu, `Lumo.Services.Firebase` assembly
- [ ] Anonymous Auth, Apple/Google bağlama, üretilmiş takma ad
- [x] Firestore Security Rules + Rules testleri (`firebase/firestore.rules`, emulator'de 8 test, izin + ret)
- [x] `functions/`: TS ışın simülasyonu portu + `tools/sim-parity` testi (bütün korpus, seviye başına 6 rastgele yürüyüş; CI'da zorunlu)
- [ ] `submitScore` (✓ yazıldı: tekrar oynatma, par/süre/sürüm kontrolü, hız sınırı; emulator'de uçtan uca testi eksik), `getRank`, `generateDaily`, `rerollName`, `deleteAccount`
- [ ] Firebase projeleri (lumo-dev/staging/prod) açılınca ilk deploy (kullanıcı onayıyla)
- [ ] `SyncQueue` + `IConnectivity`, bulut kayıt birleştirme
- [ ] Günlük Bulmaca ekranı + paylaşım metni, 60 günlük havuz
- [ ] Leaderboard ekranı (dünya / ben ve çevrem)
- [ ] Remote Config, Crashlytics, App Check, Analytics (yaş bandına göre)
- [ ] CI: Functions testleri + emulator Rules testleri
**Kabul:** Uçak modunda oynanan günlük bulmaca, bağlantı gelince doğru skorla leaderboard'a düşüyor; sahte skor (par altı) reddediliyor.

## Faz 4 — İçerik üretimi (8 hafta)
- [ ] Ada 2–7 mekanikleri `Lumo.Core`'a (~~döner ayna~~ ✓, ~~prizma~~ ✓, ~~renk camı + birleşim~~ ✓, ~~buz~~ ✓, ~~portal~~ ✓, ~~zamanlı fener~~ ✓) + TS portları + parity (TS portu Faz 3'te `functions/` kurulunca döner aynayı da kapsamalı)
- [ ] 90 yeni seviye (ada başına 15) + 35 Usta seviyesi, `level-design` skill'i ile (105 hikaye + 35 Usta seviyesi ✓)
- [ ] Ada 2–7 sanat, müzik, yan karakterler
- [ ] Tüm diyaloglar (TR + EN), CIN_02..07, CIN_06B, CIN_FIN
- [ ] Addressables ada paketleri, isteğe bağlı indirme ekranı
- [ ] Unity IAP + `verifyPurchase` + mağaza ekranı + ebeveyn kapısı
- [ ] Kostüm sistemi + 12 kostüm
- [ ] Günlük bulmaca havuzu 365'e
- [ ] Ara playtestler: her 2 adada bir
**Kabul:** Oyun baştan sona bitirilebiliyor; tüm seviyeler CI'da çözücüden geçiyor.

## Faz 5 — Sosyal + cila (3 hafta)
- [ ] Haftalık Meydan Okuma + rozetler (`rollWeekly`)
- [ ] Arkadaş Düellosu (kod + QR, hazır tepkiler)
- [ ] Aile Modu
- [ ] Başarımlar + Game Center / Play Games yansıtma
- [x] Renk körü filtreleri (protan, döteran, tritan), ilk açılışta cihaz yazı boyutu
- [ ] Ekran okuyucu desteği
- [ ] Performans: düşük segment cihaz profili, bellek ve açılış süresi
- [ ] Gizlilik politikası, kullanım şartları, destek sayfası
**Kabul:** Özellik listesi tamam, kritik/major hata yok.

## Faz 6 — Soft launch (3 hafta)
- [ ] Hedef ülkeler: Türkiye + Kanada + Yeni Zelanda (TR + EN dil kapsamı)
- [ ] TestFlight harici test + Play açık test
- [ ] KPI paneli (Analytics + BigQuery dışa aktarma, sadece 13+ veri)
- [ ] Denge ayarı: zorluk eğrisi, ada kapısı yıldızları, ipucu maliyeti (Remote Config)
- [ ] Store sayfa A/B testi (ikon, ilk ekran görüntüsü)
**Kabul:** `01-vizyon.md` başarı ölçütleri tutuyor veya bir sonraki iterasyonla tutturulabileceği netleşti.

## Faz 7 — Global yayın
- [ ] Store sayfaları tüm dillerde, tanıtım videosu
- [ ] `14-yayin-store.md` kontrol listeleri
- [ ] Basın kiti, ebeveyn blogları / eğitim toplulukları ile iletişim
- [ ] Canlı operasyon takvimi: haftalık meydan okuma setleri 12 hafta önceden hazır

## Yayın sonrası
- Seviye editörü + moderasyonlu paylaşım (13+)
- Gece Bulmacaları (Sisli'nin hikaye devamı)
- Yeni diller: DE, ES, FR, AR (RTL desteği gerekiyor)
- Tablet düzeni, Apple Arcade / Play Pass başvurusu değerlendirmesi

## Riskler
| Risk | Olasılık | Etki | Önlem |
|---|---|---|---|
| Seviye üretimi yavaş | Yüksek | Yüksek | Çözücü destekli editör, `level-design` skill'i, erken başla |
| C#/TS simülasyon ayrışması | Orta | Yüksek | `sim-parity` CI'da zorunlu |
| Mağaza çocuk politikası reddi | Orta | Yüksek | `10-cocuk-guvenligi-gizlilik.md` kontrol listesi, erken TestFlight incelemesi |
| Çocuklar için fazla zor / yetişkinler için fazla kolay | Orta | Orta | İki mod + iki yaş grubuyla her fazda playtest |
| Firebase maliyet artışı | Düşük | Orta | Top100 önbelleği, bütçe alarmı |
| Sanat üretimi darboğazı | Orta | Yüksek | Parçalar ortak silüet + ada dokusu, stil rehberine sadakat |
