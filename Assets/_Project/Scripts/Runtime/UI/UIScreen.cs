using UnityEngine;

namespace IstenmeyenMiras.UI
{
    /// <summary>Base for a code-built screen. The controller calls Tick every frame while it is shown.</summary>
    public abstract class UIScreen
    {
        protected readonly GameSession Session;
        /// <summary>Root object; inactive while hidden.</summary>
        public RectTransform Root { get; protected set; }

        protected UIScreen(GameSession session) { Session = session; }

        public bool Visible => Root != null && Root.gameObject.activeSelf;

        /// <summary>Shows the screen and resets its state.</summary>
        public virtual void Show() { Root.gameObject.SetActive(true); Root.SetAsLastSibling(); }

        public virtual void Hide() { if (Root != null) Root.gameObject.SetActive(false); }

        /// <summary>Per-frame update with unscaled delta time.</summary>
        public virtual void Tick(float dt) { }

        /// <summary>Same as the player pressing E (used by input and by AutoCapture).</summary>
        public virtual void Confirm() { }
    }
}
