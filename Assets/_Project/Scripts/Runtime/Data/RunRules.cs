using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Run-wide rules: stones, fairness floors, seed, orbs (design §3, §4, §10).</summary>
    [CreateAssetMenu(fileName = "RunRules", menuName = "İstenmeyen Miras/Run Rules")]
    public class RunRules : ScriptableObject
    {
        [Header("Muska")]
        [Tooltip("Muskadaki taş sayısı = hak")] public int maxStones = 5;

        [Header("Adalet Kuralı")]
        [Tooltip("Ölüm başına zayıflama (0 = yok)")] [Range(0f, 0.3f)] public float genDecay = 0f;
        [Tooltip("Can/hasar/hız çarpanı tabanı")] [Range(0.1f, 1f)] public float statFloor = 0.35f;
        [Tooltip("jumpEff tabanı")] [Range(0.3f, 1f)] public float jumpFloor = 0.6f;

        [Header("RNG")]
        [Tooltip("Run seed. Yeniden başla = seed + run")] public int seed = 1;

        [Header("Yadigarlar")]
        [Tooltip("Run başında verilen yadigarlar")] public HeirloomDefinition[] startingHeirlooms = Array.Empty<HeirloomDefinition>();
        [Tooltip("Çarkın çektiği tüm yadigarlar (dilimde 9)")] public HeirloomDefinition[] heirloomPool = Array.Empty<HeirloomDefinition>();

        [Header("Küreler")]
        [Range(0f, 1f)] public float healOrbChance = 0.30f;
        public float healOrbAmount = 15f;
        [Range(0f, 1f)] public float manaOrbChance = 0.30f;
        public float manaOrbAmount = 25f;
        public float orbLifetime = 12f;

        [Header("Notlar ve replikler")]
        [Range(0f, 1f)] public float dedeRefNoteChance = 0.25f;
        [Tooltip("Çarktan gelen yadigar sayısı bu değere ulaşınca yığın repliği")] public int stackLineThreshold = 3;
        [Tooltip("Ölüm işaretinin göründüğü mesafe (px)")] public float deathMarkerShowRadius = 48f;

        [Header("Görsel")]
        public Sprite stoneIntactSprite;
        public Sprite stoneCrackedSprite;
        public AnimationClip stoneCrackClip;
        public Sprite deathMarkerSprite;
        [Tooltip("Boss ölünce merdivende oynar.")] public AnimationClip stairsFxClip;
        public Sprite healOrbSprite;
        public Sprite manaOrbSprite;
    }
}
