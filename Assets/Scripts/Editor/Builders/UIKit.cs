using MudRider.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Small uGUI construction kit used by the scene builder. Every element is created in code and themed
    /// from the UITheme asset so all screens share the same look.
    /// </summary>
    public sealed class UIKit
    {
        public readonly UITheme Theme;
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;

        public UIKit(UITheme theme)
        {
            Theme = theme;
        }

        // ------------------------------------------------------------------ roots

        public Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static GameObject CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return go;
        }

        public RectTransform SafeArea(Transform parent)
        {
            var rt = Rect("SafeArea", parent);
            Stretch(rt);
            rt.gameObject.AddComponent<SafeAreaFitter>();
            return rt;
        }

        // ------------------------------------------------------------------ primitives

        public RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        public static void Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static void PlaceCentered(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public Image Image(string name, Transform parent, Sprite sprite, Color color, bool sliced = true)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced && sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false;
            img.preserveAspect = !sliced;
            return img;
        }

        public Image Panel(string name, Transform parent, Color? color = null, bool blockRaycasts = true)
        {
            var img = Image(name, parent, Theme.roundedRect, color ?? Theme.panel);
            img.raycastTarget = blockRaycasts;
            return img;
        }

        public Image Overlay(string name, Transform parent, float alpha = 0.72f)
        {
            var img = Image(name, parent, null, new Color(0.02f, 0.04f, 0.02f, alpha));
            img.raycastTarget = true;
            Stretch(img.rectTransform);
            return img;
        }

        public TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center, bool title = false)
        {
            var rt = Rect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.font = title ? Theme.titleFont : Theme.bodyFont;
            tmp.color = color ?? Theme.text;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.fontStyle = title ? FontStyles.Bold : FontStyles.Normal;
            if (title) tmp.characterSpacing = 4f;
            return tmp;
        }

        public TextMeshProUGUI Title(string name, Transform parent, string text, float size = 72f)
        {
            var t = Label(name, parent, text, size, Theme.text, TextAlignmentOptions.Center, true);
            return t;
        }

        public Image Icon(string name, Transform parent, Sprite sprite, Color? color, Vector2 size)
        {
            var img = Image(name, parent, sprite, color ?? Theme.text, false);
            img.rectTransform.sizeDelta = size;
            img.preserveAspect = true;
            return img;
        }

        // ------------------------------------------------------------------ buttons

        public Button Button(string name, Transform parent, string text, Vector2 size, Color? color = null, float fontSize = 40f, Sprite icon = null, bool backSfx = false)
        {
            var bg = Image(name, parent, Theme.roundedRect, color ?? Theme.primary);
            bg.raycastTarget = true;
            bg.rectTransform.sizeDelta = size;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var sfx = bg.gameObject.AddComponent<UIButtonSfx>();
            EditorHelpers.Set(sfx, "isBackButton", backSfx);

            // Bottom shadow strip for a chunky arcade feel.
            var shade = Image("Shade", bg.transform, Theme.roundedRect, new Color(0f, 0f, 0f, 0.22f));
            shade.rectTransform.anchorMin = new Vector2(0f, 0f);
            shade.rectTransform.anchorMax = new Vector2(1f, 0f);
            shade.rectTransform.pivot = new Vector2(0.5f, 0f);
            shade.rectTransform.anchoredPosition = Vector2.zero;
            shade.rectTransform.sizeDelta = new Vector2(0f, Mathf.Min(14f, size.y * 0.18f));

            if (icon != null)
            {
                var ic = Icon("Icon", bg.transform, icon, Theme.text, new Vector2(size.y * 0.55f, size.y * 0.55f));
                if (string.IsNullOrEmpty(text))
                {
                    PlaceCentered(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.y * 0.58f, size.y * 0.58f));
                }
                else
                {
                    Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(size.y * 0.25f, 0f), new Vector2(size.y * 0.55f, size.y * 0.55f));
                    ic.rectTransform.pivot = new Vector2(0f, 0.5f);
                }
            }
            if (!string.IsNullOrEmpty(text))
            {
                var label = Label("Label", bg.transform, text, fontSize, Theme.text, TextAlignmentOptions.Center, true);
                Stretch(label.rectTransform, 8f);
                if (icon != null) label.rectTransform.offsetMin = new Vector2(size.y * 0.75f, 8f);
            }
            return button;
        }

        public Button IconButton(string name, Transform parent, Sprite icon, float size, Color? color = null, bool backSfx = false)
        {
            var bg = Image(name, parent, Theme.circle, color ?? Theme.panelLight, false);
            bg.raycastTarget = true;
            bg.rectTransform.sizeDelta = new Vector2(size, size);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var sfx = bg.gameObject.AddComponent<UIButtonSfx>();
            EditorHelpers.Set(sfx, "isBackButton", backSfx);
            var ic = Icon("Icon", bg.transform, icon, Theme.text, new Vector2(size * 0.55f, size * 0.55f));
            PlaceCentered(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.55f, size * 0.55f));
            return button;
        }

        public TextMeshProUGUI ButtonLabel(Button button) => button.GetComponentInChildren<TextMeshProUGUI>();

        // ------------------------------------------------------------------ controls

        public Slider Slider(string name, Transform parent, Vector2 size)
        {
            var root = Rect(name, parent);
            root.sizeDelta = size;
            var slider = root.gameObject.AddComponent<Slider>();
            var bg = Image("Background", root, Theme.roundedRectSmall, new Color(0f, 0f, 0f, 0.4f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.3f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.7f);
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
            var fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.3f);
            fillArea.anchorMax = new Vector2(1f, 0.7f);
            fillArea.offsetMin = new Vector2(6f, 0f);
            fillArea.offsetMax = new Vector2(-6f, 0f);
            var fill = Image("Fill", fillArea, Theme.roundedRectSmall, Theme.primary);
            Stretch(fill.rectTransform);
            var handleArea = Rect("Handle Slide Area", root);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);
            var handle = Image("Handle", handleArea, Theme.circle, Theme.secondary, false);
            handle.rectTransform.sizeDelta = new Vector2(size.y, 0f);
            handle.raycastTarget = true;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.7f;
            return slider;
        }

        public Toggle Toggle(string name, Transform parent, float size)
        {
            var bg = Image(name, parent, Theme.roundedRectSmall, Theme.panelLight);
            bg.raycastTarget = true;
            bg.rectTransform.sizeDelta = new Vector2(size, size);
            var toggle = bg.gameObject.AddComponent<Toggle>();
            var check = Icon("Checkmark", bg.transform, Theme.checkIcon, Theme.secondary, new Vector2(size * 0.7f, size * 0.7f));
            PlaceCentered(check.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.7f, size * 0.7f));
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.isOn = true;
            return toggle;
        }

        public Image ProgressBar(string name, Transform parent, Vector2 size, Color fillColor, out Image fill)
        {
            var bg = Image(name, parent, Theme.roundedRectSmall, new Color(0f, 0f, 0f, 0.45f));
            bg.rectTransform.sizeDelta = size;
            fill = Image("Fill", bg.transform, Theme.roundedRectSmall, fillColor);
            Stretch(fill.rectTransform, 4f);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0.5f;
            return bg;
        }

        public StarDisplay Stars(string name, Transform parent, float starSize, float spacing = 6f)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(starSize * 3f + spacing * 2f, starSize);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            var display = rt.gameObject.AddComponent<StarDisplay>();
            var images = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var star = Icon("Star" + i, rt, Theme.starIcon, Theme.starOff, new Vector2(starSize, starSize));
                var le = star.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = starSize;
                le.preferredHeight = starSize;
                images[i] = star;
            }
            EditorHelpers.SetArray(display, "stars", images);
            EditorHelpers.Set(display, "onColor", Theme.starOn);
            EditorHelpers.Set(display, "offColor", Theme.starOff);
            return display;
        }

        public CoinDisplay CoinCounter(string name, Transform parent, Vector2 anchor, Vector2 position)
        {
            var bg = Image(name, parent, Theme.roundedRect, new Color(0f, 0f, 0f, 0.45f));
            Place(bg.rectTransform, anchor, position, new Vector2(230f, 70f));
            var icon = Icon("CoinIcon", bg.transform, Theme.coinIcon, Theme.coin, new Vector2(46f, 46f));
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(46f, 46f));
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            var label = Label("Amount", bg.transform, "0", 38f, Theme.text, TextAlignmentOptions.MidlineRight, true);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(70f, 0f);
            label.rectTransform.offsetMax = new Vector2(-18f, 0f);
            var display = bg.gameObject.AddComponent<CoinDisplay>();
            EditorHelpers.Set(display, "label", label);
            return display;
        }

        public UIToast Toast(Transform parent)
        {
            var bg = Image("Toast", parent, Theme.roundedRect, new Color(0f, 0f, 0f, 0.6f));
            PlaceCentered(bg.rectTransform, new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(640f, 90f));
            var group = bg.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            var label = Label("Label", bg.transform, "", 40f, Theme.secondary, TextAlignmentOptions.Center, true);
            Stretch(label.rectTransform, 10f);
            var toast = bg.gameObject.AddComponent<UIToast>();
            EditorHelpers.Set(toast, "label", label);
            EditorHelpers.Set(toast, "group", group);
            return toast;
        }

        // ------------------------------------------------------------------ layout helpers

        public VerticalLayoutGroup VerticalList(RectTransform rt, float spacing, RectOffset padding = null, TextAnchor align = TextAnchor.UpperCenter)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childAlignment = align;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            return layout;
        }

        public HorizontalLayoutGroup HorizontalList(RectTransform rt, float spacing, TextAnchor align = TextAnchor.MiddleCenter, bool expand = false)
        {
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = align;
            layout.childForceExpandWidth = expand;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = expand;
            layout.childControlHeight = false;
            return layout;
        }

        public static LayoutElement Fixed(Component c, float width, float height)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.preferredHeight = height;
            le.minHeight = height;
            // Layout groups here do not control child sizes, so the rect itself must carry the size too.
            var rt = c.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(width, height);
            return le;
        }

        /// <summary>A UIScreen (CanvasGroup + fade) root stretched over the canvas, with a dark overlay and a centred panel.</summary>
        public T Screen<T>(string name, Transform parent, Vector2 panelSize, out RectTransform panel, bool overlay = true, bool startHidden = true) where T : UIScreen
        {
            var root = Rect(name, parent);
            Stretch(root);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var screen = root.gameObject.AddComponent<T>();
            if (overlay) Overlay("Dim", root);
            var panelImg = Panel("Panel", root);
            PlaceCentered(panelImg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);
            panel = panelImg.rectTransform;
            EditorHelpers.Set(screen, "scaleTarget", panel);
            if (startHidden)
            {
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
                root.gameObject.SetActive(false);
            }
            return screen;
        }

        public Image Background(Transform parent, Sprite artwork, Color tint)
        {
            var bg = Image("Background", parent, null, Theme.background);
            Stretch(bg.rectTransform);
            if (artwork != null)
            {
                var art = Image("Artwork", bg.transform, artwork, tint, false);
                Stretch(art.rectTransform);
                art.preserveAspect = false;
                art.type = UnityEngine.UI.Image.Type.Simple;
                var vignette = Image("Vignette", bg.transform, null, new Color(0f, 0f, 0f, 0.35f));
                Stretch(vignette.rectTransform);
            }
            return bg;
        }

        public TextMeshProUGUI Header(Transform parent, string title, out Button back)
        {
            var bar = Image("Header", parent, null, new Color(0f, 0f, 0f, 0.35f));
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, 120f);
            back = IconButton("BackButton", bar.transform, Theme.arrowLeftIcon, 84f, Theme.panelLight, true);
            Place(back.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(84f, 84f));
            var label = Title("Title", bar.transform, title, 58f);
            PlaceCentered(label.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 100f));
            return label;
        }
    }
}
