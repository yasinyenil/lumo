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
| DLG_01_INTRO_02 | Lumo | [SES: şaşkın cıvıltı] [ANİM: zıplar] | [SFX: surprised chirp] [ANIM: hops] |
| DLG_01_INTRO_03 | Nine Tüla | Sana Lumo diyeceğim. Fenerimiz söndü, yavrum. | I'll call you Lumo. Our lighthouse went dark, dear. |
| DLG_01_INTRO_04 | Nine Tüla | Işığını fenere ulaştırabilir misin? | Can you send your light to the lamp? |

### Seviye 1-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_01_01 | Seviye başı | Işığın dümdüz gider. Fenere bak! | Your light goes straight. Look at the lamp! |
| TUT_01_02 | 5 sn hareketsiz | Lumo'ya dokun, ışığını çevir! | Tap Lumo to turn your light! |
| TUT_01_03 | Başarı | İşte böyle! Fener yandı! | That's it! The lamp is lit! |

### Sahne MIRROR (seviye 1-3 öncesi; `01-03` `storyTrigger`)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_MIRROR_01 | Kıskaç | Kıs kıs! Kumda parlak bir şey buldum! | Snip snip! I found something shiny in the sand! |
| DLG_01_MIRROR_02 | Nine Tüla | Ayna! Işık doğru gider, yavrum; onu döndüren aynadır. | A mirror! Light goes straight, dear; a mirror turns it. |
| DLG_01_MIRROR_03 | Nine Tüla | Aynaya dokun, çevir. Bakalım ışık nereye kaçacak. | Tap the mirror to turn it. Let's see where the light goes. |

### Sahne FOG (seviye 1-10 öncesi; `01-10` `storyTrigger`)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_FOG_01 | Kıskaç | Kıs kıs! Burası çok gri. Göremiyorum! | Snip snip! It's so gray here. I can't see! |
| DLG_01_FOG_02 | Nine Tüla | Sis ışığı yorar, yavrum. Bir sisten geçer... | Fog makes light tired, dear. It can cross one patch... |
| DLG_01_FOG_03 | Nine Tüla | ...ama ikincisinde söner. Etrafından dolaş. | ...but it fades in the second. Go around it. |
| DLG_01_FOG_04 | Lumo | [ANİM: sise bakar, ışığını toplar] [SES: kararlı cıvıltı] | [ANIM: looks at the fog, gathers its light] [SFX: determined chirp] |

### Sahne OUTRO (seviye 1-15 sonrası, CIN_01)
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_01_OUTRO_01 | Nine Tüla | Bak! Kırmızı bir kristal parçası! | Look! A red crystal piece! |
| DLG_01_OUTRO_02 | Nine Tüla | Diğer adalarda da parçalar olmalı... | There must be pieces on the other islands too... |
| DLG_01_OUTRO_03 | Bay Kabuk | Hı-hımm... Biri ada mı dedi? Ben götürürüm! | Hmm-hmm... Did someone say island? I'll take you! |
| DLG_01_OUTRO_04 | Bay Kabuk | Yalnız biraz yavaşım. Sadece yüz yirmi yaşındayım! | I'm a bit slow, though. I'm only a hundred and twenty! |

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

## Ada 4 — Yeşil Orman (tam senaryo)
Yan karakter: bilge baykuş **Gece Gözü**. Yavaş ve yumuşak konuşur, sözüne "Hu-huu" diye başlar. Sisli'yi suçlamaz; onun hakkında ilk ipucunu verir.

### Sahne ARRIVE (adaya ilk varış, haritada 4-1 açılırken)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_04_ARRIVE_01 | Bay Kabuk | 😮 | Ormanın kıyısındayız! Ağaçlar ne kadar uzun! | We've reached the forest! Such tall trees! |
| DLG_04_ARRIVE_02 | Bay Kabuk | 😊 | Benim kadar yaşlı olanlar da var bence. | Some may be as old as me, I bet. |
| DLG_04_ARRIVE_03 | Gece Gözü | 😊 | Hu-huu. Hoş geldin, küçük ışık. | Hoo-hoo. Welcome, little light. |
| DLG_04_ARRIVE_04 | Gece Gözü | 😢 | Sis gelince ormanın renkleri soldu. | When the fog came, the forest lost its colors. |
| DLG_04_ARRIVE_05 | Lumo | 😊 | [ANİM: bir yaprağa konar, yaprak hafifçe yeşillenir] [SES: umutlu cıvıltı] | [ANIM: lands on a leaf, the leaf turns a little greener] [SFX: hopeful chirp] |

### Sahne GLASS (MECH, seviye 4-1 öncesi; `04-01` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_04_GLASS_01 | Gece Gözü | 😊 | Hu-huu. Bu renkli camlar eski fenerden. | Hoo-hoo. These colored glasses are from the old lighthouse. |
| DLG_04_GLASS_02 | Nine Tüla (uzaktan) | 😊 | Işık camdan geçince onun rengini alır. | Light takes the color of the glass it passes. |
| DLG_04_GLASS_03 | Nine Tüla (uzaktan) | 😊 | Camı tut, ışığın yoluna taşı. | Pick up the glass and move it into the light. |
| DLG_04_GLASS_04 | Gece Gözü | 🤔 | Kırmızı fener, kırmızı ışık ister. | A red lamp wants red light. |

### Seviye 4-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_04_01 | Seviye başı | Fener hangi rengi istiyor? Bak! | Which color does the lamp want? Look! |
| TUT_04_02 | 5 sn hareketsiz | Camı tut, ışığın yoluna bırak! | Pick up the glass, drop it in the light! |
| TUT_04_03 | Başarı | Renk tuttu! Fener yandı! | The color matched! The lamp is lit! |

### Sahne MIX (seviye 4-4 öncesi; `04-04` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_04_MIX_01 | Gece Gözü | 🤔 | Hu-huu. Bu fener turuncu istiyor. | Hoo-hoo. This lamp wants orange. |
| DLG_04_MIX_02 | Nine Tüla (uzaktan) | 😊 | Kırmızıyla sarı bir fenerde buluşursa... | If red and yellow meet at one lamp... |
| DLG_04_MIX_03 | Nine Tüla (uzaktan) | 😊 | ...turuncu olur! Renkler birlikte güzel. | ...they make orange! Colors are lovely together. |

### Sahne MID (seviye 4-8 sonrası; `04-09` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_04_MID_01 | Gece Gözü | 🤔 | Hu-huu. Sis her yerde aynı değil, fark ettin mi? | Hoo-hoo. The fog isn't the same everywhere. Did you notice? |
| DLG_04_MID_02 | Gece Gözü | 😢 | Birinin ağladığı yerde sis koyulaşır. | Where someone cries, the fog grows thick. |
| DLG_04_MID_03 | Lumo | 😮 | [ANİM: ağaçların arasında iri, gri, yumuşak bir şekil görür] [SES: şaşkın cıvıltı] | [ANIM: sees a big, gray, soft shape between the trees] [SFX: surprised chirp] |
| DLG_04_MID_04 | Sisli | 😢 | Işık... çok parlak. | The light... too bright. |
| DLG_04_MID_05 | Lumo | 😢 | [ANİM: şekil ağaçların arasına kaçar, Lumo'nun ışığı titrer] | [ANIM: the shape slips away into the trees, Lumo's glow flickers] |
| DLG_04_MID_06 | Gece Gözü | 😊 | Korkma. Bence o da senden korktu. | Don't be scared. I think it was scared of you, too. |

### Sahne OUTRO (seviye 4-15 sonrası, CIN_04)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_04_OUTRO_01 | Gece Gözü | 😊 | Hu-huu! Yapraklar yine yemyeşil! | Hoo-hoo! The leaves are green again! |
| DLG_04_OUTRO_02 | Gece Gözü | 😮 | Yeşil kristal parçası da burada. | And here is the green crystal piece. |
| DLG_04_OUTRO_03 | Gece Gözü | 🤔 | O gri şey kuzeye, buzlara doğru gitti. | That gray one went north, toward the ice. |
| DLG_04_OUTRO_04 | Bay Kabuk | 😮 | Buzlara mı? Brrr! Kabuğumu ısıtayım. | To the ice? Brrr! Let me warm up my shell. |
| DLG_04_OUTRO_05 | Lumo | 😊 | [ANİM: Bay Kabuk'un şapkasına konar, ışığını ısıtır gibi parlatır] | [ANIM: sits on Bay Kabuk's hat and glows warmly] |

## Ada 5 — Mavi Buzul (tam senaryo)
Yan karakterler: penguen ikizler **Kar** ve **Tane**. Birinin başladığı cümleyi öbürü bitirir; ikisi de kaymayı çok sever ("Vıııız!").

### Sahne ARRIVE (adaya ilk varış, haritada 5-1 açılırken)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_05_ARRIVE_01 | Bay Kabuk | 😮 | Brrr! Şapkam bile üşüdü. | Brrr! Even my hat is cold. |
| DLG_05_ARRIVE_02 | Kar | 😊 | Merhaba! Biz Kar... | Hello! We're Kar... |
| DLG_05_ARRIVE_03 | Tane | 😊 | ...ve Tane! Kızakla mı geldiniz? | ...and Tane! Did you come by sled? |
| DLG_05_ARRIVE_04 | Bay Kabuk | 😊 | Kaplumbağayla geldik. Daha hızlı! | We came by turtle. Much faster! |
| DLG_05_ARRIVE_05 | Kar | 😢 | Sis yüzünden buzlar hep gri... | The fog made all the ice gray... |

### Sahne ICE (MECH, seviye 5-1 öncesi; `05-01` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_05_ICE_01 | Tane | 😮 | Bak! Bu buzun içinde ayna donmuş! | Look! A mirror is frozen in this ice! |
| DLG_05_ICE_02 | Nine Tüla (uzaktan) | 😊 | Buzu it, yavrum. Bir şeye çarpana dek kayar. | Push the ice, dear. It slides until it hits something. |
| DLG_05_ICE_03 | Nine Tüla (uzaktan) | 😊 | Aynası ışığın yoluna gelsin, gerisi kolay. | Get its mirror into the light. The rest is easy. |
| DLG_05_ICE_04 | Kar | 😊 | Vıııız! Tıpkı bizim gibi kayıyor! | Whoosh! It slides just like us! |

### Seviye 5-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_05_01 | Seviye başı | Buzun içindeki aynayı gördün mü? | Do you see the mirror inside the ice? |
| TUT_05_02 | 5 sn hareketsiz | Buzu kaydır, ışığın yoluna gelsin! | Slide the ice into the light! |
| TUT_05_03 | Başarı | Vıııız! Tam yerine kaydı! | Whoosh! Right into place! |

### Sahne MID (seviye 5-8 sonrası; `05-09` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_05_MID_01 | Tane | 🤔 | Buraya bakın. Kocaman izler! | Look here. Huge footprints! |
| DLG_05_MID_02 | Kar | 🤔 | Ama yan yana, sık sık. Hiç koşmamış. | But close together. It never ran. |
| DLG_05_MID_03 | Tane | 😢 | Kaçan biri değil bu... saklanan biri. | It wasn't running away... it was hiding. |
| DLG_05_MID_04 | Lumo | 😢 | [ANİM: izlere bakar, ışığı ilk kez soluk maviye döner] [SES: hüzünlü cıvıltı] | [ANIM: looks at the tracks, its glow turns pale blue for the first time] [SFX: sad chirp] |
| DLG_05_MID_05 | Bay Kabuk | 😊 | Üzülme, minik. Birini bulmak için yola çıktık. | Don't be sad, little one. We set out to find someone. |

### Sahne OUTRO (seviye 5-15 sonrası, CIN_05)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_05_OUTRO_01 | Kar | 😊 | Buzlar yine masmavi! | The ice is bright blue again! |
| DLG_05_OUTRO_02 | Tane | 😮 | Mavi kristal parçası da burada! | And here's the blue crystal piece! |
| DLG_05_OUTRO_03 | Kar | 🤔 | Gece gökyüzünde minik ışıklar vardı... | Last night there were tiny lights in the sky... |
| DLG_05_OUTRO_04 | Tane | 🤔 | ...hepsi mağaraya doğru uçtu! | ...they all flew toward the cave! |
| DLG_05_OUTRO_05 | Lumo | 😊 | [ANİM: ışıkları görür, rengi yavaşça sarıya döner] [SES: meraklı cıvıltı] | [ANIM: sees the lights, slowly turns yellow again] [SFX: curious chirp] |

## Ada 6 — Lacivert Mağara (tam senaryo)
Yan karakter: **ateş böceği kolonisi**. Hep birlikte konuşurlar (tek baloncuk, çok küçük yüz); Lumo'ya "kuzen" derler. Orta sahne CIN_06B yüzleşmesidir (aşağıda tam metin).

### Sahne ARRIVE (adaya ilk varış, haritada 6-1 açılırken)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_06_ARRIVE_01 | Bay Kabuk | 🤔 | Mağara mı? Ben dışarıda beklerim. | A cave? I'll wait outside. |
| DLG_06_ARRIVE_02 | Bay Kabuk | 😊 | Kabuğum tavana takılır, bilirsin. | My shell gets stuck on ceilings, you know. |
| DLG_06_ARRIVE_03 | Ateş böcekleri | 😊 | Vızzz! Kuzen geldi! Işıklı kuzen! | Bzzz! Cousin's here! Glowing cousin! |
| DLG_06_ARRIVE_04 | Lumo | 😊 | [ANİM: ateş böcekleriyle aynı ritimde parlar] [SES: neşeli cıvıltı] | [ANIM: blinks in rhythm with the fireflies] [SFX: cheerful chirp] |
| DLG_06_ARRIVE_05 | Ateş böcekleri | 🤔 | Derinde biri ağlıyor. Hep ağlıyor. | Someone deep inside is crying. Always crying. |

### Sahne PORTAL (MECH, seviye 6-1 öncesi; `06-01` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_06_PORTAL_01 | Ateş böcekleri | 😮 | Bu taş halkalardan geçen, öbüründen çıkar! | Go into one stone ring, come out of the other! |
| DLG_06_PORTAL_02 | Nine Tüla (uzaktan) | 😊 | Işık bir kapıdan girer, eşinden çıkar. | Light enters one door and leaves its twin. |
| DLG_06_PORTAL_03 | Nine Tüla (uzaktan) | 😊 | Aynı yöne gider, yavrum. Hiç dönmez. | It keeps going the same way, dear. |
| DLG_06_PORTAL_04 | Ateş böcekleri | 😊 | Beyaz kenarlı halkayı taşıyabilirsin! Vızzz! | You can carry the white-rimmed ring! Bzzz! |

### Seviye 6-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_06_01 | Seviye başı | Aynı renk göbekli halkalar eştir. | Rings with the same center are twins. |
| TUT_06_02 | 5 sn hareketsiz | Işığı halkaya gönder! | Send the light into a ring! |
| TUT_06_03 | Başarı | Bir yerden girdi, öbür yerden çıktı! | In one side, out the other! |

### Sahne MID (seviye 6-8 sonrası; `06-09` `storyTrigger`, CIN_06B)
Tam metin aşağıda "CIN_06B yüzleşme" tablosunda (`DLG_06_FACE_01..08`). `06-09`'un `storyTrigger`'ı `DLG_06_FACE`'tir.

### Sahne OUTRO (seviye 6-15 sonrası, CIN_06)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_06_OUTRO_01 | Ateş böcekleri | 😊 | Mağara parlıyor! Lacivert parça burada! | The cave is glowing! Here's the dark blue piece! |
| DLG_06_OUTRO_02 | Sisli | 😢 | Kulede son parça var. | The last piece is in the tower. |
| DLG_06_OUTRO_03 | Sisli | 🤔 | Benimle... gelir misin? | Will you... come with me? |
| DLG_06_OUTRO_04 | Lumo | 😊 | [ANİM: Sisli'nin elini tutar gibi yanına süzülür, hafif sarı parlar] | [ANIM: floats to Sisli's side as if holding its hand, glows soft yellow] |
| DLG_06_OUTRO_05 | Bay Kabuk | 😮 | İkisini birden mi taşıyacağım? Peki! Ağır ağır. | I'm carrying both of you? Fine! Slow and steady. |

## Ada 7 — Mor Saat Kulesi (tam senaryo)
Yan karakter: saatçi kedi **Tik**. Her cümlesini bir saat sesiyle bitirir ("Tik-tak."). Sisli bu adada artık yol arkadaşıdır.

### Sahne ARRIVE (adaya ilk varış, haritada 7-1 açılırken)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_07_ARRIVE_01 | Bay Kabuk | 😊 | Son ada! Tam zamanında geldik. | The last island! Right on time. |
| DLG_07_ARRIVE_02 | Tik | 🤔 | Tam zamanında mı? Üç gün geciktiniz. Tik-tak. | On time? You're three days late. Tick-tock. |
| DLG_07_ARRIVE_03 | Sisli | 😢 | Kule çok parlak olacak... değil mi? | The tower will be so bright... won't it? |
| DLG_07_ARRIVE_04 | Tik | 😊 | Belki de olmaz. Işığın da bir saati var. | Maybe not. Light has a clock too. |

### Sahne CLOCK (MECH, seviye 7-1 öncesi; `07-01` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_07_CLOCK_01 | Tik | 😊 | Bu fenerler sadece kendi saatinde yanar. Tik-tak. | These lamps only light at their own time. Tick-tock. |
| DLG_07_CLOCK_02 | Nine Tüla (uzaktan) | 😊 | Her hamlen saati bir tik ilerletir, yavrum. | Every move you make ticks the clock once, dear. |
| DLG_07_CLOCK_03 | Nine Tüla (uzaktan) | 😊 | Beklemen gerekirse saat düğmesine bas. | If you need to wait, press the clock button. |
| DLG_07_CLOCK_04 | Tik | 🤔 | Ama bekleme de hamledir. Tik-tak. | But waiting is a move too. Tick-tock. |

### Seviye 7-1 öğretici (ipucu baloncukları)
| Anahtar | Tetik | Metin (TR) | Metin (EN) |
|---|---|---|---|
| TUT_07_01 | Seviye başı | Fenerin çerçevesi parlıyor mu? | Is the lamp's frame glowing? |
| TUT_07_02 | 5 sn hareketsiz | Saat düğmesine bas, zamanı bekle! | Press the clock button and wait! |
| TUT_07_03 | Başarı | Tam saatinde! | Right on time! |

### Sahne MID (seviye 7-8 sonrası; `07-09` `storyTrigger`)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_07_MID_01 | Tik | 🤔 | Güneş hep parlamaz. Gece de gelir. Tik-tak. | The sun doesn't always shine. Night comes too. |
| DLG_07_MID_02 | Tik | 😊 | Işık da zaman gibi ayarlanır. | Light can be set, just like time. |
| DLG_07_MID_03 | Sisli | 😮 | Yani gece... yumuşak bir ışık olabilir mi? | So at night... could there be a softer light? |
| DLG_07_MID_04 | Lumo | 😊 | [ANİM: ışığını yavaşça kısıp açar, nefes alır gibi] [SES: umutlu cıvıltı] | [ANIM: slowly dims and brightens, like breathing] [SFX: hopeful chirp] |

### Sahne OUTRO (seviye 7-15 sonrası, CIN_FIN öncesi)
| Anahtar | Konuşan | Duygu | Metin (TR) | Metin (EN) |
|---|---|---|---|---|
| DLG_07_OUTRO_01 | Tik | 😊 | Son parça! Mor ve parlak. Tik-tak. | The last piece! Purple and bright. Tick-tock. |
| DLG_07_OUTRO_02 | Nine Tüla | 😊 | Yedi renk bir araya geldi, yavrum. | The seven colors are together again, dear. |
| DLG_07_OUTRO_03 | Sisli | 🤔 | Gündüz parlak, gece yumuşak... | Bright by day, soft by night... |
| DLG_07_OUTRO_04 | Sisli | 😊 | Bu ışığa ben de bakabilirim. | I can look at this light too. |
| DLG_07_OUTRO_05 | Lumo | 😊 | [ANİM: Sisli'nin omzuna konar, yedi renkte parlar] [SES: mutlu cıvıltı] | [ANIM: lands on Sisli's shoulder, glows in seven colors] [SFX: happy chirp] |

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
| Anahtar | Konuşan | Metin (TR) | Metin (EN) |
|---|---|---|---|
| DLG_06_FACE_01 | Sisli | Gitme... yani... git. Işığın gözümü acıtıyor. | Don't go... I mean... go. Your light hurts my eyes. |
| DLG_06_FACE_02 | Lumo | [ANİM: ışığını kısar, soluk mavi olur] [SES: yumuşak cıvıltı] | [ANIM: dims its light, turns pale blue] [SFX: soft chirp] |
| DLG_06_FACE_03 | Sisli | Ben kırmak istemedim. Sadece biraz karanlık istedim. | I didn't mean to break it. I only wanted a little darkness. |
| DLG_06_FACE_04 | Sisli | Hep saklandım. Hep tek başıma. | I always hid. Always on my own. |
| DLG_06_FACE_05 | Lumo | [ANİM: Sisli'nin yanına oturur] | [ANIM: sits down next to Sisli] |
| DLG_06_FACE_06 | Nine Tüla (uzaktan) | Bazen en güçlü ışık, en kısık olanıdır. | Sometimes the strongest light is the softest one. |
| DLG_06_FACE_07 | Sisli | Bana... kızmıyor musun? | You're... not angry with me? |
| DLG_06_FACE_08 | Lumo | [ANİM: başını sallar, hafif sarı parlar] | [ANIM: shakes its head, glows soft yellow] |

## Seviye içi geri bildirim cümleleri (rastgele havuz)
- Başarı: `FB_WIN_01..10` ("Harika!", "Işık ustası!", "Nine Tüla gurur duyuyor!")
- 3 yıldız: `FB_3STAR_01..05` ("Kusursuz!", "Tek hamle bile fazla değil!")
- Takılma (Keşif modu, 20 sn): `FB_STUCK_01..05` ("Bir aynayı çevirmeyi dene.")
- Asla olumsuz geri bildirim yok ("Yanlış!", "Başaramadın" kullanılmaz).
