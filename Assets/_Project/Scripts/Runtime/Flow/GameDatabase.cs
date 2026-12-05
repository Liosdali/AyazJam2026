using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// One asset that points at every data asset. Lives at Assets/_Project/Resources/GameDatabase.asset
    /// and is loaded by <see cref="GameBootstrap"/>. To swap art, edit the referenced assets, not this.
    /// </summary>
    [CreateAssetMenu(menuName = "İstenmeyen Miras/Game Database", fileName = "GameDatabase")]
    public sealed class GameDatabase : ScriptableObject
    {
        public PlayerTuning playerTuning;
        public RunRules runRules;
        public WheelTuning wheelTuning;
        public FlowTuning flowTuning;
        public WitchNotes witchNotes;
        public DialogueLibrary dialogue;
        public FloorDefinition[] floors = new FloorDefinition[0];
        public EnemyDefinition[] enemies = new EnemyDefinition[0];
        public BossDefinition[] bosses = new BossDefinition[0];
        public HazardDefinition[] hazards = new HazardDefinition[0];
        public MicroEffectDefinition[] microEffects = new MicroEffectDefinition[0];
        /// <summary>Intro video played after the title menu (replaces the opening text panels); null = text panels.</summary>
        public UnityEngine.Video.VideoClip introVideo;
        /// <summary>Text-free wood button for menus (generated from the user's UI sheet); null = parchment buttons.</summary>
        public Sprite uiWoodButton;
        /// <summary>Wood frame panel for menus; null = parchment panel.</summary>
        public Sprite uiWoodPanel;
        /// <summary>Round badge left of the title board, captioned with <see cref="UI.UIStrings.JamName"/>; null = no badge.</summary>
        public Sprite titleBadgeSprite;
        /// <summary>Optional UI font; null uses the built-in one.</summary>
        public Font uiFont;
    }
}
