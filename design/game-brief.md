# Game Brief: İstenmeyen Miras

## In your words
`C:\Users\metef\Downloads\mvp_plan_revised.md` (Unity çoklu ajan MVP dokümanı; brief alanlarını oradan çeker, tamamı orada).
1. Yeni lanet: sen seç → Kemik Sunakları, 2 lanetten biri seçilir
2. Çark: sen seç → iğnenin gösterdiği lanet geçer, diğerleri kaybolur
3. Hedef: sen seç → kapıya ulaş; her ölüm temel statları %10 düşürür, 5. iskeletten sonra soy biter
4. Hissiyat: sen seç → hızlı ve agresif
5. Görünüm: sen seç → karanlık zindan, yandan takip kamera, piksel art
6. Zorluk: sen seç → ilk tehlike 30–60. saniyede, ilk ölüm ~2. dakika
7. Dilim mi test mi: sen seç → baştan sona dilim
After play: belirli noktaları netleştirmem gerek. Harita üzerinde durmak istiyorum. Haritada bir kulenın tepesine çıkma hissiyatını vermek istiyorum. Oyun doğrudan dikey olmasın ama tırmanma hissiyatı olsun. Ne önerirsin
After play: Zikzak kule (önerim)
After play: Sıradaki iterasyonu yapmadan önce oyunun hikayesini de eklemek istiyorum. Bu sayede gelecek güncellemelerinde bu hikayeyi baz alarak devam edebilirsin. → hikaye: design/narrative/story.md
After play: Projeyi unity'de devam ettirmek istiyorum, ayrıca daha sonradan kendi assetlerimi ekleyebilirim. → Unity 6000.3.30f1, repo kökü; tasarım kaydı: design/unity-slice.md
After play: Ardından mevcut hikayeme göre oyun mekanikleri, map ve düşmanlar gibi kısımları güncelle ve geliştirmeye başla.

**Pitch:** Yarı ölü bir iskeletsin; her ölümde soyun bir sonraki iskeleti daha zayıf ama kemiklerine işlenmiş lanetlerle daha tuhaf doğuyor.

**Genre:** action-roguelite + platformer (yandan görünüm)

**Controls:** A/D yürü · W veya Space zıpla (duvara yapışıkken wall jump) · sol tık fare yönüne Ters C yakın vuruş · sağ tık fare yönüne büyü mermisi (mana) · Tab basılı lanet envanteri (hover tooltip) *(inferred (strong))*

**Question:** Zayıflayıp lanetlerle yeni mekanikler kazanmak (öl → çark → miras) bir sonraki iskeleti oynamayı istetiyor mu?

**Hooks:** Her lanet "stat bedeli + yeni mekanik + ölüm şartı" üçlüsü; ölünce dönen Vasiyet Ruleti hangi lanetin soya geçeceğini seçer.

**Intent:** staged failure *(provisional)* — her ölüm soyu zayıflatır, 5. iskelette biter.

## Look and references
- Look: Karanlık orta çağ kulesi, piksel art; katlar zikzak yükselir, pencerelerden ve dış duvardan görünen dünya tırmandıkça alçalır (orman ve köy → tepeler → bulutların üstü), alt katlar sıcak meşale turuncusu, üst katlar soğuk ruh mavisi. Kemik beyazı iskelet (oyuncu, okunaklı ve parlak), soğuk taş grisi zemin ve duvarlar; lanet ve rün efektleri mor, zehir/asit/ruh sisi yeşili, tehlike ve can kızılı. İmza detay: aktif lanetler iskeletin kemiklerinde yanan mor rün çizgileri olarak görünür. Every figure drawn, no emoji, no plain circles. *(provisional)*
- References: Planın kendisi; Dead Cells (yandan aksiyon-roguelite akıcılığı) *(guessed)*
- View: 2D · Camera: yandan takip, gidilen yöne biraz önden bakar, sıradan zıplamalarda sabit

## First minute
Başlangıç Lanetli Mirası kartı açılır (ör. "Kırık Zırhın Mirası: hasar +%10, hız -%20"), tek tuşla kabul edilir. İskelet bir mezardan doğar. Kulenin mahzeninde (Kat 1) yürüme ve zıplama; bir Veba Gulyabanisi koşarak gelir, Ters C vuruşu onu knockback ile savurur. Katın sonunda bir şaft: wall jump yaparak Kat 2'ye tırmanılır. Hemen orada ilk Kemik Sunağı iki lanet sunar; seçilen lanet kemiklerde mor rün olarak yanar ve yeni mekanik hemen hissedilir (ör. mermi duvardan sekip arkadaki düşmanı vurur). Kanca burada karşılığını verir.

## Challenge
İlk tehlike 30–60. saniyede: Gulyabani ve sarkaç balta birlikte. İlk ölüm ~2. dakika. Her ölüm temel statları %10 düşürür; N>1 lanet varsa Vasiyet Ruleti döner, tek lanet kalır ve iskelet son sunak/kontrol noktasında doğar. Lanet ölüm şartları (asit çukuru, 3+ lanet) ve 5. iskeletin ölümü soyu bitirir. Adalet Kuralı: rulet tek başına Game Over tetiklemez. Bölümün ikinci yarısında Dread Knight + Gargoyle çapraz ateşi ve basınç plakalı tuzaklar. *(provisional)*

## Core loop
- Bölümde ilerle: zıpla, wall jump, Ters C ve büyüyle düşman temizle, tuzaklardan kaç
- Kemik Sunağı'nda yeni lanet al: zayıfla ama yeni mekanik kazan
- Öl → (N>1 ise) Vasiyet Ruleti → tek lanet ve %10 zayıf statlarla sonraki iskelet
- Kapıya ulaş = kazan; soy tükenirse Game Over, yeni mirasla baştan
- Leads: roguelite run'ı ve neyin aktarıldığını; platformer hareketi ve kamerayı yönetir

## Goal & fail state
- Soy tükenmeden kulenin tepesindeki Taç Odası'nın kapısına ulaş *(provisional)*
- 5. iskeletin ölümü veya bir lanet ölüm şartı → soy tükendi, Game Over, yeniden başla

## Features
- [x] Başlangıç Lanetli Mirası (rastgele 1 miras: küçük buff + belirgin debuff)
- [x] Hareket: koşma, değişken zıplama, wall jump, gizli kalıntıyla açılan double jump, affedici zıplama
- [x] Dövüş: fare yönüne Ters C yay vuruşu + knockback, fare yönüne büyü mermisi
- [x] 6 Kemik Laneti (plandaki bedel, mekanik ve şartlarla) ve Kemik Sunakları
- [x] Vasiyet Ruleti: N renkli dilimli çark, sonuç RNG ile önceden seçilir, ease-out ile seçilen dilimde durur
- [x] 4 enemy kinds, each attacking differently: Veba Gulyabanisi, Lanetli Gargoyle, Dread Knight, Nekromanser Totemi
- [x] Kule: 6 kat zikzak + Taç Odası; katlar arası farklı geçişler (wall jump şaftı, kırık merdiven, dış duvar, kafatası odası); pencerelerden alçalan dünya; kat göstergesi; ata iskeletlerin kemikleri düştükleri yerde kalır
- [x] Tuzaklar (rün bariyeri, basınç plakası + ok, sarkaç balta, dikenli çark; hasar + knockback), Tab envanter + tooltip, HUD
- [x] Ek debuff havuzu çarka katılır (thin stand-in)
- [x] Mana (thin stand-in)

## Your systems
- Başlangıç Lanetli Mirası · in the slice
- Vasiyet Ruleti · in the slice
- Kemik Lanetleri · in the slice
- Ek Debuff Havuzu · thin stand-in *(guessed)*
- Double Jump kalıntısı · in the slice
- Tuzaklar · in the slice
- Tab envanter ve tooltip · in the slice
- Mana · thin stand-in *(guessed)*
- Zikzak kule · in the slice
- Ata kemikleri · in the slice

## Keep
-

## Avoid
- Çark fizikle dönmez: sonuç RNG ile belirlenir, animasyon yalnız görseldir

## Out of scope
- Birden fazla bölüm ve boss: grow it
- Run'lar arası kalıcı ilerleme ve hub: grow it
- Run içinde dükkan: change it after play
- 6 ajanlı branch akışı (Unity'ye geçildi: 2026-12-05)

## Build order
1. Dilim: tek bölüm; miras → sunak → ölüm → çark → miras → kapı ya da 5. iskelette Game Over. Tüm sayılar config.js'te (Titreyen Parmak ×2 sekme dahil, yazıldığı gibi).
2. Oynadıktan sonra denge: Titreyen Parmak, Çürüyen İlik × rulet.
3. Unity'ye geçiş kararı.

---
**Kill condition:** Üç ölümden sonra yeni iskelet sadece "daha zayıf" hissettiriyor, "daha tuhaf" değil. *(guessed)*

**Who it's for / what they feel:** Roguelite oyuncuları; kaybettiğine üzülüp kazandığı tuhaf mekaniğe sevinmek. *(guessed)*

**Games you love / don't:** —
