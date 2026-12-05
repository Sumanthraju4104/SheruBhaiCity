using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SheruBhai
{
    /// <summary>Small helpers for building uGUI from code (no prefabs or sprites needed).</summary>
    public static class UIKit
    {
        static Font font;
        static Sprite circle;

        public static Font F
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                        float a = Mathf.Clamp01((n / 2f - 1f - d) * 1.2f);
                        tex.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                return circle;
            }
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        public static void Stretch(RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b);
            r.offsetMax = new Vector2(-rt, -t);
        }

        public static Image Box(Transform parent, string name, Color c, bool round = false)
        {
            var r = NewRect(name, parent);
            var i = r.gameObject.AddComponent<Image>();
            i.color = c;
            if (round) i.sprite = Circle;
            return i;
        }

        public static Text Txt(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Bold)
        {
            var r = NewRect("Text", parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = F;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = a;
            t.fontStyle = st;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            // drop shadow for readability over the 3D scene
            var sh = r.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.8f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        public static Button Btn(Transform parent, string label, int fs, Color bg, Vector2 size, Action onClick, bool round = false)
        {
            var img = Box(parent, "Button_" + label, bg, round);
            img.rectTransform.sizeDelta = size;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            var t = Txt(img.transform, label, fs, Color.white);
            Stretch(t.rectTransform);
            return b;
        }
    }

    /// <summary>On-screen virtual joystick.</summary>
    public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform baseRect, knob;
        public float radius = 110f;

        public void OnPointerDown(PointerEventData e) { OnDrag(e); }

        public void OnDrag(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, e.position, e.pressEventCamera, out var local);
            Vector2 v = Vector2.ClampMagnitude(local, radius);
            knob.anchoredPosition = v;
            Vector2 n = v / radius;
            GameInput.UiMove = n.magnitude < 0.12f ? Vector2.zero : n;
        }

        public void OnPointerUp(PointerEventData e)
        {
            knob.anchoredPosition = Vector2.zero;
            GameInput.UiMove = Vector2.zero;
        }

        void OnDisable() { GameInput.UiMove = Vector2.zero; }
    }

    /// <summary>Button that reports whether it is held (fire button).</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public void OnPointerDown(PointerEventData e) { GameInput.UiFire = true; }
        public void OnPointerUp(PointerEventData e) { GameInput.UiFire = false; }
        void OnDisable() { GameInput.UiFire = false; }
    }

    /// <summary>Invisible pad covering the screen; dragging it rotates the camera.</summary>
    public class LookPad : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData e)
        {
            // only the right 60% of the screen rotates the camera, so the joystick does not fight it
            if (e.pressPosition.x < Screen.width * 0.4f) return;
            GameInput.UiLook += e.delta;
        }
    }
}
