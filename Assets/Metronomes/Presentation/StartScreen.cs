using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Metronomes
{
    internal sealed class StartScreen : IDisposable
    {
        readonly GameObject canvas;
        readonly Image button;
        readonly Font serif, sans;
        static readonly Color32 Gold = new(237, 194, 126, 255);
        static readonly Color32 Paper = new(255, 239, 206, 255);
        static readonly Color32 Ink = new(27, 20, 16, 255);

        public StartScreen(Transform parent)
        {
            canvas = new GameObject("Start screen", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(parent, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            serif = Font.CreateDynamicFontFromOSFont(new[] { "Baskerville Old Face", "Georgia", "Times New Roman", "Liberation Serif" }, 86);
            sans = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Helvetica Neue", "Arial", "Liberation Sans" }, 26);

            Label("100 Metronomes", serif, 91, 427, Paper);
            for (int side = -1; side <= 1; side += 2)
            {
                Rectangle("Rule", 102 * side, 366, 165, 1.5f, Gold);
                Diamond(197 * side, 366, 4);
                Diamond(181 * side, -404, 8);
                Rectangle("Rule", 239 * side, -404, 87, 1, Gold);
            }
            Diamond(0, 366, 10);
            Rectangle("Border", 0, -404, 298, 83, Gold);
            Rectangle("Inset", 0, -404, 294, 79, Ink);
            button = Rectangle("Start", 0, -404, 284, 69, Gold);
            Label("S T A R T", sans, 26, -402, Ink).fontStyle = FontStyle.Bold;
            Label("Click in rhythm to lead the ensemble", sans, 25, -480, Paper);
        }

        public bool StartRequested()
        {
            bool hover = RectTransformUtility.RectangleContainsScreenPoint(button.rectTransform, Input.mousePosition);
            button.color = hover ? Paper : Gold;
            return hover && Input.GetMouseButtonDown(0);
        }

        public void Hide() => canvas.SetActive(false);

        void Diamond(float x, float y, float size)
        {
            var item = Rectangle("Diamond", x, y, size, size, Gold);
            item.transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        Image Rectangle(string name, float x, float y, float width, float height, Color color)
        {
            var fill = Element<Image>(name, x, y, width, height);
            fill.color = color;
            return fill;
        }

        Text Label(string text, Font font, int size, float y, Color color)
        {
            var label = Element<Text>(text, 0, y, 1600, size * 1.6f);
            label.alignment = TextAnchor.MiddleCenter;
            label.font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.text = text;
            label.color = color;
            if (color != (Color)Ink)
            {
                var shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectDistance = new Vector2(0,-2);
                shadow.effectColor = new Color(0,0,0,.85f);
            }
            return label;
        }

        T Element<T>(string title, float x, float y, float width, float height) where T : Graphic
        {
            var graphic = new GameObject(title, typeof(RectTransform)).AddComponent<T>();
            graphic.transform.SetParent(canvas.transform, false);
            graphic.rectTransform.sizeDelta = new Vector2(width, height);
            graphic.rectTransform.anchoredPosition = new Vector2(x, y);
            graphic.raycastTarget = false;
            return graphic;
        }

        public void Dispose()
        {
            Object.Destroy(serif);
            Object.Destroy(sans);
        }
    }
}
