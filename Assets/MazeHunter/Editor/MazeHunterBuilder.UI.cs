using System;
using TMPro;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MazeHunter.EditorTools
{
    /// <summary>Part 4 of the builder: helpers that create uGUI / TextMeshPro elements.</summary>
    public static partial class MazeHunterBuilder
    {
        static readonly Color PanelColor = new Color(0.07f, 0.09f, 0.14f, 0.98f);
        static readonly Color ButtonColor = new Color(0.18f, 0.42f, 0.85f, 1f);
        static readonly Color DangerColor = new Color(0.75f, 0.22f, 0.25f, 1f);
        static readonly Color GoodColor = new Color(0.2f, 0.65f, 0.35f, 1f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

        static TMP_FontAsset Font => TMP_Settings.defaultFontAsset;

        static Canvas NewCanvas(string name, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;   // keeps the layout on any resolution
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static void CreateEventSystem()
        {
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            Type inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null) go.AddComponent(inputSystemModule);
            else go.AddComponent<StandaloneInputModule>();
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 position, Vector2 box,
            TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null, FontStyles style = FontStyles.Normal)
        {
            RectTransform rt = NewRect(name, parent);
            Place(rt, anchor, position, box);
            TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 position, Vector2 size, bool sliced = false)
        {
            RectTransform rt = NewRect(name, parent);
            Place(rt, anchor, position, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        static Button Btn(Transform parent, string label, Vector2 position, Vector2 size, Object target, string method, Color? color = null)
        {
            RectTransform rt = NewRect("Button_" + label.Replace(" ", ""), parent);
            Place(rt, new Vector2(0.5f, 0.5f), position, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            img.color = color ?? ButtonColor;

            Button button = rt.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f);
            colors.colorMultiplier = 1.2f;
            button.colors = colors;

            TextMeshProUGUI t = Text(rt, "Label", label, size.y * 0.42f, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            Stretch(t.rectTransform);

            rt.gameObject.AddComponent<UIButtonFeedback>();

            if (target != null && !string.IsNullOrEmpty(method))
            {
                UnityAction action = (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), target, method);
                UnityEventTools.AddVoidPersistentListener(button.onClick, action);
            }
            return button;
        }

        /// <summary>Full-screen dim background with a rounded box in the middle.</summary>
        static GameObject Modal(Transform parent, string name, Vector2 boxSize, out RectTransform box)
        {
            RectTransform root = NewRect(name, parent);
            Stretch(root);
            Image dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.75f);

            box = NewRect("Box", root);
            Place(box, new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            Image bg = box.gameObject.AddComponent<Image>();
            bg.sprite = panelSprite;
            bg.type = Image.Type.Sliced;
            bg.color = PanelColor;
            return root.gameObject;
        }

        static Slider MakeSlider(Transform parent, string label, Vector2 position)
        {
            Text(parent, label + "Label", label, 32, new Vector2(0.5f, 0.5f), position + new Vector2(-230f, 0f), new Vector2(260f, 50f), TextAlignmentOptions.Left);

            RectTransform rt = NewRect(label + "Slider", parent);
            Place(rt, new Vector2(0.5f, 0.5f), position + new Vector2(130f, 0f), new Vector2(380f, 30f));
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position + new Vector2(130f, 0f);

            Image background = Img(rt, "Background", panelSprite, new Color(1f, 1f, 1f, 0.15f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            Stretch(background.rectTransform);

            RectTransform fillArea = NewRect("Fill Area", rt);
            Stretch(fillArea);
            Image fill = Img(fillArea, "Fill", panelSprite, ButtonColor, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            RectTransform handleArea = NewRect("Handle Area", rt);
            Stretch(handleArea);
            Image handle = Img(handleArea, "Handle", circleSprite, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
            handle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            handle.raycastTarget = true;

            Slider slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.7f;
            background.raycastTarget = true;
            return slider;
        }

        static Toggle MakeToggle(Transform parent, string label, Vector2 position)
        {
            Text(parent, label + "Label", label, 32, new Vector2(0.5f, 0.5f), position + new Vector2(-230f, 0f), new Vector2(260f, 50f), TextAlignmentOptions.Left);

            RectTransform rt = NewRect(label + "Toggle", parent);
            Place(rt, new Vector2(0.5f, 0.5f), position + new Vector2(-40f, 0f), new Vector2(50f, 50f));
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position + new Vector2(-40f, 0f);
            Image box = rt.gameObject.AddComponent<Image>();
            box.sprite = panelSprite;
            box.type = Image.Type.Sliced;
            box.color = new Color(1f, 1f, 1f, 0.2f);
            Image check = Img(rt, "Checkmark", circleSprite, ButtonColor, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
            check.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            check.rectTransform.anchoredPosition = Vector2.zero;

            Toggle toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = true;
            return toggle;
        }

        /// <summary>The settings window used both in the main menu and in the pause menu.</summary>
        static GameObject BuildSettingsWindow(Transform parent, Object backTarget, string backMethod)
        {
            GameObject root = Modal(parent, "SettingsPanel", new Vector2(760f, 560f), out RectTransform box);
            Text(box, "Title", "Settings", 60, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 80f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            Slider music = MakeSlider(box, "Music", new Vector2(0f, 90f));
            Slider sfx = MakeSlider(box, "Effects", new Vector2(0f, 0f));
            Toggle full = MakeToggle(box, "Fullscreen", new Vector2(0f, -90f));
            Btn(box, "Back", new Vector2(0f, -200f), new Vector2(320f, 80f), backTarget, backMethod);

            SettingsPanel panel = root.AddComponent<SettingsPanel>();
            Set(panel, "musicSlider", music);
            Set(panel, "sfxSlider", sfx);
            Set(panel, "fullscreenToggle", full);
            return root;
        }
    }
}
