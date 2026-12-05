using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// Opening scene (design §9). With <see cref="GameDatabase.introVideo"/> assigned it plays that video full screen
    /// (any key, click or gamepad button skips it after <see cref="FlowTuning.introSkipLock"/>). Without it, it falls
    /// back to text panels: every line of the opening set except the last one, which Dede says at the hearth
    /// (<see cref="HubOverlay"/>). E / click = next bubble, Esc = skip all.
    /// </summary>
    public sealed class OpeningScreen : UIScreen
    {
        private readonly Image _art;
        private readonly DialogueBubble _bubble;
        private readonly Text _narration;
        private readonly RectTransform _narrationBox;
        private List<Bubble> _bubbles = new List<Bubble>();
        private int _index;

        public OpeningScreen(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "OpeningScreen");
            UIKit.Img(Root, UIColors.Night, null, true);
            var artRt = UIKit.Rect(Root, "PanelArt", Vector2.zero, Vector2.one, new Vector2(0f, 200f), Vector2.zero);
            _art = UIKit.Img(artRt, Color.white);
            _art.preserveAspect = true;

            _narrationBox = UIKit.Box(Root, "Narration", new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(900f, 220f));
            UIKit.Img(_narrationBox, new Color(0f, 0f, 0f, 0.55f));
            _narration = UIKit.Text(_narrationBox, "Text", "", 26, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Italic, 24f);

            _bubble = new DialogueBubble(Root);
        }

        /// <summary>Opening lines minus the hearth line.</summary>
        public static List<DialogueLine> SceneLines(GameSession s)
        {
            var list = new List<DialogueLine>();
            var set = s.Db.dialogue != null ? s.Db.dialogue.opening : null;
            if (set == null || set.lines == null) return list;
            for (int i = 0; i < set.lines.Length - 1; i++) list.Add(set.lines[i]);
            return list;
        }

        /// <summary>The opening's last line, played at the hearth on the first hub visit.</summary>
        public static DialogueLine HearthLine(GameSession s)
        {
            var set = s.Db.dialogue != null ? s.Db.dialogue.opening : null;
            if (set == null || set.lines == null || set.lines.Length == 0) return null;
            return set.lines[set.lines.Length - 1];
        }

        // ---- intro video (GameDatabase.introVideo): replaces the text panels when assigned ----
        private VideoPlayer _video;
        private RawImage _videoImage;
        private RenderTexture _videoRt;
        private float _videoAge;

        private bool PlayingVideo => _video != null && _video.gameObject.activeSelf;

        /// <summary>Plays the intro video full screen; any key/click/button skips it, its end finishes the opening.</summary>
        private bool TryStartVideo()
        {
            var clip = Session.Db.introVideo;
            if (clip == null) return false;
            if (_video == null)
            {
                var rt = UIKit.Rect(Root, "IntroVideo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                _videoImage = rt.gameObject.AddComponent<RawImage>();
                _videoImage.color = Color.black;
                var fitter = rt.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = clip.height > 0 ? (float)clip.width / clip.height : 16f / 9f;
                _video = rt.gameObject.AddComponent<VideoPlayer>();
                _video.playOnAwake = false;
                _video.isLooping = false;
                _video.renderMode = VideoRenderMode.RenderTexture;
                _video.audioOutputMode = VideoAudioOutputMode.Direct;
                _video.loopPointReached += _ => { if (PlayingVideo) FinishVideo(); };
                _video.errorReceived += (_, msg) => { Debug.LogWarning("Intro video: " + msg); if (PlayingVideo) FinishVideo(); };
            }
            if (_videoRt == null)
                _videoRt = new RenderTexture((int)Mathf.Max(16, clip.width), (int)Mathf.Max(16, clip.height), 0);
            _video.clip = clip;
            _video.targetTexture = _videoRt;
            _videoImage.texture = _videoRt;
            _videoImage.color = Color.white;
            _video.gameObject.SetActive(true);
            _video.transform.SetAsLastSibling();
            _videoAge = 0f;
            _video.Play();
            return true;
        }

        private void FinishVideo()
        {
            StopVideo();
            Session.RequestOpeningDone();
        }

        private void StopVideo()
        {
            if (_video == null) return;
            _video.Stop();
            _video.gameObject.SetActive(false);
        }

        public override void Hide()
        {
            StopVideo();
            base.Hide();
        }

        public override void Show()
        {
            base.Show();
            _narrationBox.gameObject.SetActive(false);
            _bubble.Root.gameObject.SetActive(false);
            if (TryStartVideo()) return;
            _bubbles = DialogueBubble.Split(SceneLines(Session));
            _index = 0;
            if (_bubbles.Count == 0) { Session.RequestOpeningDone(); return; }
            Present();
        }

        private void Present()
        {
            var b = _bubbles[_index];
            Sprite art = b.Line != null ? b.Line.panelArt : null;
            // Keep the last panel art until a line brings a new one.
            if (art != null) { _art.sprite = art; _art.color = Color.white; }
            else if (_index == 0) _art.color = Color.clear;

            bool narrator = b.Line == null || b.Line.speaker == Speaker.Anlatici;
            _narrationBox.gameObject.SetActive(narrator);
            _bubble.Root.gameObject.SetActive(!narrator);
            if (narrator) _narration.text = b.Text + "\n\n<size=15>" + UIStrings.HintNext + "</size>";
            else _bubble.Set(b);
        }

        public override void Tick(float dt)
        {
            if (PlayingVideo)
            {
                _videoAge += dt;
                if (_videoAge >= Session.Flow.introSkipLock && UIInput.AnyPressed()) FinishVideo();
                return;
            }
            if (UIInput.SkipPressed()) { Session.RequestOpeningDone(); return; }
            if (UIInput.ConfirmPressed() || UIInput.ClickPressed()) Confirm();
        }

        public override void Confirm()
        {
            if (PlayingVideo) { FinishVideo(); return; }
            _index++;
            if (_index >= _bubbles.Count) Session.RequestOpeningDone();
            else Present();
        }
    }
}
