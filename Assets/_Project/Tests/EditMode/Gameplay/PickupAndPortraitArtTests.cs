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
        public void Database_HasTitleBadge()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Resources/GameDatabase.asset");
            Assert.IsNotNull(db);
            Assert.IsNotNull(db.titleBadgeSprite, "titleBadgeSprite");
        }

        [Test]
        public void FrogTongue_HasTipAndBodySprites()
        {
            var a = AssetDatabase.LoadAssetAtPath<AttackDefinition>("Assets/_Project/Data/Enemies/atk_long_tongue.asset");
            Assert.IsNotNull(a);
            Assert.IsNotNull(a.projectileSprite, "tongue tip");
            Assert.IsNotNull(a.bodySprite, "tongue body");
        }

        [Test]
        public void Hub_HangsTheSealPortraitOnTheWall()
        {
            var hub = AssetDatabase.LoadAssetAtPath<FloorDefinition>("Assets/_Project/Data/Floors/floor0_hub.asset");
            Assert.IsNotNull(hub.wallPortraitSprite, "wallPortraitSprite");
            Assert.IsTrue(System.Array.Exists(IstenmeyenMiras.Gameplay.FloorMaps.Hub, row => row.Contains("F")), "hub map has an 'F'");
        }

        [Test]
        public void EverySpeakerLine_HasAPortrait()
        {
            int speakerLines = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:DialogueSet", new[] { "Assets/_Project/Data/Dialogue" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var set = AssetDatabase.LoadAssetAtPath<DialogueSet>(path);
                foreach (var line in set.lines)
                {
                    if (line == null || line.speaker == Speaker.Anlatici) continue;
                    speakerLines++;
                    Assert.IsNotNull(line.portraitSprite, $"{path}: \"{line.text}\"");
                }
            }
            Assert.Greater(speakerLines, 0, "no speaker lines found");
        }
    }
}
