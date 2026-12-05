using IstenmeyenMiras;
using NUnit.Framework;
using UnityEditor;

namespace IstenmeyenMiras.Tests
{
    /// <summary>
    /// Regression: the floor art set up by SliceSetup/TowerContent must actually be assigned. A resized PNG in
    /// Multiple sprite mode lost its sprite and every floor silently fell back to "no foundation" (2026-12-05).
    /// </summary>
    public class FloorArtAssignmentTests
    {
        static readonly string[] BossFloors =
        {
            "floor1_kiler", "floor2_burokrasi", "floor3_teraryum", "floor4_mutfak", "floor5_cadi_odasi",
        };

        static FloorDefinition Load(string file) =>
            AssetDatabase.LoadAssetAtPath<FloorDefinition>($"Assets/_Project/Data/Floors/{file}.asset");

        [Test]
        public void EveryBossFloor_HasTileWindowFoundationStepAndExitArt()
        {
            foreach (var file in BossFloors)
            {
                var f = Load(file);
                Assert.IsNotNull(f, file);
                Assert.IsNotNull(f.wallTileArt, file + " wallTileArt");
                Assert.IsNotNull(f.floorTileArt, file + " floorTileArt");
                Assert.IsNotNull(f.windowBackdropSprite, file + " windowBackdropSprite");
                Assert.IsNotNull(f.foundationSprite, file + " foundationSprite");
                Assert.IsNotNull(f.stepSprite, file + " stepSprite");
                Assert.IsNotNull(f.stepTopSprite, file + " stepTopSprite");
                Assert.IsNotNull(f.exitSprite, file + " exitSprite");
            }
        }

        [Test]
        public void Hub_HasFloorWindowAndFoundationArt()
        {
            var hub = Load("floor0_hub");
            Assert.IsNotNull(hub);
            Assert.IsNotNull(hub.floorTileArt, "floorTileArt");
            Assert.IsNotNull(hub.windowBackdropSprite, "windowBackdropSprite");
            Assert.IsNotNull(hub.foundationSprite, "foundationSprite");
        }
    }
}
