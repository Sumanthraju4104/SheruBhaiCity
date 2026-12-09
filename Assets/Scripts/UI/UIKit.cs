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

        static Sprite card, glossy, glossyCircle;

        /// <summary>Anti-aliased rounded rectangle / circle, optionally with a soft top-to-bottom gloss. 9-sliced, so it stretches to any size.</summary>
        static Sprite MakeRound(int n, float radius, bool gloss, bool asCircle)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d;
                    if (asCircle) d = Vector2.Distance(new Vector2(px, py), new Vector2(half, half)) - (half - 1.5f);
                    else
                    {
                        // signed distance to a rounded box
                        float qx = Mathf.Abs(px - half) - (half - 1.5f - radius);
                        float qy = Mathf.Abs(py - half) - (half - 1.5f - radius);
                        d = Mathf.Min(Mathf.Max(qx, qy), 0f) + new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude - radius;
                    }
                    float a = Mathf.Clamp01(0.5f - d);
                    float v = 1f;
                    if (gloss)
                    {
                        float t = py / n;                       // 0 bottom .. 1 top
                        v = Mathf.Lerp(0.78f, 1.0f, t);
                        if (d < 0f && d > -2.2f && t > 0.5f) v = Mathf.Min(1.18f, v + 0.16f);   // thin light rim along the top edge
                    }
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(v), Mathf.Clamp01(v), Mathf.Clamp01(v), a));
                }
            tex.Apply();
            float b = asCircle ? 0f : radius + 2f;
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        public static Sprite Card { get { if (card == null) card = MakeRound(64, 20f, false, false); return card; } }
        public static Sprite Glossy { get { if (glossy == null) glossy = MakeRound(64, 24f, true, false); return glossy; } }
        public static Sprite GlossyCircle { get { if (glossyCircle == null) glossyCircle = MakeRound(128, 0f, true, true); return glossyCircle; } }

        /// <summary>Rounded panel / card (use instead of Box for windows, rows and panels).</summary>
        public static Image RoundBox(Transform parent, string name, Color c)
        {
            var i = Box(parent, name, c);
            i.sprite = Card;
            i.type = Image.Type.Sliced;
            return i;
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
            var img = Box(parent, "Button_" + label, bg);
            img.sprite = round ? GlossyCircle : Glossy;
            img.type = round ? Image.Type.Simple : Image.Type.Sliced;
            img.rectTransform.sizeDelta = size;
            // soft drop shadow + press animation = modern flat/glossy look instead of a boxy desktop button
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.38f);
            sh.effectDistance = new Vector2(0f, -5f);
            img.gameObject.AddComponent<PressScale>();
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.disabledColor = new Color(0.6f, 0.6f, 0.6f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            var t = Txt(img.transform, label, fs, Color.white);
            Stretch(t.rectTransform);
            return b;
        }
    }

    /// <summary>Buttons shrink a little while pressed and spring back (smooth, app-like feedback).</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float target = 1f;
        public void OnPointerDown(PointerEventData e) { target = 0.93f; }
        public void OnPointerUp(PointerEventData e) { target = 1f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }
        void OnDisable() { target = 1f; transform.localScale = Vector3.one; }
        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>A quick tap does one thing, holding the button down for about half a second does another.</summary>
    public class TapOrHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action onTap, onHold;
        public float holdTime = 0.45f;
        bool down, fired;
        float t0;
        public void OnPointerDown(PointerEventData e) { down = true; fired = false; t0 = Time.unscaledTime; }
        public void OnPointerUp(PointerEventData e)
        {
            if (down && !fired && onTap != null) onTap();
            down = false;
        }
        public void OnPointerExit(PointerEventData e) { down = false; }
        void OnDisable() { down = false; }
        void Update()
        {
            if (down && !fired && Time.unscaledTime - t0 >= holdTime)
            {
                fired = true;
                if (onHold != null) onHold();
            }
        }
    }

    /// <summary>Reports where on the map a tap landed (used to drop the destination pin).</summary>
    public class MapTap : MonoBehaviour, IPointerClickHandler, IDragHandler
    {
        public System.Action<PointerEventData> onTap;
        public System.Action<Vector2> onDrag;
        public void OnDrag(PointerEventData e) { if (onDrag != null) onDrag(e.delta); }
        public void OnPointerClick(PointerEventData e) { if (onTap != null) onTap(e); }
    }

    /// <summary>Held on-screen driving button: 0 left, 1 right, 2 accelerator, 3 reverse, 4 nitro, 5 helicopter up, 6 helicopter down.</summary>
    public class DriveButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public int which;
        void Set(bool v)
        {
            switch (which)
            {
                case 0: GameInput.DriveLeft = v; break;
                case 1: GameInput.DriveRight = v; break;
                case 2: GameInput.DriveGas = v; break;
                case 3: GameInput.DriveRev = v; break;
                case 4: GameInput.DriveNitro = v; break;
                case 5: GameInput.DriveUp = v; break;
                case 7: GameInput.DriveBrake = v; break;
                case 8: GameInput.DriveSprint = v; break;
                default: GameInput.DriveDown = v; break;
            }
        }
        public void OnPointerDown(PointerEventData e) { Set(true); }
        public void OnPointerUp(PointerEventData e) { Set(false); }
        public void OnPointerExit(PointerEventData e) { Set(false); }
        void OnDisable() { Set(false); }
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
