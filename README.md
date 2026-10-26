# Lumo ve Sönen Fenerler

Küçük bir ışık ruhu olan Lumo'nun, ışığını aynalar ve prizmalarla yönlendirip sise gömülmüş yedi adanın fenerlerini yeniden yaktığı bir bulmaca macerası. 6'dan 99'a herkes için; Android ve iOS'ta, internetli ya da internetsiz oynanır.

- **Tür:** Işık yönlendirme bulmacası + hikaye
- **Platform:** Android 8+, iOS 15+
- **Yığın:** Unity 6 LTS (C#), Firebase (Auth, Firestore, Cloud Functions), GitHub Actions + GameCI
- **Modlar:** Hikaye (105 seviye), Günlük Bulmaca, Haftalık Meydan Okuma, Arkadaş Düellosu, Aile Modu
- **Durum:** Faz 0 · Ön üretim (dokümantasyon tamam, kod yok)

## Dokümantasyon
Başlangıç noktası: [docs/00-index.md](docs/00-index.md)

| | |
|---|---|
| Hikaye | [docs/02-hikaye.md](docs/02-hikaye.md) |
| Oyun tasarımı | [docs/04-oyun-tasarimi-gdd.md](docs/04-oyun-tasarimi-gdd.md) |
| Teknik mimari | [docs/06-teknik-mimari.md](docs/06-teknik-mimari.md) |
| Yol haritası | [docs/12-yol-haritasi.md](docs/12-yol-haritasi.md) |

## Claude ile geliştirme
Proje kuralları [CLAUDE.md](CLAUDE.md) içinde. Tekrarlayan işler için `.claude/skills/` altında yedi skill var: `level-design`, `story-writing`, `localization`, `unity-feature`, `firebase-backend`, `qa-playtest`, `release-build`.

## Sıradaki adım
[Faz 1 — Prototip](docs/12-yol-haritasi.md#faz-1--prototip-3-hafta): Unity projesini `unity/` altında oluştur, `Lumo.Core` ışın simülasyonunu ve çözücüyü yaz, ilk 10 seviyeyi gri kutu olarak oynat.
