using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Builds in-memory ScriptableObjects for tests (no file I/O) and destroys them on Dispose.</summary>
    public sealed class TestData : IDisposable
    {
        private readonly List<Object> _created = new List<Object>();

        public T Create<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        /// <summary>The nine design heirlooms from <see cref="HeirloomPresets"/>.</summary>
        public List<HeirloomDefinition> Heirlooms()
        {
            var list = new List<HeirloomDefinition>();
            foreach (var p in HeirloomPresets.All)
            {
                var h = Create<HeirloomDefinition>();
                HeirloomPresets.Apply(h, p);
                list.Add(h);
            }
            return list;
        }

        public static HeirloomDefinition ById(IEnumerable<HeirloomDefinition> list, string id)
        {
            foreach (var h in list)
                if (h.id == id) return h;
            throw new ArgumentException("no heirloom " + id);
        }

        public DialogueSet Set(string id, params string[] lines)
        {
            var s = Create<DialogueSet>();
            s.id = id;
            s.lines = Array.ConvertAll(lines, t => new DialogueLine(Speaker.Dede, t));
            return s;
        }

        /// <summary>A full run config with design defaults, starting heirloom dedenin_inadi, labelled dialogue text.</summary>
        public RunConfig Config(int seed = 12345)
        {
            var heirlooms = Heirlooms();
            var rules = Create<RunRules>();
            rules.seed = seed;
            rules.heirloomPool = heirlooms.ToArray();
            rules.startingHeirlooms = new[] { ById(heirlooms, HeirloomPresets.StartingHeirloomId) };

            var notes = Create<WitchNotes>();
            notes.firstDeath = new DialogueLine(Speaker.Cadi, "note:first");
            notes.lastStone = new DialogueLine(Speaker.Cadi, "note:last");
            notes.gameOver = new DialogueLine(Speaker.Cadi, "note:gameover");
            notes.dedeRef = new DialogueLine(Speaker.Cadi, "note:dede");
            notes.newHeirloom = new DialogueLine(Speaker.Cadi, "note:new");
            notes.floorNotes = new[] { new DialogueLine(Speaker.Cadi, "note:floor1") };

            var lib = Create<DialogueLibrary>();
            lib.lastStone = Set("lastStone", "dede:last1", "dede:last2");
            lib.stackLine = Set("stackLine", "dede:stack");

            var floor = Create<FloorDefinition>();
            floor.floorIndex = 1;
            floor.dedeDialogue = Set("floor1", "dede:floor1");

            return new RunConfig
            {
                Rules = rules,
                Wheel = Create<WheelTuning>(),
                WitchNotes = notes,
                Dialogue = lib,
                Floors = new[] { floor },
            };
        }

        public void Dispose()
        {
            foreach (var o in _created)
                if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }
    }
}
