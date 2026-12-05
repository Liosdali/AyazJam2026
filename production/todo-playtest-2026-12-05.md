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

## Önerilen sıra
1. 3a: merdiven kilitleme hatası.
2. 1: havada duran proplar.
3. 3b–3d: merdivenin görünüşü.
4. 2 ve 4 birlikte, boss başına ayrı iş paketi olarak: önce tasarım belgesi, onaydan sonra kod.
