using IstenmeyenMiras.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IstenmeyenMiras
{
    /// <summary>Builds every screen and the HUD. Owned by the UI agent.</summary>
    public static class UIRoot
    {
        /// <summary>Called once by <see cref="GameBootstrap"/>.</summary>
        public static void Build(Transform parent, GameSession session)
        {
            if (session == null) return;
            if (session.Db.uiFont != null) UIKit.Font = session.Db.uiFont;
            UIKit.WoodButtonSprite = session.Db.uiWoodButton;
            UIKit.WoodPanelSprite = session.Db.uiWoodPanel;

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.transform.SetParent(parent, false);
                var module = es.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
            }

            var canvasGo = new GameObject("UI", typeof(RectTransform));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var controller = canvasGo.AddComponent<UIController>();
            controller.Init(session, (RectTransform)canvasGo.transform);

            string folder = DebugTools.AutoCapture.FolderFromCommandLine();
            if (folder != null)
            {
                var cap = canvasGo.AddComponent<DebugTools.AutoCapture>();
                cap.Begin(controller, folder);
            }
        }
    }
}
