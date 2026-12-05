using UnityEngine;

namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// Screen state machine driven by <see cref="GameSession.PhaseChanged"/>:
    /// Title → Opening → Hub(+HUD, HubOverlay) ⇄ Playing(+HUD) → Wheel → Hub … → GameOver / SliceEnd.
    /// Displays state only; every change goes through GameSession.Request*.
    /// </summary>
    public sealed class UIController : MonoBehaviour
    {
        public GameSession Session { get; private set; }
        public TitleScreen Title { get; private set; }
        public OpeningScreen Opening { get; private set; }
        public HudView Hud { get; private set; }
        public HubOverlay Hub { get; private set; }
        public WheelScreen Wheel { get; private set; }
        public GameOverScreen GameOver { get; private set; }
        public SliceEndScreen SliceEnd { get; private set; }

        private UIScreen[] _all;
        private int _phaseFrame = -1;

        /// <summary>Builds every screen under <paramref name="canvas"/> and subscribes to the session.</summary>
        public void Init(GameSession session, RectTransform canvas)
        {
            Session = session;
            Hud = new HudView(canvas, session);
            Hub = new HubOverlay(canvas, session);
            Title = new TitleScreen(canvas, session);
            Opening = new OpeningScreen(canvas, session);
            Wheel = new WheelScreen(canvas, session);
            GameOver = new GameOverScreen(canvas, session);
            SliceEnd = new SliceEndScreen(canvas, session);
            _all = new UIScreen[] { Hud, Hub, Title, Opening, Wheel, GameOver, SliceEnd };
            foreach (var s in _all) s.Hide();

            session.PhaseChanged += OnPhase;
            session.Toast += OnToast;
            OnPhase(session.Phase);
        }

        void OnDestroy()
        {
            if (Session == null) return;
            Session.PhaseChanged -= OnPhase;
            Session.Toast -= OnToast;
        }

        private void OnToast(string text) => Hud.ShowToast(text);

        private void OnPhase(GamePhase phase)
        {
            _phaseFrame = Time.frameCount;
            foreach (var s in _all) s.Hide();
            switch (phase)
            {
                case GamePhase.Title: Title.Show(); break;
                case GamePhase.Opening: Opening.Show(); break;
                case GamePhase.Hub: Hud.Show(); Hub.Show(); break;
                case GamePhase.Playing: Hud.Show(); break;
                case GamePhase.Wheel: Wheel.Show(); break;
                case GamePhase.GameOver: GameOver.Show(); break;
                case GamePhase.SliceEnd: SliceEnd.Show(); break;
            }
        }

        /// <summary>The topmost interactive screen for the current phase.</summary>
        public UIScreen Active
        {
            get
            {
                switch (Session.Phase)
                {
                    case GamePhase.Title: return Title;
                    case GamePhase.Opening: return Opening;
                    case GamePhase.Hub: return Hub;
                    case GamePhase.Wheel: return Wheel;
                    case GamePhase.GameOver: return GameOver;
                    case GamePhase.SliceEnd: return SliceEnd;
                    default: return null;
                }
            }
        }

        /// <summary>Same as pressing E on the active screen.</summary>
        public void Confirm() => Active?.Confirm();

        void Update()
        {
            if (Session == null) return;
            float dt = Time.unscaledDeltaTime;
            var phase = Session.Phase;
            if (Hud.Visible)
            {
                Hud.ShowDoorHint = phase == GamePhase.Hub && !Hub.Busy;
                Hud.Tick(dt);
            }
            // Skip input on the frame the phase changed so one key press never counts twice.
            if (Time.frameCount == _phaseFrame) return;
            var active = Active;
            if (active != null && active.Visible) active.Tick(dt);
        }
    }
}
