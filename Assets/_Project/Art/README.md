# Art klasörü: kendi çizimlerini nasıl takarsın

1. Dosyanı (PNG, `.aseprite` ya da `.psd`) `Sprites/` altındaki uygun klasöre bırak:
   `Player`, `Enemies`, `Bosses`, `Tiles`, `Props`, `UI`, `Heirlooms`, `Placeholders`.
   Animasyon klipleri `Animations/` klasörüne gider.
2. PNG dosyalarının import ayarları otomatik uygulanır (yalnız ilk import'ta):
   Sprite, Filter Mode **Point**, Compression **None**, mipmap kapalı,
   **Pixels Per Unit 16**, Alpha Is Transparency açık. Bir dosyada farklı ayar
   istersen Inspector'dan değiştir; sonraki import'larda ezilmez.
   `.aseprite` ve `.psd` dosyalarını kendi importer'ları açar; bunlarda bir kez
   Inspector'dan Pixels Per Unit 16 ve Filter Mode Point olduğunu kontrol et.
3. Sprite'ı `Data/` altındaki ilgili ScriptableObject'e ata (ör. `Data/Heirlooms/`
   içindeki yadigarın `iconSprite` alanı, `Data/Enemies/` içindeki düşmanın klipleri).
   Kod değişikliği gerekmez; boş bırakılan alan placeholder ile çizilir.

Önerilen boyut: **1 tile = 16 px** (1 Unity birimi = 1 tile). Torun 16×24 px,
yadigar izleri aynı 16×24 tuvalde ayrı katman olarak çizilir.
