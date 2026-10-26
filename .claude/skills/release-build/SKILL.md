---
name: release-build
description: Lumo için Android (AAB) veya iOS (Xcode/TestFlight) build alırken, sürüm numarası artırırken, CHANGELOG ve store notu yazarken, CI build/release workflow'u kurarken veya store gönderimine hazırlanırken kullan.
---

# Build ve Yayın

## Önce oku
- `docs/14-yayin-store.md`: kimlikler, imzalama, CI/CD hattı, store kontrol listeleri
- `docs/13-test-qa.md`: release kalite kapısı

## Değişmez kurallar
- Keystore, sertifika, `google-services.json`, `GoogleService-Info.plist`, store API anahtarları **repoya girmez**, sohbete yazılmaz; sadece CI secret'ları.
- Store'a yükleme, yayına alma, kademeli yayını artırma ve prod Firebase deploy'u **kullanıcı açıkça istemeden yapılmaz**.
- Prod build'ler sadece CI'dan çıkar; yerel build'ler dev/staging içindir.

## Sürüm çıkarma
1. `CHANGELOG.md`'ye yeni bölüm: Eklenenler / Değişenler / Düzeltilenler.
2. `unity/ProjectSettings/ProjectSettings.asset` → `bundleVersion` = `MAJOR.MINOR.PATCH` (build numarasını CI verir).
3. Store notları TR + EN (en fazla 500 karakter, çocukların da okuyabileceği sade dil).
4. `qa-playtest` skill'i ile release adayı kontrolü.
5. Kullanıcı onaylarsa tag: `git tag v<sürüm>` (push yine kullanıcı onayıyla).

## Yerel dev build
```bash
# Android (GameCI'daki build metoduyla aynı)
"$UNITY" -batchmode -nographics -projectPath unity -buildTarget Android -executeMethod Lumo.Editor.BuildScript.BuildAndroidDev -quit
# iOS: Xcode projesi üretir
"$UNITY" -batchmode -nographics -projectPath unity -buildTarget iOS -executeMethod Lumo.Editor.BuildScript.BuildIOSDev -quit
```
`BuildScript` Faz 1'de yazılır: scripting define'ları (`LUMO_DEV` / `LUMO_PROD`), Firebase config seçimi, Addressables build.

## CI workflow'ları (`.github/workflows/`)
| Dosya | Tetik | İş |
|---|---|---|
| `test.yml` | PR | EditMode, korpus, sim-parity, functions, rules |
| `build-dev.yml` | main push | Android → Firebase App Distribution, iOS → TestFlight dahili |
| `release.yml` | `v*` tag | Staging build → onay → prod build → Play dahili kanal + App Store Connect |
| `functions-deploy.yml` | `v*` tag, functions değişti | `production` ortam onayı ile deploy |

## Store gönderimi
`docs/14` "Gönderim öncesi kontrol listesi"ni madde madde doldur ve kullanıcıya göster. Data Safety / App Privacy cevaplarını `docs/10` veri envanterinden üret; envanterle uyuşmayan bir şey varsa gönderimi durdur ve kullanıcıya bildir.
