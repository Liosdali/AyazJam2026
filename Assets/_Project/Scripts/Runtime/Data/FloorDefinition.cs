using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Horizontal travel direction of a floor section.</summary>
    public enum SectionDirection { LeftToRight = 0, RightToLeft = 1 }

    /// <summary>One placed enemy or hazard inside a section (tile coordinates, y down).</summary>
    [Serializable]
    public class SpawnEntry
    {
        public EnemyDefinition enemy;
        public HazardDefinition hazard;
        public Vector2Int tile;
    }

    /// <summary>A zig-zag section of a floor (design §7.1).</summary>
    [Serializable]
    public class FloorSection
    {
        public string name = "";
        [Tooltip("Tile alanı (x, y, w, h; y aşağı)")] public RectInt rect;
        public SectionDirection direction = SectionDirection.LeftToRight;
        public SpawnEntry[] spawns = Array.Empty<SpawnEntry>();
    }

    /// <summary>A tower floor: layout, boss, lighting and narrative hooks (design §7, §10).</summary>
    [CreateAssetMenu(fileName = "Floor", menuName = "İstenmeyen Miras/Floor")]
    public class FloorDefinition : ScriptableObject
    {
        [Tooltip("1 = Kiler")] public int floorIndex = 1;
        public string displayName = "";
        public Vector2Int sizeTiles = new Vector2Int(60, 30);
        [Tooltip("Sahne adı (Build Profiles listesinde)")] public string sceneName = "";
        public GameObject tilemapPrefab;
        public FloorSection[] sections = Array.Empty<FloorSection>();
        public RectInt bossArena;
        [Tooltip("Boss odası kapı aralığı (tile, y aşağı; bossArena ile aynı koordinat). (0,0,0,0) = mühür yok. Oyuncu tamamen içeri girince ve boss yaşıyorsa kapanır.")]
        public RectInt bossDoor;
        [Tooltip("Boss arenası görüş yüksekliği (tile). 0 = FlowTuning.bossViewHeightTiles.")]
        [Range(0f, 24f)] public float bossViewHeightTiles = 0f;
        public BossDefinition bossDefinition;

        [Header("Işık")]
        [Tooltip("Torun ışık yarıçapı (px)")] public float lightRadius = 96f;
        [Tooltip("Işık dışı parlaklık")] [Range(0f, 1f)] public float ambientBrightness = 0.15f;
        [Tooltip("Fener ışık yarıçapı (px). Yakın kamerada 40 civarı okunur kalır.")] public float lanternRadius = 40f;

        [Header("Anlatı")]
        [Tooltip("Boşsa WitchNotes.floorNotes kullanılır")] public DialogueLine witchNote = new DialogueLine(Speaker.Cadi, "");
        [Tooltip("Bu katta ilk ölümde Dede'nin diyaloğu")] public DialogueSet dedeDialogue;
        [Tooltip("Dilim sonu: merdiven 'devamı gelecek' ekranına gider")] public bool sliceEnd;

        [Header("Görsel")]
        public Sprite backgroundSprite;
        public Sprite windowBackdropSprite;
        public Sprite bannerSprite;
        [Tooltip("Kapalı boss kapısı (pivot: alt orta, kapı aralığının alt ortasına konur). Boşsa yer tutucu çizilir.")]
        public Sprite bossDoorSprite;
        [Tooltip("Arka plan katmanları (arkadan öne). Boşsa arka tuğla tile'ları çizilir; doluysa onların yerine bunlar çizilir.")]
        public ParallaxLayer[] parallaxLayers = Array.Empty<ParallaxLayer>();
        [Tooltip("Ön (katı) tile rengi çarpanı; sanatla uyum için.")]
        public Color tileTint = Color.white;

        [Header("Görsel: hub (kat 0)")]
        [Tooltip("Dede'nin bekleme klibi (semaver karede). Boşsa yer tutucu Dede + semaver çizilir.")]
        public AnimationClip npcIdleClip;
        [Tooltip("Ocak sprite'ı (pivot alt orta). Boşsa yer tutucu.")]
        public Sprite hearthSprite;
        [Tooltip("Semaver sprite'ı; npcIdleClip doluysa çizilmez (Dede karesinde var).")]
        public Sprite samovarSprite;
    }

    /// <summary>
    /// One horizontally tiled background layer (design §7.3 look). Drawn behind tiles, scrolled by <see cref="scroll"/>
    /// relative to the camera, repeated vertically every <see cref="repeatYPx"/> so each zig-zag band gets its own copy.
    /// </summary>
    [Serializable]
    public class ParallaxLayer
    {
        public Sprite sprite;
        [Tooltip("0 = dünyayla kayar (tile gibi), 1 = kameraya yapışık. Uzak katman büyük değer.")]
        [Range(0f, 1f)] public float scroll = 0.5f;
        [Tooltip("Çizim yüksekliği (px); genişlik orana göre.")]
        public float heightPx = 112f;
        [Tooltip("İlk kopyanın alt kenarı (dünya px, y yukarı).")]
        public float yOffsetPx = 0f;
        [Tooltip("Dikey tekrar aralığı (px). 0 = tek kopya.")]
        public float repeatYPx = 0f;
        public Color tint = Color.white;
    }
}
