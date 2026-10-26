# 10 · Çocuk Güvenliği ve Gizlilik

> Bu doküman hukuki tavsiye değildir. Yayından önce bir avukatla **COPPA (ABD), GDPR + GDPR-K (AB), UK Age Appropriate Design Code, KVKK (Türkiye)** uyumu doğrulanmalıdır.

## İlkeler
1. **Varsayılan olarak gizli:** En az veri, en kısa süre.
2. **Konuşma yok:** Oyuncular birbirine metin, ses veya görsel gönderemez.
3. **Kimlik yok:** Gerçek ad, e-posta, telefon, konum, fotoğraf toplanmaz.
4. **Manipülasyon yok:** Zaman baskılı teklif, "son şans" mesajı, karanlık desen yok.

## Yaş kapısı (ilk açılış)
- Nötr soru: "Doğum yılını seç" (kaydırmalı yıl listesi, varsayılan seçim yok, ipucu yok).
- Sonuç `ageBand` olarak saklanır: `under13` veya `13plus` (AB'de ülkeye göre 13–16 eşiği, Remote Config ile `consent_age_by_country`). Doğum yılının kendisi **saklanmaz**.
- Bir profil daha sonra yaş bandını sadece ebeveyn kapısı ile değiştirebilir.

## Yaş bandına göre davranış
| Özellik | under13 | 13plus |
|---|---|---|
| Analytics (Firebase) | **Kapalı** (`SetAnalyticsCollectionEnabled(false)`), reklam kimliği hiç okunmaz | Açık, onay ekranı ile (AB'de opt-in) |
| Crashlytics | Açık, kullanıcı kimliği olmadan, sadece çökme yığını | Açık |
| Leaderboard | Görünür, sadece üretilmiş takma ad ile | Aynı |
| Düello | Ebeveyn kapısı | Açık |
| Mağaza / IAP | Ebeveyn kapısı | Açık (platform satın alma onayları ayrıca geçerli) |
| Hesap bağlama | Ebeveyn kapısı | Açık |
| Reklam | Yok | Yok (lansmanda) |
| Seviye paylaşımı (editör) | Kapalı | Moderasyonlu |
| Dış bağlantılar | Ebeveyn kapısı | Onay diyaloğu |

## Veri envanteri
| Veri | Nerede | Amaç | Süre | Yasal dayanak |
|---|---|---|---|---|
| Anonim Firebase UID | Auth | Kayıt, skor | Hesap silinene kadar | Sözleşmenin ifası |
| Üretilmiş takma ad | Firestore | Leaderboard | Aynı | Aynı |
| `ageBand` | Firestore + cihaz | Özellik kısıtlama | Aynı | Yasal yükümlülük |
| Oyun ilerlemesi, skorlar | Firestore + cihaz | Oyun | Aynı | Sözleşme |
| Satın alma makbuzu | Firestore (`entitlements`) | Hak doğrulama | Yasal saklama süresi | Sözleşme / yasal |
| Analitik olaylar (13+) | Firebase Analytics | Ürün geliştirme | 14 ay | Açık rıza (AB) / meşru menfaat |
| Çökme yığınları | Crashlytics | Hata düzeltme | 90 gün | Meşru menfaat |
| Apple/Google bağlantısı | Auth | Cihazlar arası kayıt | Bağlantı kaldırılana kadar | Rıza |

## Kullanıcı hakları
- **Veri silme:** Ayarlar → Gizlilik → "Tüm verilerimi sil" (ebeveyn kapısı) → `deleteAccount` Function'ı tüm koleksiyonları siler, Auth hesabını kaldırır, leaderboard kayıtlarını anonimleştirmeden siler. 30 gün içinde tamamlanır (genelde anında).
- **Veri dökümü:** E-posta talebiyle (destek adresi), 30 gün içinde.
- Apple'ın "uygulama içinden hesap silme" şartı bu akışla karşılanır.

## Leaderboard güvenliği
- Takma adlar sadece önceden onaylanmış kelime listesinden oluşur; liste her dil için ayrı ve insan kontrollüdür (birleşimlerin istenmeyen anlam oluşturmaması kontrol edilir).
- Kostümler önceden tanımlıdır; kullanıcı içerikli avatar yok.
- Raporlama gerekmiyor (kullanıcı içeriği yok), ancak hile şüphelileri sunucu tarafında gizlenir.

## Seviye editörü paylaşımı (yayın sonrası)
- Sadece 13plus. Seviye adı serbest metin değil, kelime listesinden seçilir.
- Paylaşılan seviyeler çözücüden geçer (çözülebilir olmalı) ve bir moderasyon kuyruğuna düşer; onaydan sonra görünür.

## Mağaza politikaları
- **Google Play Families Policy:** Hedef kitle "13 yaş altı dahil" seçilecek → Families politikası uygulanır: sadece Families sertifikalı SDK'lar (Firebase Analytics çocuklar için kapalı tutulduğu sürece uyumlu yapılandırma), reklam yok, Teacher Approved başvurusu düşünülebilir.
- **Apple:** Kids kategorisine girilmez (üçüncü taraf analitik ve dış bağlantı kısıtları). Genel kategori "Bulmaca", yaş derecelendirmesi **4+**. App Privacy etiketleri yukarıdaki envantere göre doldurulur. ATT (App Tracking Transparency) istemi **gösterilmez**, çünkü izleme yapılmaz.
- Gizlilik politikası ve kullanım şartları sayfaları (TR + EN), uygulama içinde ve store'da bağlantılı.

## Kontrol listesi (her sürüm)
- [ ] Yeni SDK eklendi mi? Families uyumlu mu, çocuk profilinde veri topluyor mu?
- [ ] Yeni bir serbest metin girişi eklendi mi? (Eklenmemeli.)
- [ ] Yeni dış bağlantı ebeveyn kapısı arkasında mı?
- [ ] Veri envanteri ve store gizlilik etiketleri güncel mi?
