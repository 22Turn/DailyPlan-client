using UnityEngine;
using UnityEngine.UI;

namespace DailyPlan.UI
{
    /// <summary>
    /// 程式化 UGUI 小工具。M0 原型用，正式 UI 之後換 prefab + 美術。
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Bg = new(0.13f, 0.14f, 0.18f);
        public static readonly Color TextMain = new(0.95f, 0.95f, 0.93f);
        public static readonly Color TextDim = new(0.65f, 0.66f, 0.70f);
        public static readonly Color DogColor = new(0.95f, 0.60f, 0.29f);  // 暖色、陽光
        public static readonly Color CatColor = new(0.72f, 0.60f, 0.97f);  // 柔和、低彩度
        public static readonly Color WingColor = new(0.34f, 0.80f, 0.95f); // 清爽、天空感

        private static Font _font;

        /// <summary>動態載入含 CJK 的系統字型（M0 在 Windows/macOS 開發機跑）</summary>
        public static Font DefaultFont
        {
            get
            {
                if (_font == null)
                {
                    _font = Font.CreateDynamicFontFromOSFont(new[]
                    {
                        "Microsoft JhengHei UI", "Microsoft JhengHei",
                        "PingFang TC", "Noto Sans CJK TC", "Arial",
                    }, 24);
                }
                return _font;
            }
        }

        public static Canvas CreateCanvas(string name = "Canvas")
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>全螢幕底板 + 置中的垂直排版容器</summary>
        public static RectTransform CreateScreen(Transform parent, string name)
        {
            var panel = new GameObject(name, typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(parent, false);
            panel.color = Bg;
            Stretch(panel.rectTransform);

            var content = new GameObject("Content", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter))
                .GetComponent<RectTransform>();
            content.SetParent(panel.transform, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);

            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return content;
        }

        public static Text CreateText(Transform parent, string text, int size, Color color, float width = 900)
        {
            var t = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = DefaultFont;
            t.fontSize = size;
            t.color = color;
            t.text = text;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.rectTransform.sizeDelta = new Vector2(width, size * 1.6f);
            return t;
        }

        public static Button CreateButton(Transform parent, string label, Color bg, Vector2 size)
        {
            var image = new GameObject("Button", typeof(Image), typeof(Button)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = bg;
            image.rectTransform.sizeDelta = size;

            var text = CreateText(image.transform, label, 40, Color.white, size.x - 20);
            Stretch(text.rectTransform);

            return image.GetComponent<Button>();
        }

        /// <summary>全螢幕底板 + 垂直捲動的內容容器（清單較長的畫面用）</summary>
        public static RectTransform CreateScrollScreen(Transform parent, string name)
        {
            var panel = new GameObject(name, typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(parent, false);
            panel.color = Bg;
            Stretch(panel.rectTransform);

            var scroll = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect))
                .GetComponent<ScrollRect>();
            scroll.transform.SetParent(panel.transform, false);
            Stretch((RectTransform)scroll.transform);

            var viewport = new GameObject("Viewport", typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(scroll.transform, false);
            Stretch(viewport);

            var content = new GameObject("Content", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter))
                .GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);

            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 20;
            layout.padding = new RectOffset(0, 0, 50, 80);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            return content;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static void Clear(Transform root)
        {
            for (var i = root.childCount - 1; i >= 0; i--)
                Object.Destroy(root.GetChild(i).gameObject);
        }
    }
}
