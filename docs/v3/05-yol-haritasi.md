# v3 · 05 · Yol Haritası

Çalışma biçimi v2 ile aynı: paket başına dal (`feat/v3-<paket>`), taban dal `feat/v3-kesif`; paket bitince test,
commit, taban dala birleştirme. Haftalar efor tahminidir. **Kural: Ada 1 dikey dilimi onaylanmadan Ada 2 başlamaz.**

| Faz | Süre | Kilometre taşı |
|---|---|---|
| V3-0 Plan | 1 hf | Bu dokümanlar onaylı, açık kararlar kapalı |
| V3-1 Prototip | 3 hf | Gri kutu Kırmızı Mercan cihazda oynanıyor |
| V3-2 Dikey dilim | 5 hf | Kırmızı Mercan bitmiş kalitede, yeni arayüzle |
| V3-3 İçerik | 12 hf | Ada 2–7, final |
| V3-4 Cila | 3 hf | Özellik tamam, performans ve erişilebilirlik |
| V3-5 Yayın hazırlığı | 2 hf | Soft launch adayı |

## V3-0 · Plan
- [x] v3 dokümanları (`docs/v3/00`–`05`)
- [ ] Açık kararların onayı ([00](00-ozet.md))
- [ ] `feat/v3-kesif` dalı; `v3_world_enabled` anahtarı
**Kabul:** Kullanıcı onayı.

## V3-1 · Prototip (gri kutu, sanatsız)
| Paket | İçerik |
|---|---|
| A `v3-motor` | `PlayerMotor`, çubuk + dokun-yürü, `FollowCamera`, gri kutu test alanı |
| B `v3-fener` | `LanternController`, `ILightReceiver`, aydınlat + yansıt, ışıkta görünen izler |
| C `v3-world-core` | `Lumo.Core.World` (bölge, ipucu, görev, olaylar), `WorldSolver`, testler, `tools/island-validator` |
| D `v3-craft-core` | `Lumo.Core.Craft`, envanter, Mercan Çayı tarifi, gri kutu tezgâh |
| E `v3-oda` | `RoomPortal`: dünyadan Fener Odası'na giriş ve çıkış (01-01, 01-02) |
| F `v3-ada1-gri` | `01.json` + gri kutu sahne: kıyı → köy, 1 iz zinciri, 2 oda, 1 tarif |

Durum (dal `feat/v3-prototip`, 2026-11-11):
- [x] A: `PlayerMotor`, `ExploreInput` (yüzen çubuk, klavye, gamepad), `FollowCamera`, hız kuralları `Locomotion` (testli)
- [x] B: `Lantern` (45° kenetli koni), `LightField`, `WorldMirror` (yansıt + bağlam düğmesiyle çevir), `ClueView` (ışıkta görünen iz)
- [x] C (ilk dilim): `Lumo.Core.Explore` bölge + iz zinciri + `WorldSolver` (bitirilebilirlik, iki ipucu türü kuralı, sıradaki adım), `ExploreTests`
- [x] Gri kutu sahne üretici: `Lumo → Graybox → Create Explore Scene (v3)`, kurallar `Assets/Islands/graybox.json`
- [ ] Unity'de sahne üretilip oynandı (komut satırında lisans yok; editörden menüyle üretilecek)
- [x] C: malzeme toplama, çanta, görev (`WorldEvent.Pick/Quest`), kayıt (`WorldSave`), `tools/island-validator`
- [x] D: `Crafting` (tarif tablosu, Tuhaf Karışım), `WorldState.Mix`, Mercan Çayı; gri kutu tezgâh, Nine Tüla, malzemeler
- [x] Okunur gri kutu (2026-11-12): eşyalar tanınır low-poly parça (`ExploreProps`: yosun, kaynak, tezgâh, Nine Tüla, pati
  izi, ok, duvar, kapı; Lumo ve ayna v2 kitinden), geliştirici HUD'ı yerine gerçek HUD (`Lumo.UI.ExploreScreen`: hedef
  kartı, çanta, nesne üstü işaretler, bağlam düğmesinde fiil, bildirim, konuşma balonu), metinler TR + EN. G / H
  paketlerinin ilk dilimi öne çekildi; Unity'de henüz denenmedi
- [x] D: tezgâh paneli (2026-11-12): tarif kartları, 4 yuva, çanta şeridi, adım başına tek büyük düğme (3 dokunuş,
  süre ve başarısızlık yok), sonuç kartı; mantık `CraftSession` (testli), panel açıkken yürüme girişi kapalı.
  Sürükle-bırak ve adıma özel hareketler V3-2'de; Unity'de henüz denenmedi
- [x] A: dokun-yürü (2026-11-12): yere dokun → Lumo engellerin çevresinden yürür (uzaksa koşar), kullanılabilir bir
  şeye dokun → yanına gidip kullanır; çubuk her zaman önceliklidir. `PathFollower` (testli), `TapWalker`, `ExploreNav`.
  Fare tıklaması da dokunuş sayılır. Unity'de henüz denenmedi
- [x] E: Fener Odası (2026-11-12): ada JSON'unda `rooms` (`room:` başvurusu, zorunlu / isteğe bağlı), `WorldEvent.Room`,
  kayıt, doğrulayıcı (seviye dosyası var mı); dünyada `RoomPortal` kapısı, `RoomStage` mevcut `PuzzleManager` ile odayı
  oynatır (ışın kuralları ve seviyeler değişmedi), oda HUD'ı (geri, geri al, sıfırla, ipucu, sonuç). Gri kutuda
  01-01 (kıyı, zorunlu) ve 01-02 (köy, isteğe bağlı). Unity'de henüz denenmedi
- [x] F: Ada 1 gri kutusu (2026-11-12): `Assets/Islands/01.json` (gri kutu adasının yerini aldı): iskele → köy → kayalık,
  1 iz zinciri (köy kapısı), 2 oda (01-01 kayalığı açar, 01-02 isteğe bağlı), 2 ayna bulmacası, 1 tarif (Mercan Çayı),
  2 görev (Kıskaç'ı kurtar, Nine Tüla'ya çay), TR + EN. Sahne aynı menüden üretilir. Unity'de henüz denenmedi
- [ ] Cihazda deneme ve playtest

**Kabul:** 10 dakikalık akış cihazda baştan sona oynanır; `dotnet test` ve ada doğrulayıcı yeşil; 2 çocuk + 2
yetişkinle playtest: "yürümek rahat mı, nereye gideceğini anladın mı?" Yürüme hissi kötüyse içerik değil motor düzeltilir.

## V3-2 · Dikey dilim: Kırmızı Mercan
| Paket | İçerik |
|---|---|
| G `v3-ui-sistem` | `Tokens.uss`, bileşenler, galeri sahnesi, ikon seti |
| H `v3-hud-defter` | HUD, Defter (4 sekme), Çanta, diyalog, ödül, duraklat, ayarlar |
| I `v3-ada1-sanat` | Ada 1 sahnesi (4 bölge), Lumo yürüme / koşma animasyonu, Kıskaç, Nine Tüla, Bay Kabuk |
| J `v3-ada1-icerik` | 5 zorunlu + 10 isteğe bağlı oda yerleşimi, görevler, Kıskaç'la Saklambaç, 2 yan tarif |
| K `v3-hikaye-1` | CIN_00, Ada 1 sahneleri, iz panosu, TR + EN |
| L `v3-kayit` | `SaveData` v3, v2 göçü, otomatik kayıt, bot testi |

**Kabul:** Ada 1 (30–40 dk) uçak modunda baştan sona; 60 FPS ve bütçe orta segmentte; 6 yaş ilk 5 dakikayı yardımsız
geçer; "devam etmek ister misin?" ≥ %70 evet. `docs/04`, `06`, `08` v3'e göre güncellenir.

## V3-3 · İçerik (ada başına ~2 hafta)
Her ada aynı kontrol listesiyle: fiil (`Game`) + kural testleri → ada JSON'u + doğrulayıcı → gri kutu → playtest →
sanat → sahneler (TR + EN) → tarif + ada oyunu → bot testi.
- [ ] Ada 2 Turuncu Hasat: zamanla, Dev Meyve Suyu, Hasat Arabası
- [ ] Ada 3 Sarı Kum: böl / odakla, Güneş Pastası, Postacı Turu
- [ ] Ada 4 Yeşil Orman: renklendir, Gökkuşağı Boyası, Renk Bahçesi
- [ ] Ada 5 Mavi Buzul: ısıt, Sıcak Kakao, Buz Kızağı
- [ ] Ada 6 Lacivert Mağara: kıs, Yumuşak Fener, Ateş Böceği Şarkısı, koyu tema
- [ ] Ada 7 Mor Saat Kulesi: sırala, oynanabilir Sisli, Alacakaranlık Saati, CIN_FIN
- [ ] Yolculuk sahnesi (Bay Kabuk), Addressables ada paketleri
**Kabul:** Oyun baştan sona bitirilebilir; her ada doğrulayıcı ve bottan geçer; her 2 adada bir playtest.

## V3-4 · Cila
- [ ] Final sonrası: gece-gündüz, Gece Odaları, Usta odaları, Günlük Işık tahtası, Kendi Odan (editör)
- [ ] Ses: ayak sesleri, ada temaları, tarif müzikleri; Lumo cıvıltıları
- [ ] Erişilebilirlik turu (`03` tablosu), ekran okuyucu, gamepad
- [ ] Cihaz matrisi performansı, bellek, yükleme süreleri
- [ ] `docs/01`–`14` v3 ile birleştirilir, `docs/v3` kaldırılır
**Kabul:** Kritik / major hata yok; "Bitti" tanımı (CLAUDE.md) bütün paketlerde tam.

## V3-5 · Yayın hazırlığı
`docs/12` Faz 6–7 ve `docs/14` kontrol listeleri geçerli; mağaza görselleri ve tanıtım videosu yeni oynanışla.

## Kapsam dışı (v3)
Online modlar, mağaza, çok oyunculu, serbest kamera, dövüş, envanter yönetimi, yeni ışın kuralı.

## Riskler
| Risk | Olasılık | Etki | Önlem |
|---|---|---|---|
| Kapsam: 7 ada dünya içeriği küçük ekip için büyük | Yüksek | Yüksek | Dikey dilim kuralı; ada şablonu; gerekirse yayın Ada 1–4, kalanlar güncelleme |
| Sanat darboğazı (yürünebilir ortam, animasyon) | Yüksek | Yüksek | Modüler kit, tek atlas, gri kutu onayı sanattan önce |
| Mobilde yürüme kontrolü çocuklara zor | Orta | Yüksek | Dokun-yürü, otomatik koşu, V3-1 playtest |
| Yol bulamama, sıkılma | Orta | Yüksek | İki ipucu kuralı (doğrulayıcı zorlar), yardım merdiveni |
| v2 yatırımı boşa gider | Düşük | Orta | Core, 140 seviye, servisler, ses, kostüm, albüm aynen kullanılır |
