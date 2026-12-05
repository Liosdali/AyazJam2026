using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Horizontal travel direction of a floor section.</summary>
    public enum SectionDirection { LeftToRight = 0, RightToLeft = 1 }

    public enum PropShape { Sign, Slipper, Jar, Writing, Garlic, Label, Note, Calendar, Book, Barrel, Pipe, Gate }

    [Serializable]
    public class FloorProp
    {
        public string key;
        public Vector2Int tile, sizePixels;
        public PropShape shape;
        public Sprite sprite;
        [TextArea] public string text;
        public bool followsShelf;
    }

    [Serializable]
    public class FloorLight
    {
        public Vector2Int tile;
        public Color tint = Color.white;
        public float radius;
        [Tooltip("Aşağı doğru koninin tam genişliği (px). Sıfır: dairesel ışık.")] public float coneWidth;
        [Range(0, 1)] public float intensity = 1f, modulation;
        public float frequency;
    }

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
        public BossDefinition bossDefinition;

        [Header("Işık")]
        [Tooltip("Torun ışık yarıçapı (px)")] public float lightRadius = 96f;
        [Tooltip("Işık dışı parlaklık")] [Range(0f, 1f)] public float ambientBrightness = 0.15f;
        public float lanternRadius = 64f;
        [Range(0, 1)] public float edgeBrightness = 0.35f;
        public FloorLight[] lights = Array.Empty<FloorLight>();
        public FloorProp[] props = Array.Empty<FloorProp>();

        [Header("Anlatı")]
        [Tooltip("Boşsa WitchNotes.floorNotes kullanılır")] public DialogueLine witchNote = new DialogueLine(Speaker.Cadi, "");
        [Tooltip("Bu katta ilk ölümde Dede'nin diyaloğu")] public DialogueSet dedeDialogue;
        [Tooltip("Dilim sonu: merdiven 'devamı gelecek' ekranına gider")] public bool sliceEnd;

        [Header("Görsel")]
        public Sprite backgroundSprite;
        public Sprite windowBackdropSprite;
        public Sprite bannerSprite;
    }
}
