using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMasterModMenu
{
    // Forge palette to sit beside the game's own UI: dark wood panels, parchment buttons with
    // brown ink, the gold used for coins and highlights, and the game's own font when it can be found.
    class Theme
    {
        public readonly float Scale;

        static readonly Color Panel = Hex("2B2019", 0.97f);
        static readonly Color PanelEdge = Hex("15100C");
        static readonly Color Header = Hex("3A2B20");
        static readonly Color Inset = Hex("1E1610");
        static readonly Color InsetEdge = Hex("5C4532");
        static readonly Color Parchment = Hex("E9D5A8");
        static readonly Color ParchHover = Hex("F4E4BE");
        static readonly Color ParchEdge = Hex("A9864F");
        static readonly Color Ink = Hex("4A3020");
        static readonly Color Gold = Hex("E3A83A");
        static readonly Color GoldHover = Hex("F0BC55");
        static readonly Color Ember = Hex("C2562F");
        static readonly Color RedInk = Hex("9C3A22");
        static readonly Color Text = Hex("F4E7CB");
        static readonly Color Muted = Hex("B8A07D");
        static readonly Color TabFill = Hex("3F3025");
        static readonly Color TabHover = Hex("4D3B2D");

        public GUIStyle Window, Title, Hint, Card, StatLabel, StatValue, StatValueNeg, Tab, TabOn, Close,
            Button, ButtonNeg, Primary, Field, Body, Note, Status, CheckLabel, HeadingText;

        public static string FontName = "";
        readonly Texture2D _white;
        readonly List<Texture2D> _keep = new List<Texture2D>();

        public Theme(float scale)
        {
            Scale = scale;
            Font f = FindGameFont();
            FontName = f != null ? f.name : "(default)";

            _white = Tex(1, 1, Color.white, Color.white, 0);

            Window = new GUIStyle
            {
                normal = { background = Tex(16, 16, Panel, PanelEdge, 2), textColor = Text },
                onNormal = { background = Tex(16, 16, Panel, PanelEdge, 2), textColor = Text },
                border = new RectOffset(3, 3, 3, 3),
            };

            Title = Txt(f, 22, Gold, TextAnchor.MiddleLeft, true);
            Hint = Txt(f, 12, Muted, TextAnchor.MiddleLeft);
            HeadingText = Txt(f, 14, Gold, TextAnchor.MiddleLeft, true);

            Card = new GUIStyle { normal = { background = Tex(16, 16, Inset, InsetEdge, 1) }, border = new RectOffset(2, 2, 2, 2) };
            StatLabel = Txt(f, 11, Muted, TextAnchor.MiddleCenter);
            StatValue = Txt(f, 19, Text, TextAnchor.MiddleCenter, true);
            StatValueNeg = new GUIStyle(StatValue) { normal = { textColor = Hex("E58A6A") } };

            Tab = Btn(f, 12, TabFill, TabHover, InsetEdge, Muted, Text, true);
            TabOn = Btn(f, 12, Gold, Gold, Hex("9A6B1C"), Ink, Ink, true);
            Button = Btn(f, 15, Parchment, ParchHover, ParchEdge, Ink, Ink, false);
            ButtonNeg = Btn(f, 15, Parchment, ParchHover, ParchEdge, RedInk, RedInk, false);
            Primary = Btn(f, 14, Gold, GoldHover, Hex("9A6B1C"), Ink, Ink, true);
            Close = Btn(f, 18, Ember, Hex("D66B42"), Hex("7A2E16"), Text, Text, true);
            Close.padding = Pad(0, 0, 0, 2);

            Field = new GUIStyle
            {
                font = f,
                fontSize = Px(16),
                alignment = TextAnchor.MiddleLeft,
                normal = { background = Tex(16, 16, Inset, InsetEdge, 1), textColor = Text },
                focused = { background = Tex(16, 16, Inset, Gold, 1), textColor = Text },
                hover = { background = Tex(16, 16, Inset, Muted, 1), textColor = Text },
                border = new RectOffset(2, 2, 2, 2),
                padding = Pad(10, 10, 4, 4),
                clipping = TextClipping.Clip,
            };

            Body = Txt(f, 15, Text, TextAnchor.UpperLeft); Body.wordWrap = true;
            Note = Txt(f, 13, Muted, TextAnchor.UpperLeft); Note.wordWrap = true;
            Status = Txt(f, 15, Hex("F2C766"), TextAnchor.MiddleCenter, true);
            CheckLabel = Txt(f, 15, Text, TextAnchor.MiddleLeft);
        }

        int Px(float v) => Mathf.RoundToInt(v * Scale);
        RectOffset Pad(float l, float r, float t, float b) => new RectOffset(Px(l), Px(r), Px(t), Px(b));

        GUIStyle Txt(Font f, float size, Color c, TextAnchor a, bool bold = false)
        {
            return new GUIStyle
            {
                font = f,
                fontSize = Px(size),
                alignment = a,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                normal = { textColor = c },
                margin = Pad(0, 0, 2, 2),
                richText = false,
            };
        }

        GUIStyle Btn(Font f, float size, Color fill, Color hover, Color edge, Color text, Color hoverText, bool bold)
        {
            return new GUIStyle
            {
                font = f,
                fontSize = Px(size),
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = Tex(16, 16, fill, edge, 2), textColor = text },
                hover = { background = Tex(16, 16, hover, edge, 2), textColor = hoverText },
                active = { background = Tex(16, 16, Gold, Hex("9A6B1C"), 2), textColor = Ink },
                focused = { background = Tex(16, 16, fill, edge, 2), textColor = text },
                border = new RectOffset(3, 3, 3, 3),
                padding = Pad(8, 8, 4, 4),
                margin = Pad(0, 0, 0, 0),
                clipping = TextClipping.Clip,
            };
        }

        public void HeaderBand(Rect r)
        {
            Fill(r, Header);
            Fill(new Rect(r.x, r.yMax - Px(3), r.width, Px(3)), Gold * new Color(1, 1, 1, 0.55f));
        }

        // Gold tile with a dark anvil and a hammer above it.
        public void Badge(Rect r)
        {
            Fill(r, Gold);
            Fill(new Rect(r.x, r.yMax - Px(3), r.width, Px(3)), Hex("9A6B1C"));
            Color k = Hex("2B2019");
            // anvil
            Fill(new Rect(r.x + Px(7), r.y + Px(24), r.width - Px(14), Px(6)), k);      // face
            Fill(new Rect(r.x + Px(4), r.y + Px(25), Px(4), Px(3)), k);                  // horn
            Fill(new Rect(r.x + Px(17), r.y + Px(30), r.width - Px(32), Px(6)), k);      // waist
            Fill(new Rect(r.x + Px(12), r.y + Px(36), r.width - Px(22), Px(4)), k);      // foot
            // hammer
            Fill(new Rect(r.x + Px(21), r.y + Px(7), Px(14), Px(7)), k);                 // head
            Fill(new Rect(r.x + Px(26), r.y + Px(14), Px(3), Px(8)), Hex("6B4A2E"));     // handle
            // spark
            Fill(new Rect(r.x + Px(12), r.y + Px(14), Px(3), Px(3)), Hex("FFF1C4"));
            Fill(new Rect(r.x + Px(9), r.y + Px(19), Px(2), Px(2)), Hex("FFF1C4"));
        }

        public void Heading(Rect r, string text)
        {
            float bar = Px(4);
            Fill(new Rect(r.x, r.y + Px(4), bar, r.height - Px(8)), Ember);
            var content = new GUIContent(text);
            float w = HeadingText.CalcSize(content).x;
            GUI.Label(new Rect(r.x + bar + Px(8), r.y, w + Px(4), r.height), content, HeadingText);
            float lx = r.x + bar + Px(16) + w;
            if (r.xMax > lx) Fill(new Rect(lx, Mathf.Round(r.y + r.height / 2f), r.xMax - lx, Mathf.Max(1, Px(1))), InsetEdge);
        }

        public void Box(Rect r, bool on)
        {
            Fill(r, on ? Gold : InsetEdge);
            Fill(new Rect(r.x + Px(2), r.y + Px(2), r.width - Px(4), r.height - Px(4)), Inset);
            if (on) Fill(new Rect(r.x + Px(5), r.y + Px(5), r.width - Px(10), r.height - Px(10)), Gold);
        }

        void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        Texture2D Tex(int w, int h, Color fill, Color edge, int edgePx)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = (x < edgePx || y < edgePx || x >= w - edgePx || y >= h - edgePx) ? edge : fill;
            t.SetPixels(px);
            t.Apply();
            _keep.Add(t);
            return t;
        }

        // Prefer the font behind the game's own TextMeshPro UI; fall back to Unity's default.
        public static string[] Preferred = { "Lora-SemiBold" };
        static Font FindGameFont()
        {
            var all = Resources.FindObjectsOfTypeAll<Font>();
            foreach (var n in Preferred)
                foreach (var f in all)
                    if (f != null && f.name == n) return f;
            return null;
        }

        static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = a;
            return c;
        }
    }
}
