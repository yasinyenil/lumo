# 13 · Test Stratejisi ve QA

## Test piramidi
| Katman | Araç | Kapsam | Ne zaman |
|---|---|---|---|
| Birim (Core) | Unity Test Framework, EditMode (NUnit); aynı dosyalar `dotnet test tools/core-tests` ile Unity'siz de çalışır | Işın, hamle, çözücü, skor, kayıt birleştirme. Hedef ≥ %90 | Her PR |
| Seviye korpusu | `LevelCorpusTests` | Tüm seviyeler çözülebilir, `par` doğru, şema geçerli | Her PR |
| Simülasyon eşdeğerliği | `tools/sim-parity` | C# ve TS aynı sonucu veriyor (korpus + 10k rastgele dizi) | Her PR (Core veya functions değişince) |
| Functions | Jest + Firebase emulator | `submitScore` red/kabul senaryoları, düello, defter | Her PR |
| Security Rules | `@firebase/rules-unit-testing` | Her koleksiyon için izin/ret | Her PR |
| Entegrasyon (PlayMode) | Unity Test Framework, PlayMode | Sahne akışı, kayıt/yükleme, offline→online senkron | Gece build |
| Cihaz smoke | Gerçek cihazlar, el ile | Kontrol listesi (aşağıda) | Her release adayı |
| Playtest | Gözlem + anket | Eğlence, anlaşılırlık, zorluk | Her faz sonu |

## Zorunlu senaryolar
1. **Offline ilk açılış:** Uçak modunda yükle, aç → yaş kapısı, CIN_00, Ada 1 oynanır, hata mesajı yok.
2. **Offline → online:** Uçak modunda 3 seviye + günlük bulmaca oyna, bağlan → skorlar 60 sn içinde gönderilir.
3. **Cihaz değişimi:** Apple ile bağla, uygulamayı sil, başka cihazda giriş yap → ilerleme geri gelir.
4. **Kayıt bozulması:** Kayıt dosyasının checksum'ını boz → yedekten yüklenir veya buluttan çekilir, çökmez.
5. **Sahte skor:** Hamle listesi eksik, par altı, imkansız süre → `submitScore` reddeder.
6. **Çocuk profili:** under13 profilde Analytics olay göndermez (Debug View ile doğrula), mağaza ebeveyn kapısı ister.
7. **Kesinti:** Seviye ortasında gelen arama / uygulamayı arka plana atma → durum korunur.
8. **Düşük depolama:** Ada paketi indirilemezse anlaşılır mesaj, oyun çalışmaya devam eder.
9. **Dil değişimi:** Oyun içinde TR ↔ EN, tüm metinler değişir, taşan metin yok.
10. **Satın alma:** Satın al, geri yükle, iade (sandbox) → haklar doğru.

## Cihaz matrisi (minimum)
| Platform | Cihaz | Neden |
|---|---|---|
| Android düşük | Samsung Galaxy A14 / Redmi 10 (3–4 GB) | Taban performans |
| Android orta | Pixel 7a | Referans |
| Android tablet | Galaxy Tab A8 | Oran / dokunma |
| iOS eski | iPhone 8 / SE 2 (iOS 15–16) | Minimum destek |
| iOS güncel | iPhone 15 | Referans, Dynamic Island |
| iPad | iPad 9. nesil | Oran |

## Playtest protokolü
- **Gruplar:** 6–9 yaş (ebeveyn yanında, yazılı ebeveyn onayı ile), 10–15 yaş, yetişkin bulmacacı, yetişkin "oyun oynamayan".
- **Süre:** 20 dk oyun + 5 dk sohbet. Gözlemci müdahale etmez, sadece not alır.
- **Ölçülen:** Seviye başına süre, takılma noktaları (20 sn hareketsizlik), ipucu kullanımı, gülümseme / sıkılma anları, bırakma noktası.
- **Sorular (çocuk):** "En sevdiğin kısım neydi?", "Lumo ne yapmaya çalışıyordu?", "Tekrar oynamak ister misin?" (smiley ölçeği).
- **Sorular (yetişkin):** SUS benzeri kısa anket + "Hangi seviye haksız geldi?"
- **Çıktı:** `docs/playtest/YYYY-MM-DD-<grup>.md` (şablon `qa-playtest` skill'inde).
- Çocuklarla testte kayıt (video/ses) **alınmaz**; sadece yazılı not.

## Hata önceliği
| Seviye | Tanım | Örnek | Hedef |
|---|---|---|---|
| Kritik | Çökme, veri kaybı, güvenlik/çocuk gizliliği ihlali | Kayıt silinmesi | Release engeller, hemen |
| Major | Ana akış bozuk | Seviye çözülmüyor | Release engeller |
| Minor | Kozmetik ama fark edilir | Taşan metin | Sonraki sürüm |
| Trivial | Nadiren görülür | 1 piksel kayma | Backlog |

## Release kalite kapısı
- Tüm otomatik testler yeşil, kritik/major açık hata yok
- Çökmesiz oturum ≥ %99.5 (staging, son 7 gün)
- Cihaz smoke kontrol listesi iki platformda tamam
- `10-cocuk-guvenligi-gizlilik.md` sürüm kontrol listesi tamam
