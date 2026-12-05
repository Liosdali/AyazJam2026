# Yapılacaklar: oynanış notları (2026-12-05)

Kaynak: oyunun baştan sona oynanmasından gelen dört gözlem. Her maddede koddan bulunan neden var.

## 1. Havada duran arka plan propları
**Neden:** raf, masa ve dolap gibi propların çoğu parallax arka plan katmanında çiziliyor. Bu katmanlar her kat için sabit satırlara yerleşiyor (`TowerContent` içindeki `Mid(... 36, 28, 18)`), ama haritanın zemini o satırlarda değil. Katman kamerayla farklı hızda kaydığı için de prop zeminden kopuyor. Haritaya `D(...)` ile serpiştirilen proplar zaten altlarında zemin arıyor; sorun onlarda değil.

- [ ] 1a. Havada kalan propları tespit et: arka plan katmanının oturduğu satırı gerçek zeminle karşılaştıran bir kontrol yaz, ekran görüntüsü al.
- [x] 1b. Her kat için "taban" prop'ları çiz (taş kaide, tahta platform, kitap yığını, kök kümesi); tarzı tile sanatıyla aynı olsun.
- [x] 1c. Tabanları, prop'un alt kenarından en yakın zemine kadar otomatik koy. Yapıldı: `FloorDefinition.foundationSprite` + `ParallaxLayer.grounded`, `Level.BuildFoundation` (bant ile birlikte kayar).
- [ ] 1d. Alternatif ya da ek: prop içeren katmanın dikey kaymasını kapat ve katmanları gerçek zemin satırlarına hizala. (Gerek kalmadı gibi: kaide çözümü yetmezse bakılacak.)
- [ ] 1e. 5 katın hepsini yürüyüp ekran görüntüleriyle kontrol et. (Kullanıcı oyunda sona bırakıldı.)

## 2. Boss hareketleri birbirine çok benziyor
**Neden:** 5 boss'un hepsi aynı kodu (`BossFerment`) ve aynı 4 saldırı kalıbını (fırlatma, slam, koni püskürtme, buhar duvarı) kullanıyor. Değişen sadece sayılar ve görseller.

Tasarım:
- [ ] 2a. Her boss'a 1–2 imza saldırı:
  - Mühürdar: zemin konveyöre döner ve üstüne damga yağar; "form doldur" düğmelerine basılmazsa zırhı geri gelir.
  - Prenses Bekleyen: dil ile oyuncuyu kendine çeker; nilüfer platformları arasında zıplar.
  - Fokurdayan Baba: kazanı devirince zemin bir süre lav-çorba olur, oyuncu yükseğe çıkmak zorunda; kapak bumerangı.
  - Uykusuz Cadı: ışınlanma, yastık yağmuru; uyku sisi odayı karartır.
- [ ] 2b. Hareket çeşitliliği: zıplayan, uçan, duvara tutunan, ışınlanan.
- [ ] 2c. Faz 2'de odada da bir şey değişsin (bkz. 4b).

Kod:
- [ ] 2d. `BossFerment`'i ortak çekirdek (can, zırh, faz, sersemletme, ölüm) ve takılabilir saldırı ve hareket parçaları olarak böl.
- [ ] 2e. Her yeni saldırıya DangerZone uyarısı, efekt ve EditMode testi ekle.

## 3. Merdiven: görünüş ve oyuncuyu kilitleme
**Neden:** boss ölünce `Level.OpenStairs()`, `x` işaretli hücreleri aynı anda katı yapıyor; oyuncu o anda orada duruyorsa katı tile'ın içinde sıkışıyor. Basamaklar düz kahverengi yer tutucu kutu (`PlaceholderArt.Step`), çıkış da yer tutucu (`PlaceholderArt.Stairs`).

- [x] 3a. (Hata, öncelikli) Basamaklar katı olurken oyuncu içindeyse onu güvenli bir yere çıkar. Yapıldı: `TileWorld.OpenHiddenSteps` + `StairsOpenTests` (önce kırmızı görüldü).
- [x] 3b. Basamaklar aşağıdan yukarı birer birer yükselsin: toz, kısa sarsıntı. Yapıldı (`Level.QueueStepReveal`). **Ses yok:** oyunda SFX sistemi yok (bkz. 5).
- [x] 3c. Her kata temasına uygun basamak sprite'ı ve çıkış sprite'ı çiz. Yapıldı (`Tiles/Stairs`, `FloorDefinition.stepSprite/stepTopSprite/exitSprite`).
- [x] 3d. Merdiven açılırken oyuncunun gideceği yeri kısa bir ışık ya da okla göster. Yapıldı: sallanan ok + karanlığın üstünde ışık.

## 4. Boss odaları birbirinin aynısı
**Neden:** 5 odanın hepsi aynı şablondan çıkıyor (`tools/level-viewer/layouts.py` içindeki `boss_room()`): aynı iki alçak raf, ortada bir yüksek raf, aynı köşe merdiveni. Kat 2'de sadece düğmeler fark ediyor, Kat 5 ise ayna çevrilmiş hali.

- [ ] 4a. `boss_room()` boss'a göre farklı odalar üretsin:
  - Mühürdar: konveyör bantlı zemin, yüksek dosya rafları, damga düşen işaretli şeritler.
  - Prenses: yavaşlatan su zemini, nilüfer platformları, dile karşı siperler.
  - Fokurdayan Baba: ortada kazan çukuru, çorbadan kaçmak için yüksek tezgâhlar.
  - Cadı: dikey ve geniş oda, yatak ve dolap platformları, ışınlanma noktaları.
- [ ] 4b. Faz 2'de oda değişsin: platform yıkılsın, su yükselsin, ışık sönsün ya da yeni bir duvar çıksın.
- [ ] 4c. `bossArena` ve `bossViewHeightTiles` değerlerini her odaya göre güncelle.
- [ ] 4d. Her odayı level viewer'da ve oyunda baştan sona kontrol et.

## 5. Ses (3b'den doğdu)
- [ ] 5a. Oyunda ses efekti altyapısı yok (yalnız çark tıkı var). Basamak, vuruş, boss saldırısı gibi olaylar için basit bir SFX sistemi kur.

## 6. İkinci oynanış turu (2026-12-05)
Kaynak: kullanıcının ikinci oynanışı. Bölüm 2 ve 4 burada somut plana döndü.

- [x] 6a. **Yaratıklar çukurda takılıyor, köşelerde duruyor.** Neden: yürüyenler her duvarda ve kenarda dönüyor; 2 tile'lık çukura düşen iki duvar arasında sonsuza dek gidip geliyor. Kovalarken kenara gelince durup oyuncuya bakıyor; uçanlar dönüş yolunda duvara çarpınca o köşede kalıyor. Çözüm: çukurda sıkışan (kısa sürede iki duvardan dönen) yaratık alçak duvarın üstüne zıplasın; kovalarken alçak basamağa zıplasın; 1 sn'den uzun kenarda/duvarda bekleyen kovalamayı bırakıp devriyeye dönsün; uçan, yolu kapanınca önce dikey sonra yatay gitsin, yine olmazsa bulunduğu yeri yeni evi yapsın. Test: çukura konan yürüyen 3 sn içinde çıkıyor; kenarda bekleyen 2 sn içinde hareket ediyor.
- [x] 6b. **Hitbox'lar efektlerle uyumsuz.** Her saldırının hasar alanını (slam yarıçapı, koni, dalga, fırlatma topu, birikinti) efekt sprite'ının gerçek boyutu ve pivotuyla karşılaştıran bir denetim; uyumsuz olanlarda efekt ölçeği ya da alan düzeltilir. Test: her saldırı için alan ile efektin görünen genişliği arasındaki fark sınır içinde.
- [x] 6c. **Mühürdar'ın attığı bant oyuncuyu sürüklemiyor.** Neden: `queue_belt` yalnız hızı %60'a düşürüyor, itme yok. Çözüm: `HazardDefinition.pushSpeed` + bandın yönü; bant üstündeki oyuncu (ve zemindeki düşman) o yöne sürüklenir, sprite yöne göre çevrilir. Fırlatılan bantlar boss'a doğru akar. Test: bant üstünde duran oyuncu bant yönünde kayar, bandın dışında kaymaz.
- [x] 6d. **Boss öldükten sonra kaybolmuyor.** Çözüm: ölüm animasyonundan sonra boss silikleşip yok olur (çarpışma ve görüntü kalkar), toz/parıltı. Test: Defeated sonrası boss görünmez ve temas hasarı yok.
- [x] 6e. **Boss saldırıları ve odaları çeşitlensin.** Her boss'a kendi imza saldırısı, oda bu saldırıya göre kurulur (oda dış ölçüsü, kapı ve merdiven aynı kalır, yalnız iç düzen değişir):
  - Kat 1 Büyük Fermente: olduğu gibi (temel boss).
  - Kat 2 Mühürdar: **Damga Yağmuru** (tavandan işaretli şeritlere damgalar iner) + sürükleyen bantlar. Oda: yerde boss'a doğru akan iki kalıcı bant, iki yükseklikte dosya rafları (bantlardan kaçış).
  - Kat 3 Prenses Bekleyen (kurbağa): **Uzun Dil** (yere yakın, odanın neredeyse tamamı kadar uzanan dil; değerse hasar + boss'a çekme) ve **Nilüfer Sıçraması** (karşı tarafa zıplar, indiği yerde dalga). Oda: 2 tile yükseklikte nilüfer platformları; dilin üstünde kalır, zıplayarak kaçılır.
  - Kat 4 Fokurdayan Baba: **Çorba Taşması** (uyarıdan sonra zemin birkaç saniye kaynar çorba olur) ve **Kapak Bumerangı** (kapak yatay gider, geri döner). Oda: zeminden 2 tile yüksek tezgâhlar ve raflar.
  - Kat 5 Uykusuz Cadı: **Işınlanma** (silikleşir, Torun'un uzağında belirir) ve **Yastık Yağmuru** (rastgele sütunlara yastık iner); faz 2'de uyku sisi kalır. Oda: yatak ve dolap platformları, yüksek ve dağınık.
  - Her yeni saldırıda: DangerZone uyarısı, efekt, hasar alanı efektle aynı, EditMode testi (alan geometrisi ve oda platformlarının saldırıdan kaçmaya izin verdiği).
  - Odalar `tools/level-viewer/layouts.py` içinde boss'a göre üretilir; `FloorMaps.cs` bir betikle ondan güncellenir.

Sıra: 6d → 6c → 6a → 6b → 6e (boss boss). Ses (5) yine dışarıda.

**Yapıldı (2026-12-06), oyunda kullanıcı kontrolü bekliyor:**
- 6a: `Enemies.cs` alçak duvara zıplama, kovalamayı bırakma, uçanın dönüşü; `EnemyUnstuckTests` (eski kodda 3/3 kırmızı görüldü).
- 6b: slam alanı = uyarısı (2r × 0.6r) ve efekt ona ölçekli; koni efektleri koninin ortasında ve boyunda; fırlatma topu zemindeki işarete iner; mermi ve düşen nesne sanatı hasar dairesine ortalı (`Vis.CentreOffset`, önce kırmızı görüldü); zon sanatı zon genişliğinde; zehir bulutu sanatı r32'ye; biber patlaması 24 px; patlama uyarısı patlama kadar uzun; buhar duvarı efekti duvarın içinde.
- 6c: `HazardDefinition.pushSpeed` 40 px/s, bant boss'a doğru akar, sprite yöne çevrilir.
- 6d: `BossDefinition.defeatFadeSeconds` 1.2 s, sonra toz ve görüntü kalkar.
- 6e: yeni desenler `BossMoves` + `BossFerment` (Rain, Tongue, Leap, Flood, Boomerang, Teleport); odalar `layouts.py ROOMS`, `sync_floormaps.py` ile `FloorMaps.cs`. Kat 1 aynı. Mühürdar'ın slam'i, Prenses'in belly_flop ve koni dili, Baba'nın lid_slam ve buhar duvarı, Cadı'nın bed_slam ve yastık fırlatması kaldırıldı. `BossSignatureTests`.
- QA bayrağı: `-debugbossattack <i>` (+ `-debugbossattackms`) boss odasında i. saldırıyı başlatır. Kanıt: `production/qa/evidence/boss-6e-*`, `round2-normal`.
- Bölüm 2 ve 4'ün çoğu bununla karşılandı; 4b (faz 2'de oda değişimi) yapılmadı.

## Önerilen sıra
1. 3a: merdiven kilitleme hatası.
2. 1: havada duran proplar.
3. 3b–3d: merdivenin görünüşü.
4. 2 ve 4 birlikte, boss başına ayrı iş paketi olarak: önce tasarım belgesi, onaydan sonra kod.
