using System;
using System.Collections;
using System.IO;
using IstenmeyenMiras.UI;
using UnityEngine;

namespace IstenmeyenMiras.DebugTools
{
    /// <summary>
    /// Screenshot driver for QA evidence. Added by UIRoot only when the command line has "-autocapture &lt;folder&gt;".
    /// Walks Title → Opening → Hub → Playing → death → wheel → card → Hub using only the public GameSession API
    /// and UI screen methods (no gameplay classes), saves 01-title.png … 08-hub-dede.png, then quits.
    /// </summary>
    public sealed class AutoCapture : MonoBehaviour
    {
        private UIController _ui;
        private string _folder;

        /// <summary>Folder after "-autocapture", or null when the flag is absent.</summary>
        public static string FolderFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-autocapture", StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        /// <summary>Starts the capture run.</summary>
        public void Begin(UIController ui, string folder)
        {
            _ui = ui;
            _folder = Path.GetFullPath(folder);
            Directory.CreateDirectory(_folder);
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            var s = _ui.Session;
            Debug.Log("[AutoCapture] → " + _folder);
            yield return Wait(1f);
            yield return Shot("01-title");

            s.RequestStart();
            yield return Wait(2.5f); // intro video needs time to prepare its first frame
            yield return Shot("02-opening");

            s.RequestOpeningDone();
            yield return Wait(0.6f);
            yield return Shot("03-hub");

            s.RequestEnterTower();
            yield return Wait(2f);
            yield return Shot("04-playing");

            var cam = Camera.main;
            Vector2 pos = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            s.ReportPlayerDied(DeathCause.Bite, pos);
            yield return Wait(0.5f);
            yield return Shot("05-wheel-note");

            if (s.Phase == GamePhase.Wheel && _ui.Wheel.Current == WheelScreen.State.Note) _ui.Confirm();
            yield return Wait(1.2f);
            yield return Shot("06-wheel-spin");

            float timeout = 8f;
            while (s.Phase == GamePhase.Wheel && _ui.Wheel.Current != WheelScreen.State.Card && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            yield return Wait(0.3f);
            yield return Shot("07-heirloom-card");

            if (s.Phase == GamePhase.Wheel) _ui.Confirm();
            yield return Wait(0.6f);
            yield return Shot("08-hub-dede");

            // Floors 2-5 at their start, then the ending screen (each floor is entered as if the one below was cleared).
            for (int floor = 2; floor <= 5; floor++)
            {
                s.ReportFloorCleared(floor);
                yield return Wait(2f);
                yield return Shot($"{7 + floor:00}-floor{floor}");
            }
            s.ReportSliceEnd();
            yield return Wait(0.6f);
            yield return Shot("13-ending");

            yield return Wait(0.5f);
            Debug.Log("[AutoCapture] done");
            Application.Quit();
        }

        private static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_folder, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[AutoCapture] " + path + " (phase " + _ui.Session.Phase + ")");
            yield return null;
            yield return null;
        }
    }
}
