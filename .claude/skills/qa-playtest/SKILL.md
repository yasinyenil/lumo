---
name: qa-playtest
description: Lumo için testleri çalıştırırken, test planı hazırlarken, release adayını kontrol ederken, playtest oturumu planlarken veya playtest notlarından rapor yazarken kullan. Otomatik test komutlarını, zorunlu senaryoları ve playtest rapor şablonunu içerir.
---

# QA ve Playtest

## Önce oku
- `docs/13-test-qa.md`: test piramidi, zorunlu senaryolar, cihaz matrisi, playtest protokolü, release kalite kapısı

## Otomatik testlerin tamamı
```bash
dotnet test tools/core-tests
dotnet run --project tools/level-validator
"$UNITY" -batchmode -nographics -projectPath unity -runTests -testPlatform EditMode -testResults artifacts/editmode.xml
"$UNITY" -batchmode -nographics -projectPath unity -executeMethod Lumo.Editor.LevelValidator.ValidateAllCli -quit
"$UNITY" -batchmode -nographics -projectPath unity -runTests -testPlatform PlayMode -testResults artifacts/playmode.xml
npm --prefix tools/sim-parity test
firebase emulators:exec --project lumo-dev "npm --prefix functions test"
```
Sonuçları raporlarken başarısız testi adıyla ve hata çıktısıyla ver. Çalıştırılamayan adım varsa "çalıştırılmadı" de, geçti deme.

## Release adayı kontrolü
1. Tüm otomatik testler.
2. `docs/13` zorunlu senaryolar 1–10: her biri için Geçti / Kaldı / Denenmedi tablosu.
3. Cihaz matrisi smoke testi (insan gerekir; Claude bunu sadece kontrol listesi olarak hazırlar).
4. `docs/10` sürüm kontrol listesi.
5. `docs/14` gönderim öncesi kontrol listesi.

## Playtest planlama
- Grup, yaş, kişi sayısı, test edilecek seviyeler, sorulacak sorular (`docs/13` protokolü).
- Çocuk katılımcılar için yazılı ebeveyn onayı; video/ses kaydı yok; isim yerine `Ç1, Ç2...`, `Y1, Y2...` kodları.

## Playtest rapor şablonu
Dosya: `docs/playtest/YYYY-MM-DD-<grup>.md`
```markdown
# Playtest · <tarih> · <grup>
- Build: <sürüm> · Cihaz: <cihaz> · Mod: Keşif/Usta
- Katılımcılar: Ç1 (7), Ç2 (8), Y1 (34) ...

## Ölçümler
| Seviye | Ort. süre | Takılan | İpucu kullanan | Bırakan |
|---|---|---|---|---|

## Gözlemler
- [Ç1] 01-04: aynaya basılı tuttu, döndürmeyi bulamadı (45 sn)

## Alıntılar
- Ç2: "..."

## Bulgular ve öneriler
| # | Bulgu | Kanıt | Önem | Öneri | Doküman |
|---|---|---|---|---|---|

## Karar
- Hemen düzelt: ...
- Sonraki faza: ...
```
Bulgular ilgili `docs/` dosyasına (ör. zorluk eğrisi `docs/05`) ve faz görev listesine (`docs/12`) işlenir.
