using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Builds the gameplay side (camera, floor, player, enemies). Owned by the gameplay agent.</summary>
    public static class GameplayRoot
    {
        /// <summary>Called once by <see cref="GameBootstrap"/>. Creates the gameplay director, which listens to the session.</summary>
        public static void Build(Transform parent, GameSession session)
        {
            var go = new GameObject("Gameplay");
            go.transform.SetParent(parent, false);
            go.AddComponent<Gameplay.GameplayDirector>().Init(session);
        }
    }
}
