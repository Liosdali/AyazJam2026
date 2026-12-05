using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>
    /// Vis.Text's pxHeight must be the size the text is drawn at (2026-12-06: asking for 9 px drew ~1.5 px, so the
    /// "E: Dede" prompts and death markers were tiny).
    /// </summary>
    public class WorldTextTests
    {
        [Test]
        public void Text_IsDrawnAboutAsTallAsAsked()
        {
            var root = new GameObject("world_text_test");
            try
            {
                var tm = Vis.Text(root.transform, "ABCDE", Vector2.zero, 10f, Color.white);
                Assume.That(tm.font, Is.Not.Null, "no font in this editor");
                var mr = tm.GetComponent<MeshRenderer>();
                float px = mr.bounds.size.y * TileWorld.Tile;
                Assume.That(px, Is.GreaterThan(0f), "text mesh not generated in batchmode");
                Assert.That(px, Is.InRange(7f, 16f), "line height in game px for a 10 px request");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
