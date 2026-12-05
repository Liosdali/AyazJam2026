using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Owns the camera, input, darkness overlay and the current <see cref="Level"/>. Rebuilds the level on
    /// <see cref="GameSession.FloorRequested"/>, ticks it only while the phase is Playing or Hub, and writes the live
    /// player / boss values into the session for the HUD. Never references UI code.
    /// </summary>
    public sealed class GameplayDirector : MonoBehaviour
    {
        [Header("Kamera (16 px = 1 birim; görüş yükseklikleri FlowTuning / FloorDefinition'da)")]
        [Tooltip("Bakış yönünde ileri kayma (px)")] public float lookAhead = 48f;
        [Tooltip("Tırmanış için yukarı kayma (px)")] public float verticalBias = 24f;
        [Tooltip("Takip yumuşaklığı (1/s)")] public float followSharpness = 6f;
        [Tooltip("Uzun kare sınırı (s)")] public float maxDelta = 1f / 30f;

        GameSession _session;
        GameplayData _data;
        GameInput _input;
        Camera _cam;
        Level _level;
        SpriteRenderer _dark;
        Vector2 _camPx;
        float _look;
        CameraFraming _framing;
        bool _ticking;

        /// <summary>Called once by <see cref="GameplayRoot.Build"/>.</summary>
        public void Init(GameSession session)
        {
            _session = session;
            _data = GameplayData.Load(session.Db);
            Vis.SetFont(session.Db.uiFont);
            _input = new GameInput(); _input.Enable();

            var camGo = new GameObject("GameplayCamera");
            camGo.transform.SetParent(transform, false);
            camGo.tag = "MainCamera";
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true; _cam.orthographicSize = session.Flow.normalViewHeightTiles * 0.5f;
            _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.05f, 0.04f, 0.06f);
            _cam.nearClipPlane = -50f; _cam.farClipPlane = 50f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            if (FindFirstObjectByType<AudioListener>() == null) camGo.AddComponent<AudioListener>();

            _dark = Vis.Sprite(transform, "Darkness", PlaceholderArt.Darkness(), Order.Darkness, Vector2.zero);

            session.FloorRequested += OnFloorRequested;
            Build(0, false); // hub behind the title screen
        }

        void OnDestroy()
        {
            if (_session != null) _session.FloorRequested -= OnFloorRequested;
            _input?.Dispose();
        }

        void OnFloorRequested(int index) => Build(index, true);

        /// <summary>QA only: "-debugopenstairs" puts Torun on a step column of every boss room and opens the stairs 0.5 s in.</summary>
        static readonly bool DebugOpenStairs = System.Array.Exists(System.Environment.GetCommandLineArgs(),
            a => string.Equals(a, "-debugopenstairs", System.StringComparison.OrdinalIgnoreCase));
        float _debugStairsT = -1f;

        /// <summary>QA only: "-debugbossattack i" puts Torun in the boss room and starts the boss's attack i 1.3 s in.</summary>
        static readonly int DebugBossAttack = DebugArgInt("-debugbossattack");
        float _debugAttackT = -1f;

        static int DebugArgInt(string flag)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], flag, System.StringComparison.OrdinalIgnoreCase) && int.TryParse(args[i + 1], out int v)) return v;
            return -1;
        }

        void Build(int index, bool report)
        {
            _level?.Destroy();
            _level = new Level(_session, _data, index, transform, _input, _cam);
            _camPx = _level.Player.Center; _look = 0f;
            _framing = new CameraFraming(_session.Flow.viewTransitionSeconds);
            _framing.Snap(_level.WantsBossView);
            UpdateCamera(1f);
            _debugStairsT = DebugOpenStairs && index >= 1 ? 0.5f : -1f;
            int atMs = DebugArgInt("-debugbossattackms");   // when to start it (default 1300 ms; screenshots are at 2 s)
            _debugAttackT = DebugBossAttack >= 0 && index >= 1 && _level.Boss != null ? (atMs > 0 ? atMs / 1000f : 1.3f) : -1f;
            if (_debugAttackT > 0f)
            {
                // Torun stands on the arena floor, 120 px from the boss towards the door side.
                var b = _level.Boss; float dir = b.Pos.x > _level.ArenaPx.center.x ? -1f : 1f;
                foreach (float off in new[] { 120f, 100f, 140f, 80f, 160f, 60f })
                {
                    _level.Player.Pos = new Vector2(b.Pos.x + dir * off, b.Pos.y + 2f);
                    if (!_level.Map.Overlaps(_level.Player.Box)) break;
                }
                _camPx = _level.Player.Center;
            }
            if (report) _session.ReportFloorEntered(index, index == 0 ? "Diriliş Ocağı" : _level.Floor != null ? _level.Floor.displayName : "Kat " + index);
            WriteSession();
        }

        void Update()
        {
            if (_level == null) return;
            var phase = _session.Phase;
            if (phase == GamePhase.Playing || phase == GamePhase.Hub)
            {
                _ticking = true;
                float dt = Mathf.Min(Time.deltaTime, maxDelta);
                if (_level.Boss == null || !_level.Boss.Active) _session.BossName = null;
                _level.Tick(dt);
                if (_debugStairsT > 0f && (_debugStairsT -= dt) <= 0f) _level.DebugOpenStairsOnStep();
                if (_debugAttackT > 0f && (_debugAttackT -= dt) <= 0f) _level.Boss?.DebugStartAttack(DebugBossAttack);
            }
            else if (_ticking)
            {
                // Leaving Playing/Hub: no stale presses, freeze or shake when the phase comes back (engine notes REQUIRED 7).
                _ticking = false;
                _level.ClearFeel();
            }
            if (_level == null) return;
            UpdateCamera(Time.deltaTime, Mathf.Min(Time.unscaledDeltaTime, _data.Tuning.maxRealDelta));
            UpdateDarkness();
            WriteSession();
        }

        void WriteSession()
        {
            var p = _level.Player;
            _session.Hp = p.Hp; _session.MaxHp = p.MaxHp; _session.Mana = p.Mana; _session.ManaMax = p.ManaMax;
            if (_level.IsHub) _session.BossName = null;
        }

        /// <summary>Follow camera with look-ahead and upward bias, clamped to the map, snapped to the pixel grid.</summary>
        void UpdateCamera(float dt, float dtReal = 0f)
        {
            var p = _level.Player;
            _look = Mathf.MoveTowards(_look, p.Facing * lookAhead, lookAhead * 2f * dt);
            var target = p.Center + new Vector2(_look, verticalBias);
            _camPx = Vector2.Lerp(_camPx, target, 1f - Mathf.Exp(-followSharpness * dt));
            // Normal rooms are tight; inside the boss arena the view eases (real time) to the wide arena framing and centres
            // on the arena. The ease runs on unscaled time so hit-stop (gameplay dt = 0) never freezes it.
            var flow = _session.Flow;
            _framing.Tick(dtReal, _level.WantsBossView);
            float bossTiles = _level.Floor != null && _level.Floor.bossViewHeightTiles > 0f ? _level.Floor.bossViewHeightTiles : flow.bossViewHeightTiles;
            _cam.orthographicSize = _framing.ViewHeightTiles(flow.normalViewHeightTiles, bossTiles) * 0.5f;
            float halfH = _cam.orthographicSize * TileWorld.Tile, halfW = halfH * _cam.aspect;
            var map = _level.Map;
            // Clamp AFTER blending with the arena centre, so the view never leaves the map (arena at the map edge: edge wins).
            var c = CameraFraming.ClampToMap(_framing.Center(_camPx, _level.ArenaCenterPx), halfW, halfH, map.WidthPx, map.HeightPx);
            // A3 shake (design/gdd/dynamic-flow.md §3.4): whole-pixel offset added AFTER map clamping and rounding, never
            // written back into _camPx (smoothing stays clean); none outside Playing/Hub.
            var phase = _session.Phase;
            var shake = phase == GamePhase.Playing || phase == GamePhase.Hub ? _level.Shake.Offset(_session.ScreenShakeScale) : Vector2Int.zero;
            _cam.transform.position = new Vector3((Mathf.Round(c.x) + shake.x) / TileWorld.Tile, (Mathf.Round(c.y) + shake.y) / TileWorld.Tile, -10f);
            _level.UpdateParallax(_cam.transform.position);
        }

        /// <summary>Loş kiler (design §7.3): light radius around Torun (×2 with Parlayan Gözler), ambient brightness outside.</summary>
        void UpdateDarkness()
        {
            var f = _level.Floor;
            if (_level.IsHub || f == null) { _dark.enabled = false; return; }
            _dark.enabled = true;
            float r = f.lightRadius > 0f ? f.lightRadius : 96f;
            if (_level.Has(HeirloomBehaviour.WideLight)) r *= _level.P(HeirloomBehaviour.WideLight).lightRadiusMult;
            _dark.transform.position = Vis.ToWorld(_level.Player.Center);
            _dark.transform.localScale = Vector3.one * (r / PlaceholderArt.DarknessHoleRadius);
            _dark.color = new Color(0f, 0f, 0f, 1f - f.ambientBrightness);
        }
    }
}
