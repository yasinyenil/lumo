# 08 · UI/UX ve Erişilebilirlik

## Ekran akışı (v2, yatay)
```
[Başlık: Lumo ve Kayıp Alacakaranlık · Oyna] → (ilk kez) [Yaş kapısı] → [Harita]
[Harita] ─┬─ Ada → [Ada paneli: bölümler + Usta] → (sahne) → [Seviye] → [Sonuç] → (sonraki | tekrar | harita)
          ├─ [Oyuncular] → profil seç / yeni oyuncu / başka ad
          └─ [Ayarlar] → dil, mod (Hikâye/Macera/Usta), metin boyutu, efektleri azalt, yaş grubu (ebeveyn kapısı)
```
Online Günlük Bulmaca (leaderboard'lu), Haftalık, Düello ve Mağaza v2'de görünmez (online kapalı, docs/07). Offline
**Günlük Işık** haritanın sol altındadır: 02-05'ten sonra görünür; kartında son 7 gün (çözülenler dolu, bugün halkalı),
seri ve günün zorluğu yazar.
Haritanın üst çubuğunda **Kıyı** ve **Kostümler** düğmeleri vardır (kıyıya haritada dokunmak da açar). Kıyıda bir yere
dokunulur, açılan listeden süs seçilir: sahip olunanlar konur, tozla alınabilenler fiyatıyla, kilitli hatıralar
"hangi adanın fenerini yakınca gelir" ipucuyla görünür. Kostümler ekranı her kostümü Lumo'nun üzerinde önizler.
Kristal tozu harcayan her düğme önce onay sorar. Seviye ekranında plakada "Günlük Işık" ve tarih, sonuçta seri çipi ve "Haritaya dön" vardır. Mağaza ve ödeme alanı oyun
ekranından ayrı tutulur ve ebeveyn kapısının arkasındadır.

## Görsel dil (v2.1: sıcak kâğıt + düşük poligonlu dünya)
- Arka planda her zaman 3D takımada (gün batımı gökyüzü, turkuaz deniz). UI onun üzerinde **kâğıt** gibi durur:
  krem kartlar (`#FFF6E3`), açık kahve kenar (`#E8C99A`) ve daha koyu, kalın alt kenar (hafif kabartma), 34–42 birim
  köşe yarıçapı. Referans: kullanıcının eklediği görsellerdeki "Goal / Moves / Light Beam" kartları.
- **Renk belirteçleri** (`Lumo.uss`): mürekkep (yazı) `#5A3A22`, soluk `#A4855F`, vurgu bal turuncusu `#F29C38`
  (koyu kenar `#D27A17`), güneş `#FFD54A`, turkuaz `#3DB39E`, mercan `#F0705F`. Her adanın bir rengi var.
- **Yazı:** Baloo 2 (yuvarlak, sevimli; Türkçe tam). Gövde 32, başlık 46, logo 132 birim.
- **Düğmeler:** kâğıt hapı; birincil turuncu zemin + beyaz yazı; köşelerde yuvarlak kâğıt düğmeler (ev, ayarlar,
  oyuncular); araç kartları (Geri al, Sıfırla, Işık, Atla) altta ortada, İpucu sağ altta ampul kartı. Basınca %95
  küçülür ve hafifçe iner. İkon tek başına bilgi taşımaz.

## Ekran tarifleri
### Başlık
Ortada parıldayan Lumo, "Lumo" ve "ve Kayıp Alacakaranlık", büyük **Oyna** düğmesi. Sağ altta oyuncular ve ayarlar.

### Yaş kapısı
Önce on yıllık aralıklar (2020 – 2026, 2010 – 2019, ...), sonra o aralığın yılları. Hiçbir yıl önceden seçili değil,
ipucu yok; yalnızca yaş grubu saklanır (docs/10).

### Harita
- 3D takımada; Cinemachine genel bakış kamerası yedi adayı birden gösterir. Her adanın üstünde kâğıt bir **etiket**
  süzülür: ada rengi noktası, adı, ilerleme çubuğu (kilitliyse kilit). Etikete ya da adanın kendisine dokunmak seçer.
- Seçilen adaya kamera yumuşakça uçar; ada sol yarıda kalır, sağdan **ada paneli** gelir.
- Sis altındaki adalar soluk ve sisli, kurtarılmış adalarda fener yanar.
- Üst bar: oyuncu (dokununca Oyuncular), yıldız, kristal tozu, ayarlar. Sağ altta **Devam et** (sıradaki seviye).
- Açık adaya dokununca sağdan **ada paneli** kayar: 15 bölüm yuvarlak düğmelerle (açık altın, çözülmüş turkuaz +
  yıldızlar, atlanmış mercan kenar, kilitli kilit ikonu), Usta açıksa altında Usta bölümleri. Denize dokunmak paneli
  kapatır. Kilitli adaya dokununca nedenini söyleyen kısa bir bildirim çıkar.

### Seviye
- Bulmaca, adanın düzlüğünde 3D oynanır: kaldırım taşı karolar, yosunlu aynalar, fener direkleri, taş kemer kapılar,
  gri bulut Sisli; Lumo ışık kaynağıdır ve baktığı yöne ışık saçar. Kamera tahtayı HUD'un boş bıraktığı alana sığdırır;
  iki parmakla biraz yakınlaşır ve yana döner.
- Dokun = döndür / seç; sürükle = aynayı döndür, buzu sürükleme yönüne it, camı bırakılan hücreye taşı.
- Üst bar: yuvarlak ev düğmesi, ada plaketi (ada rengi, ada adı, seviye adı); Macera ve Usta'da hamle / par, Usta'da süre.
- Sol: Lumo (ışık kısılınca rengi soluklaşır) ve öğretici konuşma balonu. Orta: ızgara, HUD'un bıraktığı alanın tamamı.
- Alt ortada araç çubuğu: **Geri al**, **Sıfırla**, (zamanlı fenerde) **Bekle**, (kısılabilir kaynakta) **Işık:
  Parlak / Yumuşak / Kısık**, **İpucu**, takılınca **Atla**. Araç düğmeleri ≥ 132 birim yüksek.
- Işınlar: parlak çekirdek ve renkli yumuşak hale; yoğunluk düştükçe ince ve soluk. Yanan fenerin halesi açılır.
- Çözülünce 1.1 sn sonra Sonuç paneli gelir.

### Sahne (diyalog)
Alt kısımda cam kart: konuşanın portresi (Lumo çizilir, diğerleri renkli disk ve baş harf), adı, metin, devam oku.
Sağ üstte **Geç**. Her dokunuş bir satır.

### Sonuç
- Lumo, "Fener yandı!", büyük yıldızlar, hamle / süre, kristal tozu, başarım çipleri.
- Düğmeler: Harita, Tekrar, **Sonraki** (birincil, büyük).

## Etkileşim kuralları
- Tek dokunuş = döndür. Basılı tut + sürükle = taşı (taşınabilir parçalarda). Kaydır = buz bloğu.
- Tüm etkileşimler **geri alınabilir**; yanlış dokunuşun cezası yok.
- Hareketli parçalar hafif nefes alan bir parıltıyla, sabit parçalar mat görünür.
- Haptik: döndürmede hafif tık, fener yanınca orta titreşim, çözülünce "başarı" titreşimi. Ayarlar → Titreşim ile kapatılır; "Efektleri azalt" açıkken de kapalıdır. iOS'ta `UIImpactFeedbackGenerator`/`UINotificationFeedbackGenerator` (`Plugins/iOS/LumoHaptics.mm`), Android'de `View.performHapticFeedback` (izin gerekmez, telefonun dokunma titreşimi ayarına uyar). SDK yok.
- Ayarlar: Ses efektleri, Müzik ve Titreşim için Açık/Kapalı.

## Erişilebilirlik
| Özellik | Uygulama |
|---|---|
| Renk körlüğü | Her ışık rengi + sembol: Kırmızı ●, Sarı ▲, Mavi ■, Turuncu ◆, Yeşil ✚, Mor ★. Renk camları ve fenerler sembolü taşır. Ayrıca Ayarlar → Renk görüşü: Normal / Protan / Döteran / Tritan; seçilen tür için 3D dünyaya "daltonize" kanal karıştırıcı uygulanır (`WorldBuilder.ColorVisionVolumes`, sahne yeniden kurulunca), arayüz şekil ve ikonlarla ayrışır |
| Okuma | Tüm öğretici adımları animasyonlu el ikonu ile; metin isteğe bağlı |
| Metin boyutu | 3 kademe (Normal / Büyük / Çok büyük). İlk açılışta telefonun yazı boyutuyla başlar (Android `fontScale`, iOS Dynamic Type; ≥1,15 Büyük, ≥1,35 Çok büyük; `TextSize`, `DeviceText`), sonra oyuncunun seçimi geçerlidir |
| Hareket ve parlama | "Efektleri azalt": UI geçişleri, nabız animasyonları, ekran sarsıntısı, parlak flaşlar ve titreşim kapanır |
| Renk dışı ipuçları | Kapılar sırasını nokta sayısıyla, uyuyan bitkiler ışın halkasıyla, karanlık köşeler ay işaretiyle gösterir; Sisli parlak ışıkta küçülür |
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
