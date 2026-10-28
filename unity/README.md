# Unity projesi

Bu klasörde şimdilik yalnızca kaynak kodu ve seviyeler var. Unity, projeyi ilk açışta `ProjectSettings/`, `Packages/` ve `.meta` dosyalarını kendisi üretir; bu dosyalar oluşunca commit edilmelidir (`Library/` hariç, `.gitignore` onu dışarıda tutar).

## İlk kurulum
1. **Unity Hub** kur, ardından **Unity 6 LTS** (6000.0.x) editörünü **Android Build Support** ve **iOS Build Support** modülleriyle ekle.
2. Hub → **Add → Add project from disk** → bu `unity/` klasörünü seç, editör sürümü olarak Unity 6 LTS'yi seç.
   Hub klasörü kabul etmezse aynı işi komut satırıyla yap (yolu kendi kurulumuna göre değiştir):
   ```bash
   "/Applications/Unity/Hub/Editor/<sürüm>/Unity.app/Contents/MacOS/Unity" -projectPath unity
   ```
3. **Window → Package Manager → Unity Registry** üzerinden kur:
   - **Input System** (`Lumo.Game` buna bağlı). Unity yeniden başlatmak isterse **Yes** de.
   - **Test Framework** (genelde zaten kuruludur).
4. Menüden **Lumo → Levels → Validate All**: Console'da `0 errors` görmelisin.
5. **Window → General → Test Runner → EditMode → Run All**: `tools/core-tests` ile aynı testler çalışır.
6. **Lumo → Graybox → Create Level Scene**, ardından **Play**.

## Oyunu çalıştırma (Faz 2)
1. **Lumo → Game → Create Game Scene**. `Assets/_Project/Scenes/Game.unity` oluşur, bütün seviyeler ve metin tabloları atanır, sahne Build Settings'te ilk sıraya girer. Seviye ya da metin ekleyince menüyü tekrar çalıştır.
2. Game penceresinde dikey bir çözünürlük seç (ör. **1080x1920** ya da bir telefon önayarı). Arayüz 1080×1920'ye göre ölçeklenir.
3. **Play**. İlk açılışta yaş kapısı (doğum yılı) gelir, sonra harita. 1-1'e girince Nine Tüla'nın giriş sahnesi oynar.
- Kayıt dosyası `Application.persistentDataPath/save.json`. Baştan başlamak için bu dosyayı sil (Windows: `%USERPROFILE%\AppData\LocalLow\<şirket>\<ürün>\`).
- Ekranlar: yaş kapısı → oyuncular → harita (adalar, seviyeler, yıldızlar, kilit nedenleri) → hikaye sahnesi → seviye (geri al, ipucu, sıfırla, bekle, atla) → sonuç → ayarlar (dil TR/EN, Keşif/Usta, metin boyutu, azaltılmış hareket; yaş bandı ebeveyn kapısı arkasında).
- Görseller hâlâ yer tutucu şekillerdir; sanat Faz 2'nin ayrı işidir.

### Geliştirici anahtarları (sadece Editor ve development build)
Hierarchy'de **Lumo** nesnesini seç, Inspector'da **Game App** bileşeninde:
- **Dev All Islands**: "Tüm Adalar" satın alınmış gibi davranır (Ada 3–7 açılır; ilerleme kuralları yine geçerli).
- **Dev Open All Levels**: bütün adalar ve seviyeler ilerlemeden bağımsız açık.
- Bileşene sağ tıkla → **Reset Save (developer)**: kaydı siler, sonraki Play ilk açılış gibi başlar.
Bu anahtarlar release build'de hiçbir şeyi açmaz (`Application.isEditor || Debug.isDebugBuild`).

### Play'de siyah ekran kalırsa
- Console'da `[Lumo]` ile başlayan satırlara bak. Açılışta bir hata olursa aynı mesaj ekranın sol üstünde de kırmızı yazılır.
- `[Lumo] ... created with N levels, M string tables, theme ...` satırında seviye/tablo sayısı 0 ya da tema `MISSING` ise **Lumo → Game → Create Game Scene**'i tekrar çalıştır.

## Gri kutu prototipi
- Bir parçaya tıkla ya da dokun: ayna döner, dönebilen kaynak (ortasında halka olan) saat yönünde döner.
- Alt bar: Prev, Undo, Reset, Hint, Next. Klavye: `Z` geri al, `R` sıfırla, `H` ipucu, `N` / `P` sonraki / önceki seviye.
- Renkler: sarı = Lumo (kaynak), açık mavi = hareketli ayna, gri = sabit ayna, kahverengi = duvar, yarı saydam gri = sis, karanlık / parlak kare = sönük / yanan fener.
- Turuncu çubuk = döner ayna (Ada 2): parlakken çalışıyor ve her hamlende bir kez döner, koyuyken durmuş. Dokununca durur ya da yeniden çalışır. Göbeği gri olan döner ayna durdurulamaz.
- Soluk sarı T = prizma (Ada 3): sapın ucundan giren ışık çubuğun iki ucundan çıkar; dokununca saat yönünde döner.
- Yarı saydam renkli kare = renk camı (Ada 4): dokun, seçilen cam yanıp söner; boş bir hücreye dokun, cam oraya taşınır. Seviyede koyu çerçeveli kaideler varsa cam sadece onlara bırakılır. Renkli fener sadece kendi rengindeki ışıkla yanar.
- Açık mavi blok = buz (Ada 5): dokun, sonra gitmesini istediğin yöndeki bir hücreye dokun; bir şeye çarpana kadar kayar. İçindeki çubuk donmuş aynadır.
- Mor halka = portal (Ada 6): ışın eşinden (ortası aynı renk) aynı yönde çıkar. Beyaz çerçeveli portal cam gibi taşınır.
- Lila çerçeveli fener = zamanlı fener (Ada 7): çerçevesi parlakken yanmış sayılır. **Wait** (ya da `W`) saati bir tik ilerletir, 1 hamle sayılır.
- Yeni seviyeler eklendiyse **Lumo → Graybox → Create Level Scene** ile sahneyi yeniden üret.
- Bu sahne sadece Faz 1 playtest'i içindir (`Scripts/Game/Dev/`). Gerçek sunum Faz 2'de yazılır.

## Unity olmadan
Core ve seviyeler Unity'siz de test edilir:
```bash
dotnet test tools/core-tests
dotnet run --project tools/level-validator
```
