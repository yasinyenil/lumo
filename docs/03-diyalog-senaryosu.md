# 03 · Diyalog Senaryosu ve Ses Tonu

## Ses tonu kuralları
- Bir baloncuk **en fazla 2 satır**, satır başına en fazla ~40 karakter (TR). Uzun metin ikiye bölünür.
- Her baloncuğun yanında bir **duygu ikonu** (😊 😮 😢 🤔) ve gerekirse nesne ikonu (ayna, prizma) bulunur; okuma bilmeyen çocuk da anlar.
- Korkutucu kelime kullanılmaz ("ölüm", "yok etmek", "canavar" yasak). Sisli için "gölge", "o büyük gri şey" denir.
- Lumo konuşmaz; satırlarında `[SES: mutlu cıvıltı]` gibi ses ve animasyon notları bulunur.
- Her satırın bir **loc anahtarı** vardır: `DLG_<ada>_<sahne>_<sıra>` (ör. `DLG_01_INTRO_03`). Metinler `Assets/Localization/` tablolarına bu anahtarla girer.

## Karakter sesleri
| Karakter | Ton | Örnek kalıp |
|---|---|---|
| Nine Tüla | Sıcak, atasözlü | "Sabreden derviş, ışığına kavuşur." |
| Bay Kabuk | Yavaş, abartılı, komik | "Bu dalgalar mı? Benim gençliğimde dalgalar dağ gibiydi!" |
| Sisli | Kısık, çekingen, kısa | "Ben... sadece biraz karanlık istedim." |
| Yan karakterler | Tek kelimelik espri + bilgi | Kıskaç: "Kıs kıs! Ayna buldum!" |

## Ada 1 — Kırmızı Mercan (tam senaryo, şablon olarak)

### Sahne INTRO (CIN_00 sonrası, seviye 1-1 öncesi)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_INTRO_01 | Nine Tüla | Aaa! Bir kıvılcım! Hem de gözleri var! | Oh! A spark! And it has eyes! |
| DLG_01_INTRO_02 | Lumo | [SES: şaşkın cıvıltı] [ANİM: zıplar] | [SFX: surprised chirp] |
| DLG_01_INTRO_03 | Nine Tüla | Sana Lumo diyeceğim. Fenerimiz söndü, yavrum. | I'll call you Lumo. Our lighthouse went dark, dear. |
| DLG_01_INTRO_04 | Nine Tüla | Işığını fenere ulaştırabilir misin? | Can you send your light to the lamp? |

### Seviye 1-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) |
|---|---|---|
| TUT_01_01 | Seviye başı | Işığın dümdüz gider. Fenere bak! |
| TUT_01_02 | 5 sn hareketsiz | Lumo'ya dokun, ışığını çevir! |
| TUT_01_03 | Başarı | İşte böyle! Fener yandı! |

### Sahne MIRROR (seviye 1-3 öncesi)
| Anahtar | Konuşan | Metin (TR) |
|---|---|---|
| DLG_01_MIRROR_01 | Kıskaç | Kıs kıs! Kumda parlak bir şey buldum! |
| DLG_01_MIRROR_02 | Nine Tüla | Ayna! Işık doğru gider, yavrum; onu döndüren aynadır. |
| DLG_01_MIRROR_03 | Nine Tüla | Aynaya dokun, çevir. Bakalım ışık nereye kaçacak. |

### Sahne OUTRO (seviye 1-15 sonrası, CIN_01)
| Anahtar | Konuşan | Metin (TR) |
|---|---|---|
| DLG_01_OUTRO_01 | Nine Tüla | Bak! Kırmızı bir kristal parçası! |
| DLG_01_OUTRO_02 | Nine Tüla | Diğer adalarda da parçalar olmalı... |
| DLG_01_OUTRO_03 | Bay Kabuk | Hı-hımm... Biri ada mı dedi? Ben götürürüm! |
| DLG_01_OUTRO_04 | Bay Kabuk | Yalnız biraz yavaşım. Sadece yüz yirmi yaşındayım! |

## Ada 2 — Turuncu Hasat (tam senaryo)
Yan karakterler: **Anne Balkabağı** (çiftçi, sıcak ama telaşlı) ve en küçükleri **Çekirdek** (her şeye "Vıjjj!" der). Nine Tüla bu adada yoktur; ipuçlarını "uzaktan" seslenir.

### Sahne ARRIVE (adaya ilk varış, haritada 2-1 açılırken)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_02_ARRIVE_01 | Bay Kabuk | 😊 | Kara göründü! Turuncu Hasat Adası! | Land ho! Orange Harvest Island! |
| DLG_02_ARRIVE_02 | Bay Kabuk | 😊 | Sadece üç günde geldik. Rekor! | Only three days. A new record! |
| DLG_02_ARRIVE_03 | Lumo | 😊 | [SES: sevinçli cıvıltı] [ANİM: kabuktan atlar] | [SFX: happy chirp] [ANIM: hops off the shell] |
| DLG_02_ARRIVE_04 | Anne Balkabağı | 😢 | Sis geldi, güneş gitti. Kabaklarım üşüyor. | The fog came, the sun left. My pumpkins are cold. |
| DLG_02_ARRIVE_05 | Anne Balkabağı | 🤔 | Fener yanarsa hasat kurtulur! | If the lighthouse shines, the harvest is saved! |

### Sahne ROTOR (MECH, seviye 2-1 öncesi; `02-01` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_02_ROTOR_01 | Çekirdek | 😮 | Vıjjj! Değirmenin kanadında ayna var! | Whirr! There's a mirror on the windmill! |
| DLG_02_ROTOR_02 | Nine Tüla (uzaktan) | 😊 | Döner ayna, sen her hamle yaptıkça döner. | A spinning mirror turns each time you move. |
| DLG_02_ROTOR_03 | Nine Tüla (uzaktan) | 😊 | Doğru yöne gelince dokun, durdur. | When it faces the right way, tap to stop it. |
| DLG_02_ROTOR_04 | Çekirdek | 😊 | Bir daha dokun, yine döner! Vıjjj! | Tap again and it spins! Whirr! |

### Seviye 2-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_02_01 | Seviye başı | Turuncu ayna her hamlende döner. | The orange mirror turns on every move. |
| TUT_02_02 | 5 sn hareketsiz | Doğru yöne bakınca dokun, durdur! | Tap it when it faces the right way! |
| TUT_02_03 | Başarı | Rüzgar gibi! Fener yandı! | Like the wind! The lamp is lit! |

### Sahne MID (seviye 2-8 sonrası; `02-09` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_02_MID_01 | Çekirdek | 😮 | Şşş! Tarlanın ucunda bir şey kıpırdadı! | Shh! Something moved at the field's edge! |
| DLG_02_MID_02 | Lumo | 🤔 | [ANİM: gözlerini kısıp sise bakar] [SES: meraklı cıvıltı] | [ANIM: squints into the fog] [SFX: curious chirp] |
| DLG_02_MID_03 | Bay Kabuk | 🤔 | Koca bir gölge... Bulut mu bu? | A big shadow... Is that a cloud? |
| DLG_02_MID_04 | Bay Kabuk | 😮 | Bulutlar bu kadar utangaç olmaz ki. | Clouds aren't usually this shy. |
| DLG_02_MID_05 | Lumo | 🤔 | [ANİM: gölge sise karışır, Lumo başını yana eğer] | [ANIM: the shadow fades into the fog, Lumo tilts its head] |

### Sahne OUTRO (seviye 2-15 sonrası, CIN_02)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_02_OUTRO_01 | Anne Balkabağı | 😊 | Güneş gibi! Kabaklar yine turuncu! | Like the sun! My pumpkins are orange again! |
| DLG_02_OUTRO_02 | Çekirdek | 😮 | Bakın! Turuncu bir kristal parçası! | Look! An orange crystal piece! |
| DLG_02_OUTRO_03 | Anne Balkabağı | 🤔 | Sarı adadan mektup gelmiyor... Merak ettim. | No letters from the Yellow island... I wonder why. |
| DLG_02_OUTRO_04 | Bay Kabuk | 😊 | Sarı Kum mu? Hemen gideriz! Bir haftada! | Yellow Sands? Off we go! In just a week! |

## Ada 3 — Sarı Kum (tam senaryo)
Yan karakter: deve kuşu postacı **Hızlı**. Çok hızlı konuşur, cümlelerini "Tık tık!" diye kapatır. Mektupları gagasında taşır.

### Sahne ARRIVE (adaya ilk varış, haritada 3-1 açılırken)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_03_ARRIVE_01 | Bay Kabuk | 😊 | Sarı Kum Adası! Tam bir haftada geldik. | Yellow Sands Island! Just one week, as I said. |
| DLG_03_ARRIVE_02 | Bay Kabuk | 🤔 | Yoksa iki hafta mıydı? Neyse! | Or was it two weeks? Never mind! |
| DLG_03_ARRIVE_03 | Hızlı | 😮 | Sonunda biri geldi! Mektuplar yığıldı! Tık tık! | Finally, someone's here! Letters piled up! Tick tick! |
| DLG_03_ARRIVE_04 | Hızlı | 😢 | Sisten yolu göremiyorum, kimseye götüremiyorum. | I can't see the roads in the fog. No deliveries. |
| DLG_03_ARRIVE_05 | Lumo | 😊 | [ANİM: ışığını parlatır] [SES: kararlı cıvıltı] | [ANIM: glows brighter] [SFX: determined chirp] |

### Sahne PRISM (MECH, seviye 3-1 öncesi; `03-01` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_03_PRISM_01 | Hızlı | 😮 | Kumda bir cam buldum! T harfi gibi! Tık tık! | I found glass in the sand! Shaped like a T! |
| DLG_03_PRISM_02 | Nine Tüla (uzaktan) | 😊 | O bir prizma. Işığı ikiye böler, yavrum. | That's a prism. It splits light in two, dear. |
| DLG_03_PRISM_03 | Nine Tüla (uzaktan) | 😊 | Işığı T'nin sapından sok, iki yandan çıksın. | Send light up the T's stem; it comes out both sides. |
| DLG_03_PRISM_04 | Hızlı | 😊 | İki fener birden! Benim gibi hızlı! | Two lamps at once! Fast, just like me! |

### Seviye 3-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_03_01 | Seviye başı | Prizma ışığı ikiye böler. | The prism splits light in two. |
| TUT_03_02 | 5 sn hareketsiz | Prizmaya dokun, sapı Lumo'ya baksın! | Tap the prism so its stem faces Lumo! |
| TUT_03_03 | Başarı | İki fener birden yandı! | Two lamps lit at once! |

### Sahne MID (seviye 3-8 sonrası; `03-09` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_03_MID_01 | Hızlı | 🤔 | Bu mektubun adresi yok. İmzası da yok. | This letter has no address. No name, either. |
| DLG_03_MID_02 | Hızlı | 😮 | Sadece tek satır: "Lütfen biraz karanlık..." | Just one line: "Please, a little darkness..." |
| DLG_03_MID_03 | Lumo | 🤔 | [ANİM: mektuba eğilir, ışığı titrer] [SES: şaşkın cıvıltı] | [ANIM: leans over the letter, its glow flickers] [SFX: puzzled chirp] |
| DLG_03_MID_04 | Bay Kabuk | 🤔 | Karanlık isteyen biri mi? Ne tuhaf. | Someone who wants darkness? How odd. |
| DLG_03_MID_05 | Bay Kabuk | 😊 | Ben de öğle uykusunda gölge severim ama! | Then again, I like shade for my nap too! |

### Sahne OUTRO (seviye 3-15 sonrası, CIN_03)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_03_OUTRO_01 | Hızlı | 😊 | Yollar parlıyor! Hepsini bugün dağıtırım! | The roads are shining! I'll deliver them all today! |
| DLG_03_OUTRO_02 | Hızlı | 😮 | Ve bakın: sarı bir kristal parçası! Tık tık! | And look: a yellow crystal piece! Tick tick! |
| DLG_03_OUTRO_03 | Hızlı | 😢 | Yeşil Orman'a mektup yollayamıyorum ama. | But I can't send letters to Green Forest. |
| DLG_03_OUTRO_04 | Hızlı | 🤔 | Orman sisle dolmuş, diyorlar. | They say the forest is full of fog. |
| DLG_03_OUTRO_05 | Bay Kabuk | 😊 | Ormana mı? Yüklen, Lumo! Ağır ağır gideriz. | To the forest? Hop on, Lumo! Slow and steady. |

## Ada 2–7 sahne iskeleti
Her ada şu sahne kalıbını izler; tam metinler `story-writing` skill'i ile bu tabloya göre üretilir:

| Sahne | Seviye | Amaç |
|---|---|---|
| ARRIVE | x-1 öncesi | Bay Kabuk varış espirisi + adanın sorunu |
| MECH | yeni mekaniğin ilk seviyesi | Yan karakter mekaniği tanıtır (2–3 satır) |
| MID | x-8 sonrası | Hikaye ipucu (Sisli ile ilgili) |
| OUTRO | x-15 sonrası | Kristal parçası, sonraki adaya köprü |

### Ana hikaye vuruşları (yazarlar için)
| Ada | MID ipucu | OUTRO köprüsü |
|---|---|---|
| 2 Turuncu | Sisin içinde iri bir gölge | "Sarı adadan mektup gelmiyor..." |
| 3 Sarı | "Lütfen biraz karanlık..." notu | "Orman sisle dolmuş" |
| 4 Yeşil | "Birinin ağladığı yerde sis koyulaşır" | Sisli'nin kaçışı, buza doğru |
| 5 Mavi | Saklanan birinin izleri, Lumo maviye döner | Ateş böcekleri mağaraya çağırır |
| 6 Lacivert | Yüzleşme (CIN_06B) | Sisli: "Kulede son parça var. Benimle gelir misin?" |
| 7 Mor | Tik: "Işık da zaman gibi ayarlanır" | CIN_FIN |

### CIN_06B yüzleşme (kilit sahne, tam metin)
| Anahtar | Konuşan | Metin (TR) |
|---|---|---|
| DLG_06_FACE_01 | Sisli | Gitme... yani... git. Işığın gözümü acıtıyor. |
| DLG_06_FACE_02 | Lumo | [ANİM: ışığını kısar, soluk mavi olur] [SES: yumuşak cıvıltı] |
| DLG_06_FACE_03 | Sisli | Ben kırmak istemedim. Sadece biraz karanlık istedim. |
| DLG_06_FACE_04 | Sisli | Hep saklandım. Hep tek başıma. |
| DLG_06_FACE_05 | Lumo | [ANİM: Sisli'nin yanına oturur] |
| DLG_06_FACE_06 | Nine Tüla (uzaktan) | Bazen en güçlü ışık, en kısık olanıdır. |
| DLG_06_FACE_07 | Sisli | Bana... kızmıyor musun? |
| DLG_06_FACE_08 | Lumo | [ANİM: başını sallar, hafif sarı parlar] |

## Seviye içi geri bildirim cümleleri (rastgele havuz)
- Başarı: `FB_WIN_01..10` ("Harika!", "Işık ustası!", "Nine Tüla gurur duyuyor!")
- 3 yıldız: `FB_3STAR_01..05` ("Kusursuz!", "Tek hamle bile fazla değil!")
- Takılma (Keşif modu, 20 sn): `FB_STUCK_01..05` ("Bir aynayı çevirmeyi dene.")
- Asla olumsuz geri bildirim yok ("Yanlış!", "Başaramadın" kullanılmaz).
