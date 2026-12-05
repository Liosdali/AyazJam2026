using NUnit.Framework;
using UnityEditor;

namespace IstenmeyenMiras.Tests
{
    /// <summary>
    /// The heal/mana orbs and Dede's dialogue portrait must use real art, not the plain square/circle placeholders
    /// (2026-12-05 audit: orbs were red/blue squares, Dede's bubble showed an empty brown circle).
    /// </summary>
    public class PickupAndPortraitArtTests
    {
        [Test]
        public void RunRules_HasHealAndManaOrbSprites()
        {
            var rules = AssetDatabase.LoadAssetAtPath<RunRules>("Assets/_Project/Data/RunRules.asset");
            Assert.IsNotNull(rules);
            Assert.IsNotNull(rules.healOrbSprite, "healOrbSprite");
            Assert.IsNotNull(rules.manaOrbSprite, "manaOrbSprite");
        }

        [Test]
        public void EveryDedeLine_HasAPortrait()
        {
            int dedeLines = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:DialogueSet", new[] { "Assets/_Project/Data/Dialogue" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var set = AssetDatabase.LoadAssetAtPath<DialogueSet>(path);
                foreach (var line in set.lines)
                {
                    if (line == null || line.speaker != Speaker.Dede) continue;
                    dedeLines++;
                    Assert.IsNotNull(line.portraitSprite, $"{path}: \"{line.text}\"");
                }
            }
            Assert.Greater(dedeLines, 0, "no Dede lines found");
        }
    }
}
