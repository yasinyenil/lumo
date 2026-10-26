# 08 · UI/UX ve Erişilebilirlik

## Ekran akışı
```
[Açılış/Logo] → (ilk kez) [Yaş kapısı] → [CIN_00] → [Harita]
[Harita] ─┬─ Ada → [Seviye listesi] → [Seviye] → [Sonuç] → (sonraki | harita | leaderboard)
          ├─ [Günlük Bulmaca] → [Seviye] → [Sonuç + Paylaş]
          ├─ [Haftalık] (online)
          ├─ [Düello] → Oluştur / Kod gir
          ├─ [Aile Modu] → profil seç → sıra ekranı
          ├─ [Profil] → kostüm, rozetler, mod (Keşif/Usta), görünen ad
          ├─ [Mağaza] (ebeveyn kapısı, 13 yaş altı)
          └─ [Ayarlar] → ses, dil, erişilebilirlik, hesap bağlama, gizlilik, veri silme
```

## Ekran tarifleri (wireframe yerine)
### Harita
- Dikey kaydırılan deniz; adalar sırayla aşağıdan yukarı. Bay Kabuk mevcut adanın yanında yüzer.
- Üst bar: yıldız sayısı, kristal tozu, profil avatarı. Sağ altta: Günlük Bulmaca rozeti (yeni ise parlar).
- Kilitli ada: sis içinde, üzerinde gereken yıldız sayısı ya da kilit (satın alma) ikonu.

### Seviye
- Üst: geri, seviye adı, (Usta) hamle / par ve süre.
- Orta: ızgara, ekranın %70'i.
- Alt bar (başparmak bölgesi): **Geri Al**, **İpucu**, **Sıfırla**. Butonlar en az 64 dp.
- Hamle yapılınca ışın 0.15 sn'lik "akış" animasyonuyla yeniden çizilir.
- Çözülünce: fener yanar, ekran sarı-beyaz parlar, Lumo dans eder, 1.2 sn sonra Sonuç paneli gelir.

### Sonuç
- Yıldızlar tek tek düşer (ses ile). Usta modunda: hamle, par, süre, kişisel rekor.
- Online ise "Dünya sıralaması: #1.204 · Arkadaşlar: #2". Offline ise "Bağlanınca gönderilecek ☁️".
- Butonlar: Sonraki (birincil), Tekrar, Harita.

## Etkileşim kuralları
- Tek dokunuş = döndür. Basılı tut + sürükle = taşı (taşınabilir parçalarda). Kaydır = buz bloğu.
- Tüm etkileşimler **geri alınabilir**; yanlış dokunuşun cezası yok.
- Hareketli parçalar hafif nefes alan bir parıltıyla, sabit parçalar mat görünür.
- Haptik: döndürmede hafif tık, fener yanınca orta titreşim (ayarlardan kapatılabilir).

## Erişilebilirlik
| Özellik | Uygulama |
|---|---|
| Renk körlüğü | Her ışık rengi + sembol: Kırmızı ●, Sarı ▲, Mavi ■, Turuncu ◆, Yeşil ✚, Mor ★. Renk camları ve fenerler sembolü taşır. Ayrıca 3 filtre modu (protan/deutan/tritan) |
| Okuma | Tüm öğretici adımları animasyonlu el ikonu ile; metin isteğe bağlı |
| Metin boyutu | 3 kademe (Normal / Büyük / Çok büyük), Dynamic Type ve Android font ölçeğine saygı |
| Hareket | "Azaltılmış hareket": ekran sarsıntısı ve parlama kapanır |
| İşitme | Ses gerektiren ipucu yok; tüm ses olaylarının görsel karşılığı var |
| Motor | Dokunma hedefi ≥ 56 dp, sürükleme yerine "seç + hedef hücreye dokun" alternatifi |
| Zaman baskısı | Usta modunda süre görünür ama hiçbir seviye süre dolunca bitmez |
| Ekran okuyucu | Menüler VoiceOver/TalkBack etiketli; ızgara için "hücre (3,4): ayna, sağa bakıyor" sesli açıklaması (Faz 5) |
| Kontrast | Metin/arka plan ≥ 4.5:1 |

## Ebeveyn kapısı
Mağaza, hesap bağlama, düello (13 yaş altı), dış bağlantılar ve ayarların gizlilik bölümü için: "Bu işlem için 7 × 8 kaç eder?" gibi yazıyla verilmiş bir çarpma sorusu (rakamla değil, ör. "yedi kere sekiz"), rastgele sıralı sayı tuşları ile.

## UX metin kuralları
- Butonlar fiil: "Oyna", "Sonraki", "Tekrar dene".
- Hata yok, "henüz" var: "Henüz bağlanamadık, skorun saklandı."
- Çocuk ekranlarında soru işaretli seçim yok; tek ve net eylem.
