using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// The only object in Game.unity. Loads the database, creates the session, then lets the
    /// gameplay side and the UI side build themselves. Press Play on Game.unity to play.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Tooltip("Leave empty to load Resources/GameDatabase.")]
        public GameDatabase database;

        public GameSession Session { get; private set; }

        void Awake()
        {
            if (database == null) database = Resources.Load<GameDatabase>("GameDatabase");
            if (database == null) { Debug.LogError("GameDatabase not found in Resources."); enabled = false; return; }
            Application.targetFrameRate = 60;
            Session = new GameSession(database);
            GameplayRoot.Build(transform, Session); // Scripts/Runtime/Gameplay
            UIRoot.Build(transform, Session);       // Scripts/Runtime/UI
        }
    }
}
