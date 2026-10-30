# 03 · Diyalog Senaryosu ve Ses Tonu

Bu dosyanın sahne tabloları `unity/Assets/Localization/Tables/Dialogue.txt` ile birebir aynıdır (`LocTableTests` denetler).
Tablo kaynaktır; metni orada değiştir, buraya aynısını yaz. Hikâyenin bütünü ve sahne numaraları (1.1–7.5): [02](02-hikaye.md).

## Ses tonu kuralları
- Bir baloncuk **en fazla 2 satır**, satır başına en fazla ~40 karakter (TR). Uzun metin ikiye bölünür.
- Her baloncuğun yanında konuşanın portresi bulunur; okuma bilmeyen çocuk da kimin konuştuğunu anlar.
- Korkutucu kelime kullanılmaz ("ölüm", "yok etmek", "canavar" yasak). Sisli için "gölge", "o büyük gri şey" denir.
- Lumo konuşmaz; satırlarında `[SES: mutlu cıvıltı]` gibi ses ve animasyon notları bulunur. Lumo'nun konuşmaması
  bir eksik değil, anlatımın kendisidir: oyuncu Lumo'nun yerine karar verir, mimik ve hareket duyguyu taşır.
- Hikâyenin ana olayları diyalog okunmadan da anlaşılır: ışığın rengi (mutlu sarı, endişeli soluk mavi), sis yoğunluğu
  ve sinematikler aynı şeyi anlatır.
- Her satırın bir **loc anahtarı** vardır: `DLG_<ada>_<sahne>_<sıra>` (ör. `DLG_01_INTRO_03`).

## Karakter sesleri ve yayları
| Karakter | Ton | Yay | Örnek kalıp |
|---|---|---|---|
| Lumo | Sessiz; ses ve mimik | Merak → cesaret → şüphe → empati → bilinçli seçim | `[ANİM: ışığını kısar ve yere oturur]` |
| Nine Tüla | Sıcak, atasözlü | Öğretmen → öğrenmeye devam eden | "Bir feneri yakmayı bilmek başka, ne zaman kısacağını bilmek başka." |
| Bay Kabuk | Yavaş, abartılı, komik | Neşe → eski fenerleri hatırlayan tanık | "Harita tersse kaplumbağa da ters yüzmez!" |
| Sisli | Kısık, çekingen, kısa | Korku → saklanma → suçluluk → güven → ait olma | "Ben sadece bir gece... gözlerimi acıtmayan bir gece istedim." |
| Yan karakterler | Tek kelimelik espri + bilgi | — | Kıskaç: "Kıs kıs! Ayna buldum!" |

## Sahne iskeleti
| Sahne | Ne zaman | Amaç |
|---|---|---|
| ARRIVE | Adaya ilk varış (2–7) | Bay Kabuk varış esprisi + adanın sorunu |
| MECH (MIRROR, ROTOR, PRISM, GLASS, ICE, DIM, GATE...) | Yeni mekaniğin ilk seviyesi | Yan karakter mekaniği tanıtır, Nine Tüla tek cümleyle kuralı söyler |
| MID | Adanın ortası | Sisli hakkında bir gerçek |
| OUTRO | Adanın son seviyesinden sonra | Kristal parçası, fenerin adayı dönüştürmesi, sonraki adaya köprü |

## Ada 1 — Kırmızı Mercan (İlk ışık)

### Sahne INTRO (CIN_00 sonrası, seviye 1-1 öncesi; sahne 1.1)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_INTRO_01 | Nine Tüla | Aaa! Bir kıvılcım! Hem de gözleri var! | Oh! A spark! And it has eyes! |
| DLG_01_INTRO_02 | Lumo | [SES: şaşkın cıvıltı] [ANİM: zıplar] | [SFX: surprised chirp] [ANIM: hops] |
| DLG_01_INTRO_03 | Nine Tüla | Sana Lumo diyeceğim. Fenerimiz söndü, yavrum. | I'll call you Lumo. Our lighthouse went dark, dear. |
| DLG_01_INTRO_04 | Nine Tüla | Işığını fenere ulaştırabilir misin? | Can you send your light to the lamp? |

### Seviye 1-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_01_01 | Seviye başı | Işığın dümdüz gider. Fenere bak! | Your light goes straight. Look at the lamp! |
| TUT_01_02 | 5 sn hareketsiz | Lumo'ya dokun, ışığını çevir! | Tap Lumo to turn your light! |
| TUT_01_03 | Başarı | İşte böyle! Fener yandı! | That's it! The lamp is lit! |

### Sahne MIRROR (Kıskaç'ın aynası, sahne 1.2) · `01-03` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_MIRROR_01 | Kıskaç | Kıs kıs! Kayaların arasına sıkıştım! | Snip snip! I'm stuck between the rocks! |
| DLG_01_MIRROR_02 | Kıskaç | Ama kumda parlak bir şey buldum! | But I found something shiny in the sand! |
| DLG_01_MIRROR_03 | Nine Tüla | Ayna! Işık doğru gider, yavrum; onu döndüren aynadır. | A mirror! Light goes straight, dear; a mirror turns it. |
| DLG_01_MIRROR_04 | Nine Tüla | Aynaya dokun, çevir. Bakalım ışık nereye kaçacak. | Tap the mirror to turn it. Let's see where the light goes. |

### Sahne FOG (seviye 1-10 öncesi) · `01-10` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_FOG_01 | Kıskaç | Kıs kıs! Burası çok gri. Göremiyorum! | Snip snip! It's so gray here. I can't see! |
| DLG_01_FOG_02 | Nine Tüla | Sis ışığı yorar, yavrum. Bir sisten geçer... | Fog makes light tired, dear. It can cross one patch... |
| DLG_01_FOG_03 | Nine Tüla | ...ama ikincisinde söner. Etrafından dolaş. | ...but it fades in the second. Go around it. |
| DLG_01_FOG_04 | Lumo | [ANİM: sise bakar, ışığını toplar] [SES: kararlı cıvıltı] | [ANIM: looks at the fog, gathers its light] [SFX: determined chirp] |

### Sahne OUTRO (fenerin uyanışı ve ilk parça, sahne 1.3–1.4; seviye 1-15 sonrası, CIN_01)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_OUTRO_01 | Nine Tüla | Bak yavrum, küçücük bir kıvılcım bile koca bir kıyıyı uyandırabilir. | Look, dear: even a tiny spark can wake a whole shore. |
| DLG_01_OUTRO_02 | Nine Tüla | Bir de kırmızı bir kristal parçası! | And a red crystal piece! |
| DLG_01_OUTRO_03 | Nine Tüla | Gökkuşağı Kristali yedi adanın ışığını dengede tutardı. Öbür parçalar da bir yerlerde olmalı. | The Rainbow Crystal kept the light of all seven islands in balance. The other pieces must be out there. |
| DLG_01_OUTRO_04 | Bay Kabuk | Hı-hımm... Biri ada mı dedi? Ben götürürüm! | Hmm-hmm... Did someone say islands? I'll take you! |
| DLG_01_OUTRO_05 | Bay Kabuk | [ANİM: sırtındaki kulübenin kapısı açılır, içinden haritalar dökülür] | [ANIM: the door of the hut on his back swings open and maps tumble out] |
| DLG_01_OUTRO_06 | Bay Kabuk | Benim gemicilik kuralım basit: Harita tersse kaplumbağa da ters yüzmez! | My sailing rule is simple: if the map is upside down, the turtle still swims the right way up! |
| DLG_01_OUTRO_07 | Bay Kabuk | Yalnız biraz yavaşım. Sadece yüz yirmi yaşındayım! | I'm a little slow, though. I'm only a hundred and twenty! |

## Ada 2 — Turuncu Hasat (Yardımlaşma)

### Sahne ARRIVE (sessiz tarlalar, sahne 2.1)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_02_ARRIVE_01 | Bay Kabuk | Kara göründü! Turuncu Hasat Adası! | Land ho! Orange Harvest Island! |
| DLG_02_ARRIVE_02 | Bay Kabuk | Sadece üç günde geldik. Rekor! | Only three days. A new record! |
| DLG_02_ARRIVE_03 | Lumo | [SES: sevinçli cıvıltı] [ANİM: kabuktan atlar] | [SFX: happy chirp] [ANIM: hops off the shell] |
| DLG_02_ARRIVE_04 | Anne Balkabağı | Sis geldi, güneş gitti. Kabaklarım üşüyor. | The fog came, the sun left. My pumpkins are cold. |
| DLG_02_ARRIVE_05 | Anne Balkabağı | Fener yanarsa hasat kurtulur! | If the lighthouse shines, the harvest is saved! |

### Sahne ROTOR (dönen yel değirmenleri, sahne 2.2) · `02-01` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_02_ROTOR_01 | Çekirdek | Vıjjj! Değirmenin kanadında ayna var! | Whirr! There's a mirror on the windmill! |
| DLG_02_ROTOR_02 | Nine Tüla (uzaktan) | Döner ayna, sen her hamle yaptıkça döner. | A spinning mirror turns each time you move. |
| DLG_02_ROTOR_03 | Nine Tüla (uzaktan) | Doğru yöne gelince dokun, durdur. | When it faces the right way, tap to stop it. |
| DLG_02_ROTOR_04 | Çekirdek | Bir daha dokun, yine döner! Vıjjj! | Tap again and it spins! Whirr! |

### Seviye 2-1 öğretici
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_02_01 | Seviye başı | Turuncu ayna her hamlende döner. | The orange mirror turns on every move. |
| TUT_02_02 | 5 sn hareketsiz | Doğru yöne bakınca dokun, durdur! | Tap it when it faces the right way! |
| TUT_02_03 | Başarı | Rüzgar gibi! Fener yandı! | Like the wind! The lamp is lit! |

### Sahne MID (sis içindeki gölge, sahne 2.4, CIN_02) · `02-09` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_02_MID_01 | Çekirdek | Şşş! Tarlanın ucunda bir şey kıpırdadı! | Shh! Something moved at the end of the field! |
| DLG_02_MID_02 | Lumo | [ANİM: gözlerini kısıp sise bakar] [SES: meraklı cıvıltı] | [ANIM: squints into the fog] [SFX: curious chirp] |
| DLG_02_MID_03 | Bay Kabuk | Koca bir gölge... Bulut mu bu? | A huge shadow... Is that a cloud? |
| DLG_02_MID_04 | Bay Kabuk | Ben denizde çok gölge gördüm. Ama bu, gölgeden çok birinin saklanmaya çalışmasına benziyor. | I've seen plenty of shadows at sea. But this looks less like a shadow and more like someone trying to hide. |
| DLG_02_MID_05 | Lumo | [ANİM: gölge sise karışır, Lumo'nun ışığı bir an soluk maviye döner] | [ANIM: the shadow melts into the fog; for a moment Lumo's light turns pale blue] |

### Sahne OUTRO (hasadın kurtuluşu, Çekirdek'in tohumu, sahne 2.3)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_02_OUTRO_01 | Anne Balkabağı | Güneş gibi! Kabaklar yine turuncu! | Like the sun! The pumpkins are orange again! |
| DLG_02_OUTRO_02 | Çekirdek | Bakın! Turuncu bir kristal parçası! | Look! An orange crystal piece! |
| DLG_02_OUTRO_03 | Çekirdek | [ANİM: Lumo'ya minik bir tohum uzatır] Bu tohum gizli yolları sever! | [ANIM: holds out a tiny seed to Lumo] This seed loves secret paths! |
| DLG_02_OUTRO_04 | Anne Balkabağı | Sarı adadan mektup gelmiyor... Merak ettim. | No letters from the yellow island... I'm worried. |
| DLG_02_OUTRO_05 | Bay Kabuk | Sarı Kum mu? Hemen gideriz! Bir haftada! | Yellow Sands? We'll go right away! In a week! |

## Ada 3 — Sarı Kum (Dinlemek)

### Sahne ARRIVE (kayıp postalar, sahne 3.1)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_03_ARRIVE_01 | Bay Kabuk | Sarı Kum Adası! Tam bir haftada geldik. | Yellow Sands Island! Just one week, as I said. |
| DLG_03_ARRIVE_02 | Bay Kabuk | Yoksa iki hafta mıydı? Neyse! | Or was it two weeks? Never mind! |
| DLG_03_ARRIVE_03 | Hızlı | Sonunda biri geldi! Mektuplar yığıldı! Tık tık! | Finally, someone's here! Letters piled up! Tick tick! |
| DLG_03_ARRIVE_04 | Hızlı | Sisten yolu göremiyorum, kimseye götüremiyorum. | I can't see the roads in the fog. No deliveries. |
| DLG_03_ARRIVE_05 | Lumo | [ANİM: ışığını parlatır] [SES: kararlı cıvıltı] | [ANIM: glows brighter] [SFX: determined chirp] |

### Sahne PRISM (kumun altındaki prizma, sahne 3.2) · `03-01` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_03_PRISM_01 | Hızlı | Kumda bir cam buldum! T harfi gibi! Tık tık! | I found glass in the sand! Shaped like a T! |
| DLG_03_PRISM_02 | Nine Tüla (uzaktan) | O bir prizma. Işığı ikiye böler, yavrum. | That's a prism. It splits light in two, dear. |
| DLG_03_PRISM_03 | Nine Tüla (uzaktan) | Işığı T'nin sapından sok, iki yandan çıksın. | Send light up the T's stem; it comes out both sides. |
| DLG_03_PRISM_04 | Hızlı | İki fener birden! Benim gibi hızlı! | Two lamps at once! Fast, just like me! |

### Seviye 3-1 öğretici
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_03_01 | Seviye başı | Prizma ışığı ikiye böler. | The prism splits light in two. |
| TUT_03_02 | 5 sn hareketsiz | Prizmaya dokun, sapı Lumo'ya baksın! | Tap the prism so its stem faces Lumo! |
| TUT_03_03 | Başarı | İki fener birden yandı! | Two lamps lit at once! |

### Sahne MID (isimsiz mektup, sahne 3.3, CIN_03) · `03-09` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_03_MID_01 | Hızlı | Bu mektubun adresi yok. İmzası da yok. | This letter has no address. No signature either. |
| DLG_03_MID_02 | Hızlı | "Geceleri de bir ışık var. Gözlerimi kapatsam bile içim aydınlık kalıyor. Biraz karanlık istiyorum." | "There is a light even at night. Even with my eyes shut, it stays bright inside. I want a little darkness." |
| DLG_03_MID_03 | Lumo | [ANİM: mektuba eğilir, ışığı titrer] [SES: şaşkın cıvıltı] | [ANIM: leans over the letter, its light flickers] [SFX: puzzled chirp] |
| DLG_03_MID_04 | Bay Kabuk | Karanlık isteyen biri mi? Ne tuhaf. | Someone who wants darkness? How odd. |
| DLG_03_MID_05 | Bay Kabuk | Ben de öğle uykusunda gölge severim ama! | Mind you, I like a bit of shade for my afternoon nap! |

### Sahne OUTRO (sarı fener; Büyük Fener'in gece yarısı yumuşadığı, sahne 3.4)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_03_OUTRO_01 | Hızlı | Yollar parlıyor! Hepsini bugün dağıtırım! | The roads are shining! I'll deliver them all today! |
| DLG_03_OUTRO_02 | Hızlı | Ve bakın: sarı bir kristal parçası! Tık tık! | And look: a yellow crystal piece! Tap tap! |
| DLG_03_OUTRO_03 | Hızlı | Şu en eski mektup diyor ki Büyük Fener eskiden gece yarısı biraz yumuşarmış. | This oldest letter says the Great Lighthouse used to soften a little at midnight. |
| DLG_03_OUTRO_04 | Hızlı | Yeşil Orman'a mektup yollayamıyorum ama. Orman sisle dolmuş, diyorlar. | I can't send letters to the Green Forest, though. They say it's full of fog. |
| DLG_03_OUTRO_05 | Bay Kabuk | Ormana mı? Yüklen, Lumo! Ağır ağır gideriz. | To the forest? Hop on, Lumo! We'll go nice and slow. |

## Ada 4 — Yeşil Orman (Farklılıkları görmek)

### Sahne ARRIVE (renkleri kaybolan orman, sahne 4.1)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_04_ARRIVE_01 | Bay Kabuk | Ormanın kıyısındayız! Ağaçlar ne kadar uzun! | We've reached the forest! Such tall trees! |
| DLG_04_ARRIVE_02 | Bay Kabuk | Benim kadar yaşlı olanlar da var bence. | Some may be as old as me, I bet. |
| DLG_04_ARRIVE_03 | Gece Gözü | Hu-huu. Hoş geldin, küçük ışık. | Hoo-hoo. Welcome, little light. |
| DLG_04_ARRIVE_04 | Gece Gözü | Sis gelince ormanın renkleri soldu. | When the fog came, the forest lost its colors. |
| DLG_04_ARRIVE_05 | Lumo | [ANİM: bir yaprağa konar, yaprak hafifçe yeşillenir] [SES: umutlu cıvıltı] | [ANIM: lands on a leaf, the leaf turns a little greener] [SFX: hopeful chirp] |

### Sahne GLASS (görünmeyen yol, sahne 4.2) · `04-01` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_04_GLASS_01 | Gece Gözü | Hu-huu. Bu renkli camlar eski fenerden. | Hoo-hoo. These colored glasses are from the old lighthouse. |
| DLG_04_GLASS_02 | Nine Tüla (uzaktan) | Işık camdan geçince onun rengini alır. | Light takes the color of the glass it passes. |
| DLG_04_GLASS_03 | Nine Tüla (uzaktan) | Camı tut, ışığın yoluna taşı. | Pick up the glass and move it into the light. |
| DLG_04_GLASS_04 | Gece Gözü | Kırmızı fener, kırmızı ışık ister. | A red lamp wants red light. |

### Seviye 4-1 öğretici
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_04_01 | Seviye başı | Fener hangi rengi istiyor? Bak! | Which color does the lamp want? Look! |
| TUT_04_02 | 5 sn hareketsiz | Camı tut, ışığın yoluna bırak! | Pick up the glass, drop it in the light! |
| TUT_04_03 | Başarı | Renk tuttu! Fener yandı! | The color matched! The lamp is lit! |

### Sahne MIX (renklerin birleşmesi) · `04-04` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_04_MIX_01 | Gece Gözü | Hu-huu. Bu fener turuncu istiyor. | Hoo-hoo. This lamp wants orange. |
| DLG_04_MIX_02 | Nine Tüla (uzaktan) | Kırmızıyla sarı bir fenerde buluşursa... | If red and yellow meet at one lamp... |
| DLG_04_MIX_03 | Nine Tüla (uzaktan) | ...turuncu olur! Renkler birlikte güzel. | ...they make orange! Colors are lovely together. |

### Sahne MID (Sisli'yle ilk yakın karşılaşma ve Gece Gözü'nün gözlemi, sahne 4.3–4.4, CIN_04) · `04-09` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_04_MID_01 | Gece Gözü | Hu-huu. Sis her yerde aynı değil, fark ettin mi? | Hoo-hoo. The fog isn't the same everywhere, have you noticed? |
| DLG_04_MID_02 | Gece Gözü | Her sis aynı rüzgârdan doğmaz, Lumo. Bazıları gökyüzünden değil, birinin içinden yükselir. | Not every fog is born of the same wind, Lumo. Some rise not from the sky, but from inside someone. |
| DLG_04_MID_03 | Lumo | [ANİM: ağaçların arasında iri, gri bir şekil minik bir tavşana yol gösteriyor] | [ANIM: between the trees, a big grey shape is showing a tiny rabbit the way] |
| DLG_04_MID_04 | Sisli | Işık... çok parlak. | The light... it's too bright. |
| DLG_04_MID_05 | Lumo | [ANİM: şekil kaçar; ardında parlak ışığın hiç değmediği bir çiçek kalır] | [ANIM: the shape runs off, leaving behind a flower that bright light has never touched] |
| DLG_04_MID_06 | Gece Gözü | Korkma. Bence o da senden korktu. | Don't be afraid. I think it was afraid of you too. |

### Sahne OUTRO
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_04_OUTRO_01 | Gece Gözü | Hu-huu! Yapraklar yine yemyeşil! | Hoo-hoo! The leaves are green again! |
| DLG_04_OUTRO_02 | Gece Gözü | Yeşil kristal parçası da burada. | And here is the green crystal piece. |
| DLG_04_OUTRO_03 | Gece Gözü | O gri şey kuzeye, buzlara doğru gitti. | That gray one went north, toward the ice. |
| DLG_04_OUTRO_04 | Bay Kabuk | Buzlara mı? Brrr! Kabuğumu ısıtayım. | To the ice? Brrr! Let me warm up my shell. |
| DLG_04_OUTRO_05 | Lumo | [ANİM: Bay Kabuk'un şapkasına konar, ışığını ısıtır gibi parlatır] | [ANIM: sits on Bay Kabuk's hat and glows warmly] |

## Ada 5 — Mavi Buzul (Görünüşün ötesi)

### Sahne ARRIVE (donmuş köprü, sahne 5.1)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_05_ARRIVE_01 | Bay Kabuk | Brrr! Şapkam bile üşüdü. | Brrr! Even my hat is cold. |
| DLG_05_ARRIVE_02 | Kar | Merhaba! Biz Kar... | Hello! We're Kar... |
| DLG_05_ARRIVE_03 | Tane | ...ve Tane! Kızakla mı geldiniz? | ...and Tane! Did you come by sled? |
| DLG_05_ARRIVE_04 | Bay Kabuk | Kaplumbağayla geldik. Daha hızlı! | We came by turtle. Much faster! |
| DLG_05_ARRIVE_05 | Kar | Sis yüzünden buzlar hep gri... | The fog made all the ice gray... |

### Sahne ICE (buz bloklarını kaydırmak) · `05-01` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_05_ICE_01 | Tane | Bak! Bu buzun içinde ayna donmuş! | Look! A mirror is frozen in this ice! |
| DLG_05_ICE_02 | Nine Tüla (uzaktan) | Buzu it, yavrum. Bir şeye çarpana dek kayar. | Push the ice, dear. It slides until it hits something. |
| DLG_05_ICE_03 | Nine Tüla (uzaktan) | Aynası ışığın yoluna gelsin, gerisi kolay. | Get its mirror into the light. The rest is easy. |
| DLG_05_ICE_04 | Kar | Vıııız! Tıpkı bizim gibi kayıyor! | Whoosh! It slides just like us! |

### Seviye 5-1 öğretici
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_05_01 | Seviye başı | Buzun içindeki aynayı gördün mü? | Do you see the mirror inside the ice? |
| TUT_05_02 | 5 sn hareketsiz | Buzu kaydır, ışığın yoluna gelsin! | Slide the ice into the light! |
| TUT_05_03 | Başarı | Vıııız! Tam yerine kaydı! | Whoosh! Right into place! |

### Sahne MID (ayak izleri ve Lumo'nun ilk tereddüdü, sahne 5.2–5.3, CIN_05) · `05-09` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_05_MID_01 | Tane | Buraya bakın. Kocaman izler! | Look here. Huge footprints! |
| DLG_05_MID_02 | Kar | Ama yan yana, sık sık. Hiç koşmamış. | But close together, small steps. It never ran. |
| DLG_05_MID_03 | Tane | Kaçan biri değil bu... saklanan biri. | That's not someone running away... it's someone hiding. |
| DLG_05_MID_04 | Lumo | [ANİM: izleri izler; sonunda duvarlarına işaretler kazınmış küçük bir buz mağarası bulur] | [ANIM: follows the tracks to a little ice cave with marks scratched into its walls] |
| DLG_05_MID_05 | Lumo | [ANİM: geceleri sığınak arayan birinin işaretlerine bakar, ışığı soluk maviye döner] [SES: hüzünlü cıvıltı] | [ANIM: looks at the marks of someone searching for shelter at night; its light turns pale blue] [SFX: sad chirp] |
| DLG_05_MID_06 | Bay Kabuk | Üzülme, minik. Birini bulmak için yola çıktık. | Don't be sad, little one. We set out to find someone. |

### Sahne OUTRO (mavi parça; doğru açı, doğru ölçü, sahne 5.4)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_05_OUTRO_01 | Kar | Buzlar yine masmavi! | The ice is bright blue again! |
| DLG_05_OUTRO_02 | Tane | Mavi kristal parçası da burada! | And here's the blue crystal piece! |
| DLG_05_OUTRO_03 | Nine Tüla (uzaktan) | Gördün mü yavrum? Fazla parlak ışık buzu çatlatır. Doğru açı, doğru ölçü. | See, dear? Too bright a light cracks the ice. The right angle, the right amount. |
| DLG_05_OUTRO_04 | Kar | Gece gökyüzünde minik ışıklar vardı... | There were tiny lights in the night sky... |
| DLG_05_OUTRO_05 | Tane | ...hepsi mağaraya doğru uçtu! | ...they all flew toward the cave! |
| DLG_05_OUTRO_06 | Lumo | [ANİM: ışıkları görür, rengi yavaşça sarıya döner] [SES: meraklı cıvıltı] | [ANIM: sees the lights, slowly turns yellow again] [SFX: curious chirp] |

## Ada 6 — Lacivert Mağara (Empati ve güven)

### Sahne ARRIVE (Lumo'nun akrabaları, sahne 6.1; CIN_06A)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_ARRIVE_01 | Bay Kabuk | Mağara mı? Ben dışarıda beklerim. | A cave? I'll wait outside. |
| DLG_06_ARRIVE_02 | Bay Kabuk | Kabuğum tavana takılır, bilirsin. | My shell gets stuck on ceilings, you know. |
| DLG_06_ARRIVE_03 | Ateş böcekleri | Vızzz! Kuzen geldi! Işıklı kuzen! | Bzzz! Cousin's here! Glowing cousin! |
| DLG_06_ARRIVE_04 | Lumo | [ANİM: ateş böcekleriyle aynı ritimde parlar] [SES: neşeli cıvıltı] | [ANIM: blinks in rhythm with the fireflies] [SFX: happy chirp] |
| DLG_06_ARRIVE_05 | Ateş böcekleri | Derinde biri ağlıyor. Hep ağlıyor. | Someone deep inside is crying. Always crying. |
| DLG_06_ARRIVE_06 | Ateş böcekleri | Ama dikkat! Burada fazla parlamak yolları kapatır. | But careful! In here, shining too much closes the paths. |

### Sahne DIM (ışığı kısmak, sahne 6.2) · `06-01` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_DIM_01 | Ateş böcekleri | Şşş! Biz parlamayız, ışıldarız. | Shh! We don't blaze, we glimmer. |
| DLG_06_DIM_02 | Nine Tüla (uzaktan) | Işığını kısabilirsin, yavrum: parlak, yumuşak, kısık. | You can dim your light, dear: bright, soft, dim. |
| DLG_06_DIM_03 | Nine Tüla (uzaktan) | Işık düğmesine bas ya da Lumo'ya dokun. | Press the light button, or tap Lumo. |
| DLG_06_DIM_04 | Lumo | [ANİM: ışığını yavaşça kısar, gözleri yumuşar] [SES: fısıltı gibi cıvıltı] | [ANIM: slowly dims its light, its eyes soften] [SFX: whisper of a chirp] |
| DLG_06_DIM_05 | Nine Tüla (uzaktan) | Bir feneri yakmayı bilmek başka, ne zaman kısacağını bilmek başka. | Knowing how to light a lamp is one thing; knowing when to dim it is another. |

### Seviye 6-1 öğretici
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_06_01 | Seviye başı | Gri gölge parlak ışıktan çekiniyor. | The grey shadow shies away from bright light. |
| TUT_06_02 | 5 sn hareketsiz | Işık düğmesine bas, ışığını yumuşat! | Press the light button and soften your light! |
| TUT_06_03 | Başarı | Bak, sana yaklaştı! | Look, it came closer! |

### Sahne SHADE (uyuyan ateş böcekleri, karanlık köşeler) · `06-04` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_SHADE_01 | Ateş böcekleri | Vızzz! Şurada kardeşlerimiz uyuyor. | Bzzz! Our little ones are sleeping over there. |
| DLG_06_SHADE_02 | Nine Tüla (uzaktan) | Ay işaretli köşeler karanlık kalmalı, yavrum. | The corners with a moon must stay dark, dear. |
| DLG_06_SHADE_03 | Nine Tüla (uzaktan) | Işığı etraflarından dolaştır ya da iyice kıs. | Lead your light around them, or dim it right down. |
| DLG_06_SHADE_04 | Lumo | [ANİM: parmak uçlarında yürür gibi yavaşlar] [SES: sessiz cıvıltı] | [ANIM: slows down as if tiptoeing] [SFX: quiet chirp] |

### Sahne MID (duvardaki işaretler, Nine Tüla'nın itirafı) · `06-07` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_MID_01 | Ateş böcekleri | Duvarlarda işaretler var. Biri geceleri sığınacak yer aramış. | There are marks on the walls. Someone searched for shelter at night. |
| DLG_06_MID_02 | Lumo | [ANİM: işaretlere dokunur, ışığı soluk maviye döner] [SES: hüzünlü cıvıltı] | [ANIM: touches the marks; its light turns pale blue] [SFX: sad chirp] |
| DLG_06_MID_03 | Nine Tüla (uzaktan) | Ben fenerlerin hep yanması gerektiğini sanırdım, yavrum. | I always thought lamps should burn all the time, dear. |
| DLG_06_MID_04 | Nine Tüla (uzaktan) | Demek ki ben de her şeyi bilmiyormuşum. | So it turns out I don't know everything either. |

### Sahne FACE (yüzleşme, sahne 6.3–6.4, CIN_06B; kilit sahne) · `06-15` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_FACE_01 | Sisli | Gitme... yani... git. Işığın gözümü acıtıyor. | Don't go... I mean... go. Your light hurts my eyes. |
| DLG_06_FACE_02 | Lumo | [ANİM: ışığını kısar ve yere oturur] [SES: yumuşak cıvıltı] | [ANIM: dims its light and sits down] [SFX: soft chirp] |
| DLG_06_FACE_03 | Sisli | Beni aradıklarında ışığı daha da artırdılar. | When they searched for me, they turned the light up even more. |
| DLG_06_FACE_04 | Sisli | Saklandığım yerler bile gündüz gibi oldu. | Even my hiding places became as bright as day. |
| DLG_06_FACE_05 | Sisli | Ben sadece bir gece... gözlerimi acıtmayan bir gece istedim. | I only wanted one night... a night that didn't hurt my eyes. |
| DLG_06_FACE_06 | Lumo | [ANİM: önce kendi ışığına, sonra Sisli'nin gözlerine bakar; yalnızca kendi ışığını yumuşatır] | [ANIM: looks at its own light, then into Misty's eyes, and softens only its own glow] |
| DLG_06_FACE_07 | Sisli | Kristali kırdım. Herkesin yolunu kaybetmesine ben sebep oldum. | I broke the crystal. It's my fault everyone lost their way. |
| DLG_06_FACE_08 | Sisli | Bunu düzeltebilir miyiz? | Can we put it right? |
| DLG_06_FACE_09 | Lumo | [ANİM: elini uzatır ve bekler] [SES: umutlu cıvıltı] | [ANIM: holds out a hand and waits] [SFX: hopeful chirp] |

### Sahne OUTRO (ortak karar, sahne 6.5)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_OUTRO_01 | Sisli | [ANİM: Lumo'nun eline dokunur; mağaradaki sis ilk kez incelir] | [ANIM: touches Lumo's hand; the fog in the cave thins for the first time] |
| DLG_06_OUTRO_02 | Ateş böcekleri | Mağara parlıyor! Lacivert parça burada! | The cave is glowing! Here's the dark blue piece! |
| DLG_06_OUTRO_03 | Sisli | Hatamı düzeltmek istiyorum. Son parçanın yerini biliyorum. | I want to make up for my mistake. I know where the last piece is. |
| DLG_06_OUTRO_04 | Sisli | Kulede. Benimle... gelir misin? | In the tower. Will you... come with me? |
| DLG_06_OUTRO_05 | Lumo | [ANİM: Sisli'nin yanına süzülür, hafif sarı parlar] | [ANIM: floats to Misty's side, glowing soft yellow] |
| DLG_06_OUTRO_06 | Bay Kabuk | İkinizi birden mi taşıyacağım? Peki! Ağır ağır. | I'm carrying both of you? Fine! Slow and steady. |

### Sahne PORTAL (Usta Adaları: portallar) · `06-M1` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_PORTAL_01 | Ateş böcekleri | Bu taş halkalardan geçen, öbüründen çıkar! | Go into one stone ring, come out of the other! |
| DLG_06_PORTAL_02 | Nine Tüla (uzaktan) | Işık bir kapıdan girer, eşinden çıkar. | Light enters one door and leaves its twin. |
| DLG_06_PORTAL_03 | Nine Tüla (uzaktan) | Aynı yöne gider, yavrum. Hiç dönmez. | It keeps going the same way, dear. |
| DLG_06_PORTAL_04 | Ateş böcekleri | Beyaz kenarlı halkayı taşıyabilirsin! Vızzz! | You can carry the white-rimmed ring! Bzzz! |

## Ada 7 — Mor Saat Kulesi (Dengeyi yeniden kurmak)

### Sahne ARRIVE (bozuk saatler, Bay Kabuk'un hatırladıkları, sahne 7.1)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_ARRIVE_01 | Bay Kabuk | Son ada! Tam zamanında geldik. | The last island! Right on time. |
| DLG_07_ARRIVE_02 | Tik | Tam zamanında mı? Üç gün geciktiniz. Tik-tak. | On time? You're three days late. Tick-tock. |
| DLG_07_ARRIVE_03 | Bay Kabuk | Bu kuleyi hatırlıyorum! Eskiden buranın fenerleri gece yarısı dinlenirdi. | I remember this tower! Long ago its lamps rested at midnight. |
| DLG_07_ARRIVE_04 | Sisli | Kule çok parlak olacak... değil mi? | The tower will be so bright... won't it? |
| DLG_07_ARRIVE_05 | Tik | Belki de olmaz. Işığın da bir saati var. | Maybe not. Light has a clock too. |

### Sahne GATE (sıralı kapılar) · `07-01` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_GATE_01 | Tik | Bu kapılar sırayla açılır. Önce bir, sonra iki. Tik-tak. | These gates open in order. First one, then two. Tick-tock. |
| DLG_07_GATE_02 | Nine Tüla (uzaktan) | Noktaları say, yavrum: kaç nokta varsa sırası odur. | Count the dots, dear: that's the gate's turn. |
| DLG_07_GATE_03 | Nine Tüla (uzaktan) | Açılan kapı açık kalır. Sonra ışığını başka yere götür. | An open gate stays open. Then take your light somewhere else. |
| DLG_07_GATE_04 | Tik | Sırayı şaşırırsan bir şey olmaz. Saat seni bekler. | If you mix up the order, nothing breaks. The clock will wait. |

### Seviye 7-1 öğretici
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_07_01 | Seviye başı | Önce tek noktalı kapıya ışık gönder! | First send light to the gate with one dot! |
| TUT_07_02 | 5 sn hareketsiz | Lumo'yu çevir, sıradaki kapıyı bul! | Turn Lumo and find the next gate! |
| TUT_07_03 | Başarı | Hepsi sırayla açıldı! | They opened one after another! |

### Sahne DAYNIGHT (gündüz ve gece kapıları) · `07-04` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_DAYNIGHT_01 | Tik | Sarı ışık gündüz kapısını açar. | Yellow light opens the day gate. |
| DLG_07_DAYNIGHT_02 | Tik | Mavi ışık da gece kapısını. Tik-tak. | And blue light opens the night gate. Tick-tock. |
| DLG_07_DAYNIGHT_03 | Sisli | Gecenin de mi kapısı var? Benim için de mi? | The night has a gate too? For me as well? |

### Sahne MID (yedi rengin buluşması, sahne 7.2) · `07-07` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_MID_01 | Tik | Güneş hep parlamaz. Gece de gelir. Tik-tak. | The sun doesn't always shine. Night comes too. Tick-tock. |
| DLG_07_MID_02 | Tik | Işık da zaman gibi ayarlanır. | Light can be set, just like time. |
| DLG_07_MID_03 | Sisli | Yani gece... yumuşak bir ışık olabilir mi? | So at night... could there be a softer light? |
| DLG_07_MID_04 | Lumo | [ANİM: ışığını yavaşça kısıp açar, nefes alır gibi] [SES: umutlu cıvıltı] | [ANIM: slowly dims and brightens, as if breathing] [SFX: hopeful chirp] |
| DLG_07_MID_05 | Nine Tüla (uzaktan) | Eski düzen her adaya aynı ışığı veriyordu. Belki de hata oradaydı. | The old system gave every island the same light. Maybe that was the mistake. |

### Final aşama 1 — Yolları birleştir · `07-12` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_FINAL1_01 | Nine Tüla | Büyük Fener'in kalbindeyiz, yavrum. Yedi kanal, yedi ada. | We're in the heart of the Great Lighthouse, dear. Seven channels, seven islands. |
| DLG_07_FINAL1_02 | Tik | Önce yolları birleştir. Işık her yere ulaşmalı. | First, join the paths. The light must reach everywhere. |

### Final aşama 2 — Renkleri dağıt · `07-13` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_FINAL2_01 | Tik | Şimdi renkleri dağıt. Hiçbir ada ötekinin ışığını almasın. | Now share out the colors. No island should take another's light. |

### Final aşama 3 — Zamanı ayarla · `07-14` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_FINAL3_01 | Tik | Zamanı ayarla. Fenerler sırayla yansın, sırayla dinlensin. Tik-tak. | Set the time. Let the lamps light in turn, and rest in turn. Tick-tock. |
| DLG_07_FINAL3_02 | Bay Kabuk | Hepsi aynı anda en parlak olmak zorunda değil ki! | They don't all have to be at their brightest at once! |

### Final aşama 4 — Sisli için yer aç · `07-15` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_FINAL4_01 | Sisli | Son kanalın yanında boş bir yer var. | There's an empty space beside the last channel. |
| DLG_07_FINAL4_02 | Nine Tüla | Orayı aydınlatma, yavrum. Yumuşak bir alacakaranlık bırak. | Don't light it up, dear. Leave a soft twilight there. |
| DLG_07_FINAL4_03 | Sisli | Benim için... bir yer mi? | A place... for me? |
| DLG_07_FINAL4_04 | Lumo | [ANİM: başını sallar, ışığını yumuşatır] [SES: sıcak cıvıltı] | [ANIM: nods and softens its light] [SFX: warm chirp] |

### Sahne OUTRO (alacakaranlık döngüsü ve Büyük Fener, sahne 7.4–7.5; CIN_FIN)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_OUTRO_01 | Tik | Son parça! Mor ve parlak. Tik-tak. | The last piece! Purple and bright. Tick-tock. |
| DLG_07_OUTRO_02 | Nine Tüla | Yedi renk bir araya geldi, yavrum. | The seven colors are together again, dear. |
| DLG_07_OUTRO_03 | Lumo | [ANİM: Büyük Fener yeniden yanar; yedi renk sırayla parlar, sonra yumuşar ve geceye döner] | [ANIM: the Great Lighthouse lights again; seven colors glow in turn, then soften into the night] |
| DLG_07_OUTRO_04 | Nine Tüla | [ANİM: Sisli'ye küçük bir fener uzatır] Bu senin. Gözlerini acıtmaz. | [ANIM: hands Misty a little lantern] This is yours. It won't hurt your eyes. |
| DLG_07_OUTRO_05 | Sisli | Bu ışığa ben de bakabilirim. | I can look at this light too. |
| DLG_07_OUTRO_06 | Bay Kabuk | Demek sonunda doğru rotayı bulduk. Biraz ışık, biraz karanlık... ve hiç acele etmemek! | So we found the right course at last. A little light, a little dark... and never any hurry! |
| DLG_07_OUTRO_07 | Lumo | [ANİM: Sisli'nin omzuna konar, yedi renkte parlar] [SES: mutlu cıvıltı] | [ANIM: lands on Misty's shoulder, glowing in seven colors] [SFX: happy chirp] |
| DLG_07_OUTRO_08 | Nine Tüla | Birlikte yaşamak herkesin aynı olması değil; herkesin kendine yer bulabilmesidir. | Living together isn't everyone being the same; it's everyone finding a place of their own. |

### Sahne CLOCK (Usta Adaları: zamanlı fenerler) · `07-M1` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_07_CLOCK_01 | Tik | Bu fenerler sadece kendi saatinde yanar. Tik-tak. | These lamps only light at their own time. Tick-tock. |
| DLG_07_CLOCK_02 | Nine Tüla (uzaktan) | Her hamlen saati bir tik ilerletir, yavrum. | Every move you make ticks the clock once, dear. |
| DLG_07_CLOCK_03 | Nine Tüla (uzaktan) | Beklemen gerekirse saat düğmesine bas. | If you need to wait, press the clock button. |
| DLG_07_CLOCK_04 | Tik | Ama bekleme de hamledir. Tik-tak. | But waiting is a move too. Tick-tock. |

## Seviye içi geri bildirim cümleleri (rastgele havuz)
- Başarı: `FB_WIN_01..10` ("Harika!", "Işık ustası!", "Nine Tüla gurur duyuyor!")
- 3 yıldız: `FB_3STAR_01..05` ("Kusursuz!", "Tek hamle bile fazla değil!")
- Takılma (Hikâye modu, 20 sn): `FB_STUCK_01..05` ("Bir aynayı çevirmeyi dene.")
- Asla olumsuz geri bildirim yok ("Yanlış!", "Başaramadın" kullanılmaz). Sisli'nin geri çekilmesi de ceza değildir:
  oyuncu ışığı yumuşatıp yeniden dener.

### Sahne NIGHT (Gece Bulmacaları, final sonrası) · `06-N1` öncesi
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_NIGHT_01 | Sisli | Gündüz senin, Lumo. Ama gece... gece benim bahçem. | Daytime is yours, Lumo. But night... night is my garden. |
| DLG_06_NIGHT_02 | Sisli | Burada bazı köşeler karanlık kalmak ister. Ateş böcekleri öyle uyur. | Here some corners want to stay dark. That is how the fireflies sleep. |
| DLG_06_NIGHT_03 | Lumo | [ANİM: ışığını yarıya kısar] [SES: meraklı cıvıltı] | [ANIM: dims its light halfway] [SFX: curious chirp] |
| DLG_06_NIGHT_04 | Sisli | Işığını gerektiği kadar yak. Ne fazla, ne az. Bana göster. | Shine only as much as you need. Not too much, not too little. Show me. |

### Sahne NIGHT_END (gecenin sonu) · `06-N8` sonrası
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_NIGHT_END_01 | Sisli | Gece hiç bu kadar huzurlu olmamıştı. | The night has never been this peaceful. |
| DLG_06_NIGHT_END_02 | Sisli | Karanlık da ışık da aynı gökyüzünü paylaşıyor. Sen bunu bana öğrettin. | Dark and light share the same sky. You taught me that. |
| DLG_06_NIGHT_END_03 | Lumo | [ANİM: Sisli'nin yanına oturur, birlikte yıldızlara bakarlar] | [ANIM: sits next to Misty; they watch the stars together] |
