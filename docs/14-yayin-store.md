# 14 · Build, Yayın ve Store

## Kimlikler
| | Değer (öneri) |
|---|---|
| Bundle ID / Package | `com.<şirket>.lumo` |
| Uygulama adı | Lumo ve Sönen Fenerler / Lumo and the Fading Lights |
| Kategori | Bulmaca (ikincil: Aile / Macera) |
| Yaş derecesi | Apple 4+, Google "Herkes" / PEGI 3 (IARC anketi) |

## Sürümleme
- `bundleVersion` = `MAJOR.MINOR.PATCH` (kullanıcıya görünen).
- Android `versionCode` ve iOS `CFBundleVersion` = CI run numarası (her zaman artar).
- Git tag: `v1.2.0`. Değişiklik notu `CHANGELOG.md` içinde, store notları TR + EN.

## Android
- Hedef: Android App Bundle (`.aab`), `targetSdk` = Play'in güncel zorunlu seviyesi, `minSdk 26`.
- IL2CPP, ARM64 (+ ARMv7 isteğe bağlı), R8/minify açık, Addressables uzak içerik Play Asset Delivery veya Firebase Hosting/CDN.
- İmzalama: **Play App Signing**. Upload keystore CI secret'ında (`ANDROID_KEYSTORE_BASE64`, şifreler ayrı secret). Keystore asla repoya girmez.
- Kanallar: Dahili test → Kapalı test (staging Firebase) → Açık test (soft launch) → Üretim (kademeli %5 → %20 → %50 → %100).

## iOS
- Unity → Xcode projesi → Archive → App Store Connect. CI: GameCI + Fastlane `match` (sertifikalar şifreli ayrı repoda).
- Capability'ler: Sign in with Apple, In-App Purchase, Game Center (isteğe bağlı), Push (şimdilik **kapalı**).
- `Info.plist`: ATT metni yok (izleme yapılmıyor), şifreleme beyanı `ITSAppUsesNonExemptEncryption = NO`.
- Privacy Manifest (`PrivacyInfo.xcprivacy`): Firebase SDK'larının manifestleri + kendi kullanılan API nedenleri.
- TestFlight: dahili → harici (inceleme gerekir) → App Store, kademeli yayın (7 gün phased release).

## CI/CD hattı
```
PR açıldı → EditMode + Korpus + sim-parity + Functions + Rules testleri
main'e merge → Android dev build (Firebase App Distribution), iOS dev build (TestFlight dahili)
tag v* → release build'ler (staging config) → el ile onay → prod config ile build → store'a yükle
functions/** değişti + tag → firebase deploy --only functions,firestore:rules (prod, el ile onaylı ortam)
```
- GitHub Environments: `staging` ve `production`; production deploy'u için onay gerekir.
- Unity lisansı GameCI secret'larında.

## Store sayfası içeriği
- **Kısa açıklama (TR):** "Işığını yönlendir, fenerleri yak, adaları sisten kurtar!"
- **Uzun açıklama:** Hikaye kancası, 105+ seviye, offline oynanabilir, reklamsız, tek seferlik satın alma, aile modu, günlük bulmaca, erişilebilirlik özellikleri.
- **Ekran görüntüleri (8):** 1) Sisli → renkli ada geçişi 2) Işın + ayna yakın plan 3) Karakterler 4) Harita 5) Günlük bulmaca + leaderboard 6) Aile modu 7) Renk karışımı bulmacası 8) "Reklamsız, internetsiz oyna" rozeti
- **Tanıtım videosu:** 30 sn, ilk 3 sn'de ışın + fener yanma anı.
- Yerelleştirilmiş: TR + EN (lansman).

## Gönderim öncesi kontrol listesi
### Her iki platform
- [ ] `13-test-qa.md` release kalite kapısı geçti
- [ ] Prod Firebase config, App Check zorlaması açık
- [ ] Remote Config prod şablonu yayında, `min_supported_build` doğru
- [ ] Gizlilik politikası + kullanım şartları URL'leri canlı
- [ ] Destek e-posta adresi çalışıyor
- [ ] Uygulama içi hesap silme çalışıyor
- [ ] IAP ürünleri store'da "onaylandı" durumunda, fiyatlar doğru
- [ ] Debug menüleri ve hile komutları derleme dışı (`#if LUMO_DEV`)

### Google Play
- [ ] Data Safety formu `10-cocuk-guvenligi-gizlilik.md` veri envanteriyle uyumlu
- [ ] Hedef kitle ve içerik: Families politikası beyanı
- [ ] IARC derecelendirme anketi
- [ ] Reklam içermiyor beyanı

### App Store
- [ ] App Privacy etiketleri
- [ ] Yaş derecelendirmesi anketi (4+)
- [ ] İnceleme notları: hesap gerektirmediği, ebeveyn kapısı cevabının nasıl bulunacağı
- [ ] Sign in with Apple, Google girişinin yanında sunuluyor
- [ ] "Satın alımları geri yükle" butonu

## Yayın sonrası
- İlk 72 saat: Crashlytics + Functions red oranı + store yorumları günde iki kez kontrol.
- Kritik hata: Remote Config ile özelliği kapat → hotfix → hızlandırılmış inceleme talebi (Apple).
- Geri alma: Play kademeli yayını durdur; iOS phased release'i duraklat. Functions için önceki sürümü yeniden deploy et.
