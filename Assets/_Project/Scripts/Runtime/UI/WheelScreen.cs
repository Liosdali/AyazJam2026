using UnityEngine;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// Death → Vasiyet Ruleti (design §4.1-§4.3). The result is already decided in <see cref="DeathOutcome.Wheel"/>;
    /// this only animates it with <see cref="WheelResult.RotationAt"/>. States: witch note → spin → heirloom card.
    /// Click / E during the spin fast-forwards to the same end angle in <see cref="WheelTuning.fastForwardDuration"/>.
    /// </summary>
    public sealed class WheelScreen : UIScreen
    {
        public enum State { Note, Spin, Settle, Card }
        public State Current { get; private set; }

        private readonly RectTransform _noteCard, _wheelGroup, _wheel;
        private readonly Text _noteText, _noteHint, _spinHint;
        private readonly Image _wheelImg, _pointer;
        private readonly HeirloomCard _card;
        private Sprite _generated;
        private WheelResult _result;
        private float _elapsed, _ffElapsed, _ffFrom, _settle, _spinDuration;
        private bool _fastForward;
        private readonly TextReveal _noteReveal = new TextReveal();
        private string _noteRich = "";
        private bool _noteSkippable;
        private int _noteShown = -1;
        private WheelTuning _fallbackTuning;

        /// <summary>Database wheel tuning, or one default instance when the database has none.</summary>
        private WheelTuning Tuning
        {
            get
            {
                var t = Session.Db.wheelTuning;
                if (t != null) return t;
                if (_fallbackTuning == null) _fallbackTuning = ScriptableObject.CreateInstance<WheelTuning>();
                return _fallbackTuning;
            }
        }

        public WheelScreen(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "WheelScreen");
            UIKit.Img(Root, UIColors.Backdrop, null, true);

            // Witch note: parchment with a red wax seal.
            _noteCard = UIKit.Box(Root, "WitchNote", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 360f));
            UIKit.Parchment(_noteCard, new Color(0.99f, 0.95f, 0.85f));
            _noteCard.localEulerAngles = new Vector3(0f, 0f, -1.5f);
            var seal = UIKit.Box(_noteCard, "Seal", new Vector2(1f, 0f), new Vector2(-70f, 70f), new Vector2(96f, 96f));
            UIKit.Img(seal, UIColors.Seal, UIKit.RoundSprite);
            seal.localEulerAngles = new Vector3(0f, 0f, 12f);
            UIKit.Text(seal, "Mark", "C", 52, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            var nrt = UIKit.Rect(_noteCard, "Text", Vector2.zero, Vector2.one, new Vector2(48f, 110f), new Vector2(-48f, -48f));
            _noteText = UIKit.Label(nrt, "", 30, UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Italic);
            var hrt = UIKit.Rect(_noteCard, "Hint", Vector2.zero, new Vector2(1f, 0f), new Vector2(30f, 20f), new Vector2(-170f, 56f));
            _noteHint = UIKit.Label(hrt, UIStrings.HintContinue, 18, UIColors.InkSoft, TextAnchor.MiddleLeft, FontStyle.Italic);

            // Wheel.
            _wheelGroup = UIKit.Fill(Root, "WheelGroup");
            var title = UIKit.Rect(_wheelGroup, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -70f), new Vector2(0f, -14f));
            var tt = UIKit.Label(title, UIStrings.WheelTitle, 44, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            tt.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            _wheel = UIKit.Box(_wheelGroup, "Wheel", new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(540f, 540f));
            _wheelImg = UIKit.Img(_wheel, Color.white);
            var prt = UIKit.Box(_wheelGroup, "Pointer", new Vector2(0.5f, 0.5f), new Vector2(0f, 262f), new Vector2(44f, 56f));
            _pointer = UIKit.Img(prt, Color.white, UIKit.Pointer);
            var srt = UIKit.Rect(_wheelGroup, "Hint", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(-30f, 40f));
            _spinHint = UIKit.Label(srt, UIStrings.HintSpin, 18, UIColors.Parchment, TextAnchor.MiddleRight, FontStyle.Italic);

            _card = new HeirloomCard(Root);
        }

        /// <summary>Current wheel z rotation (degrees), for tests and capture.</summary>
        public float WheelRotation => _wheel.localEulerAngles.z;

        public override void Show()
        {
            base.Show();
            var death = Session.LastDeath;
            _result = death != null ? death.Wheel : null;
            var note = death != null ? death.WitchNote.Line : null;
            _noteRich = note != null && !note.IsEmpty ? note.text : "";
            if (_result == null || _result.IsSkipped)
                _noteRich += (_noteRich.Length > 0 ? "\n\n" : "") + "<size=20>" + UIStrings.WheelSkipped + "</size>";

            // Witch note typewriter (design/gdd/dynamic-flow.md §3.11): seen notes type faster and may be skipped with Esc.
            var flow = Session.Flow;
            bool seen = Session.Seen.IsSeen(note);
            _noteSkippable = LineGate.Skippable(seen, LineGate.IsStory(note));
            _noteReveal.Start(RichReveal.VisibleLength(_noteRich), WheelPacing.RevealCps(flow.revealCharsPerSecond, seen, flow.deathTextSpeedMult));
            Session.Seen.MarkSeen(note);
            _noteShown = -1;
            ShowNote();
            Enter(State.Note);
        }

        private void ShowNote()
        {
            if (_noteReveal.Visible == _noteShown) return;
            _noteShown = _noteReveal.Visible;
            _noteText.text = RichReveal.Apply(_noteRich, _noteShown);
        }

        private void Enter(State s)
        {
            Current = s;
            _noteCard.gameObject.SetActive(s == State.Note);
            _wheelGroup.gameObject.SetActive(s == State.Spin || s == State.Settle);
            _card.Root.gameObject.SetActive(s == State.Card);
            if (s == State.Spin) BuildWheel();
            if (s == State.Card)
            {
                var death = Session.LastDeath;
                _card.Set(death.ChosenHeirloom, UIStrings.NewHeirloomTitle, death.NewHeirloomNote, UIStrings.HintContinue);
            }
        }

        private void BuildWheel()
        {
            var tuning = Tuning;
            int n = _result.Slices.Count;
            var colors = new Color[n];
            var palette = tuning.sliceColors != null && tuning.sliceColors.Length > 0 ? tuning.sliceColors : UIColors.Wedges;
            for (int i = 0; i < n; i++) colors[i] = palette[i % palette.Length];
            if (n > 1 && n % palette.Length == 1) colors[n - 1] = palette[1 % palette.Length]; // no equal neighbours across 0°

            if (_generated != null) { Object.Destroy(_generated.texture); Object.Destroy(_generated); _generated = null; }
            if (tuning.wheelSprite != null) _wheelImg.sprite = tuning.wheelSprite;
            else { _generated = UIKit.MakeWheel(colors); _wheelImg.sprite = _generated; }
            _pointer.sprite = tuning.pointerSprite != null ? tuning.pointerSprite : UIKit.Pointer;

            for (int i = _wheel.childCount - 1; i >= 0; i--) Object.Destroy(_wheel.GetChild(i).gameObject);
            float slice = 360f / n, radius = _wheel.sizeDelta.x * 0.5f;
            for (int i = 0; i < n; i++)
            {
                // Wheel space: slice i spans [i·A,(i+1)·A) clockwise from the top. Labels read outward along the radius.
                float mid = (i + 0.5f) * slice, rad = mid * Mathf.Deg2Rad;
                var lrt = UIKit.Box(_wheel, "Slice" + i, new Vector2(0.5f, 0.5f),
                    new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * radius * 0.56f, new Vector2(radius * 0.7f, 40f));
                lrt.localEulerAngles = new Vector3(0f, 0f, 90f - mid);
                var label = UIKit.Label(lrt, UIKit.ShortName(_result.Slices[i].Heirloom), 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                var o = label.gameObject.AddComponent<Outline>(); o.effectColor = UIColors.Ink; o.effectDistance = new Vector2(1.5f, -1.5f);
            }
            _elapsed = 0f; _ffElapsed = 0f; _fastForward = false; _settle = 0f;
            // First wheel spins full length, later ones × wheelSpinMult; the end angle is the same (dynamic-flow §3.11).
            _spinDuration = WheelPacing.SpinDuration(tuning.spinDuration, Session.Seen.WheelSpinsShown, Session.Flow.wheelSpinMult);
            Session.Seen.MarkWheelShown();
            SetRotation(0f);
            _spinHint.text = UIStrings.HintSpin;
        }

        /// <summary>Positive z = counter-clockwise, so wheel-space angle R ends under the top pointer.</summary>
        private void SetRotation(float deg) => _wheel.localEulerAngles = new Vector3(0f, 0f, deg % 360f);

        public override void Tick(float dt)
        {
            dt = WheelPacing.ClampUiDelta(dt, Session.Flow.maxUiDelta);
            bool confirm = UIInput.ConfirmPressed() || UIInput.ClickPressed();
            var tuning = Tuning;
            switch (Current)
            {
                case State.Note:
                    var cmd = BubbleAdvance.Decide(_noteReveal.Complete, _noteSkippable, confirm, UIInput.SkipPressed(), false);
                    if (cmd == BubbleCommand.RevealAll) _noteReveal.CompleteNow();
                    else if (cmd == BubbleCommand.Advance || cmd == BubbleCommand.SkipSeen) { Confirm(); break; }
                    else _noteReveal.Tick(dt, UIInput.ConfirmHeld() ? Session.Flow.deathTextSpeedMult : 1f);
                    ShowNote();
                    break;
                case State.Spin:
                    float duration = _spinDuration;
                    float ffDur = Mathf.Max(0.01f, tuning.fastForwardDuration);
                    if (confirm && !_fastForward) { _fastForward = true; _ffFrom = _result.RotationAt(_elapsed, duration); _ffElapsed = 0f; }
                    float rot;
                    if (_fastForward)
                    {
                        _ffElapsed += dt;
                        float t = Mathf.Clamp01(_ffElapsed / ffDur);
                        rot = Mathf.Lerp(_ffFrom, _result.TotalRotation, 1f - (1f - t) * (1f - t));
                        if (t >= 1f) Enter(State.Settle);
                    }
                    else
                    {
                        _elapsed += dt;
                        rot = _result.RotationAt(_elapsed, duration);
                        if (_elapsed >= duration) Enter(State.Settle);
                    }
                    SetRotation(rot);
                    break;
                case State.Settle:
                    SetRotation(_result.TotalRotation);
                    _settle += dt;
                    _spinHint.text = UIKit.ShortName(_result.Chosen);
                    if (_settle >= tuning.settleDuration || confirm) Enter(State.Card);
                    break;
                default:
                    if (confirm) Confirm();
                    break;
            }
        }

        public override void Confirm()
        {
            switch (Current)
            {
                case State.Note:
                    if (_result == null || _result.IsSkipped) Session.RequestWheelDone();
                    else Enter(State.Spin);
                    break;
                case State.Spin:
                case State.Settle:
                    Enter(State.Card);
                    break;
                case State.Card:
                    Session.RequestWheelDone();
                    break;
            }
        }
    }
}
