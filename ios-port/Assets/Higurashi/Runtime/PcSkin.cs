using System;
using System.Collections.Generic;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    // Owned by one runtime. No Unity objects are created until the first OnGUI.
    internal sealed class PcSkin : IDisposable
    {
        internal enum Icon { Save, Settings, Hide, Home, Help, Close }

        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly Dictionary<Icon, Texture2D> _icons = new Dictionary<Icon, Texture2D>();
        internal readonly Texture2D White, Transparent, Button, Hover, Pressed;
        internal readonly Texture2D Panel, Header, FragmentHeader, Slot, EmptySlot, Track, Fill, Thumb;

        internal readonly Texture2D TitleHighlight, CenterTitleHighlight, GuideLine, GuideDiamond, OptionRow;

        // Early titles only. The menu veil and the softer shadow behind each
        // caption use distinct falloffs so the scenery remains visible between rows.
        private Texture2D _earlyTitleShade, _earlyTitleShadow, _earlyTitleHighlight;
        internal Texture2D EarlyTitleShade => _earlyTitleShade ?? (_earlyTitleShade =
            Paint(257, 193, (x, y) =>
            {
                var dx = (x - 128f) / 128f;
                var dy = (y - 96f) / 96f;
                var radius = Mathf.Sqrt(dx * dx + dy * dy / 1.44f);
                var falloff = radius < .38f ? Mathf.Lerp(1f, .97f, radius / .38f)
                    : radius < .61f ? Mathf.Lerp(.97f, .68f, (radius - .38f) / .23f)
                    : radius < .81f ? Mathf.Lerp(.68f, .24f, (radius - .61f) / .20f)
                    : Mathf.Lerp(.24f, 0f, (radius - .81f) / .19f);
                return Rgb(0x100502, .42f * falloff * Mathf.Clamp01((1f - Mathf.Abs(dy)) / .32f));
            }));

        internal Texture2D EarlyTitleShadow => _earlyTitleShadow ?? (_earlyTitleShadow =
            Paint(129, 41, (x, y) =>
            {
                var dx = Mathf.Max(0f, Mathf.Abs(x - 64f) - 32f) / 32f;
                var dy = (y - 20f) / 20f;
                var fade = Mathf.Clamp01(1f - dx * dx - dy * dy);
                return Rgb(0x0c0301, .38f * fade * fade);
            }));

        internal Texture2D EarlyTitleHighlight => _earlyTitleHighlight ?? (_earlyTitleHighlight =
            Paint(257, 1, (x, y) =>
            {
                var t = Mathf.Min(x, 256 - x) / 256f;
                return t < .36f
                    ? Color.Lerp(Rgb(0xd90000, 0f), Rgb(0xeb0000, .93f), t / .36f)
                    : Color.Lerp(Rgb(0xeb0000, .93f), Rgb(0xed0000), (t - .36f) / .14f);
            }));

        // Generated on the first visit to EP08's fragment browser only.
        private Texture2D _fragmentButton, _fragmentGlow, _fragmentPrevious, _fragmentNext;
        internal Texture2D FragmentButton => _fragmentButton ?? (_fragmentButton =
            Rounded(128, 48, 14, 2, Rgb(0xcbbada), t => Rgb(0x211230, .94f)));
        internal Texture2D FragmentGlow => _fragmentGlow ?? (_fragmentGlow =
            Rounded(128, 48, 14, 2, Rgb(0xffeeff),
                t => Color.Lerp(Rgb(0x934fc1), Rgb(0x3c2154), Mathf.Abs(t * 2f - 1f))));
        internal Texture2D FragmentPrevious => _fragmentPrevious ?? (_fragmentPrevious = Arrow(-1));
        internal Texture2D FragmentNext => _fragmentNext ?? (_fragmentNext = Arrow(1));

        private Texture2D Arrow(int direction)
        {
            return Paint(78, 84, (x, y) =>
            {
                var dy = Mathf.Abs(y - 41.5f);
                var edge = Mathf.Abs((x - 38.5f) * direction + dy * .83f - 12f);
                var alpha = Mathf.Clamp01(31f - dy);
                return edge < 5f ? Rgb(0xf9eaff, alpha) : Rgb(0xad68e5, alpha * Mathf.Clamp01((13f - edge) / 10f));
            });
        }

        internal readonly Texture2D ContentShade, DecisionPanel, Choice, ChoiceHover;
        internal readonly Texture2D Ribbon, RibbonHover, Chapter;

        internal readonly Texture2D ImportFill, ScrollThumb;
        internal readonly Texture2D Hud, HudActive, LatestSlot, Notice, NoticeError;

        public PcSkin()
        {
            ImportFill = Gradient(Rgb(0x84080e), Rgb(0xc7161a), Rgb(0xff7666), .70f);
            ScrollThumb = Paint(32, 96, (x, y) =>
            {
                if (x < 10 || x > 21) return Color.clear;
                if (x == 10 || x == 21 || y == 0 || y == 95) return Rgb(0xffc9bb);
                return Color.Lerp(Rgb(0xffaea6), Rgb(0xb33539), y / 95f);
            });
            ContentShade = Paint(1, 128, (x, y) => Color.Lerp(Rgb(0x050206, .63f),
                Rgb(0x050307, .92f), Mathf.InverseLerp(56f, 127f, y)));
            DecisionPanel = Gradient(Rgb(0x250808), Rgb(0x0e0606), Rgb(0x080606), .55f);
            Choice = ChoiceStrip(Rgb(0xad0408, .88f));
            ChoiceHover = ChoiceStrip(Rgb(0xf41419));
            Ribbon = Gradient(Rgb(0xb40008, .93f), Rgb(0x660305, .6f), Rgb(0x660305, 0f), .50f);
            RibbonHover = Gradient(Rgb(0xfb0707), Rgb(0xce0505, .75f), Rgb(0xce0505, 0f), .60f);
            Chapter = Gradient(Rgb(0x7f0c11, .76f), Rgb(0x431010, .8f), Rgb(0x100809, .86f), .45f);
            White = Paint(1, 1, (x, y) => Color.white);
            Transparent = Paint(1, 1, (x, y) => Color.clear);
            OptionRow = Gradient(Rgb(0xbc0707), Rgb(0x4b1212), Rgb(0x4b1212, 0f), .48f);
            CenterTitleHighlight = Gradient(Rgb(0xed0000, 0), Rgb(0xed0000), Rgb(0xed0000, 0), .5f);
            TitleHighlight = Gradient(Rgb(0xed0000, 0), Rgb(0xed0000), Rgb(0xed0000), .7f);
            GuideLine = Gradient(Rgb(0xad7171, 0), Rgb(0xad7171, .37f), Rgb(0xad7171, 0), .5f);
            GuideDiamond = Paint(16, 16, (x, y) =>
                Rgb(0xd74a42, Mathf.Clamp01(8.5f - Mathf.Abs(x - 7.5f) - Mathf.Abs(y - 7.5f))));
            Button = ButtonFace(Rgb(0x200709));
            Hover = ButtonFace(Rgb(0xee0000));
            Pressed = Rounded(128, 48, 14, 2, Rgb(0xeeeeee), t => Rgb(0xed3535));
            Panel = Gradient(Rgb(0x080808, .86f), Rgb(0x171010, .82f), Rgb(0x9c0000, .80f), .4f);
            Hud = Rounded(128, 48, 9, 1, Rgb(0xffffff, .48f), t => Rgb(0x090609, .57f));
            HudActive = Rounded(128, 48, 9, 1, Rgb(0xffc4b6, .82f),
                t => Color.Lerp(Rgb(0x960a11, .86f), Rgb(0x41070b, .78f), t));
            Header = Gradient(Rgb(0xfa0000), Rgb(0x700909, .82f), Rgb(0x210506, 0f), .51f);
            FragmentHeader = Gradient(Rgb(0x75479c), Rgb(0x392852, .86f), Rgb(0x100a20, 0f), .51f);
            Notice = Gradient(Rgb(0x210506, 0f), Rgb(0x430609, .87f), Rgb(0x87090c), .32f);
            NoticeError = Gradient(Rgb(0x210506, 0f), Rgb(0x86080a, .94f), Rgb(0xeb0909), .32f);
            LatestSlot = Gradient(Rgb(0x961316, .9f), Rgb(0x371115, .84f), Rgb(0x12080a, .79f), .48f);
            Slot = Gradient(Rgb(0x681317, .80f), Rgb(0x241214, .82f), Rgb(0x090809, .77f), .48f);
            EmptySlot = Paint(1, 1, (x, y) => Rgb(0x1b171a, .95f));
            Track = Paint(1, 10, (x, y) => y == 0 || y == 9 ? Rgb(0xcccccc) : Rgb(0x080808));
            Fill = Paint(1, 10, (x, y) => y == 0 || y == 9 ? Rgb(0xff9999) : Rgb(0xce1616));
            Thumb = Rounded(24, 28, 5, 2, Rgb(0xee1111), t => Rgb(0xeeeeee));
        }

        private static Color Rgb(int value, float alpha = 1f)
        {
            return new Color((value >> 16) / 255f, ((value >> 8) & 255) / 255f,
                (value & 255) / 255f, alpha);
        }

        private Texture2D Paint(int width, int height, Func<int, int, Color> sample)
        {
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                pixels[(height - y - 1) * width + x] = sample(x, y);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            _textures.Add(texture);
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private Texture2D Gradient(Color left, Color middle, Color right, float stop)
        {
            return Paint(256, 1, (x, y) =>
            {
                var t = x / 255f;
                return t < stop ? Color.Lerp(left, middle, t / stop)
                    : Color.Lerp(middle, right, (t - stop) / (1f - stop));
            });
        }

        private Texture2D ChoiceStrip(Color center)
        {
            return Paint(256, 1, (x, y) =>
            {
                var t = Mathf.Min(x, 255 - x) / 255f;
                var edge = Rgb(0x4d0204, .76f);
                return t < .13f ? Color.Lerp(Rgb(0x4d0204, 0f), edge, t / .13f)
                    : Color.Lerp(edge, center, (t - .13f) / .37f);
            });
        }

        private Texture2D ButtonFace(Color center)
        {
            return Rounded(128, 48, 14, 2, Rgb(0xeeeeee),
                t => Color.Lerp(center, Rgb(0x020202), Mathf.Abs(2f * t - 1f)));
        }

        // Distance from the rounded edge, with a one-pixel antialiased transition.
        private Texture2D Rounded(int width, int height, int radius, int border,
            Color outline, Func<float, Color> fill)
        {
            return Paint(width, height, (x, y) =>
            {
                var dx = radius - Mathf.Min(x, width - 1 - x) - .5f;
                var dy = radius - Mathf.Min(y, height - 1 - y) - .5f;
                var distance = radius - (dx > 0 && dy > 0
                    ? Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Max(dx, dy));
                var color = Color.Lerp(outline, fill(x / (width - 1f)), distance - border + .5f);
                color.a *= Mathf.Clamp01(distance + .5f);
                return color;
            });
        }

        internal Texture2D GetIcon(Icon icon)
        {
            if (!_icons.TryGetValue(icon, out var texture))
            {
                texture = Paint(48, 48, (x, y) => IconPixel(icon, x, y));
                _icons.Add(icon, texture);
            }
            return texture;
        }

        // Top-left origin, independent of fonts and the availability of symbol glyphs.
        private static Color IconPixel(Icon icon, int x, int y)
        {
            var dx = x - 23.5f;
            var dy = y - 23.5f;
            var ax = Mathf.Abs(dx);
            var ay = Mathf.Abs(dy);
            var r = dx * dx + dy * dy;
            bool ink;
            switch (icon)
            {
                case Icon.Save:
                    if (ax > 20 || ay > 20 || x - y > 31) return Color.clear;
                    if (y < 19 && x >= 11 && x <= 34)
                        return x >= 26 && x <= 30 && y < 16 ? Color.black : Rgb(0xaeb4bb);
                    if (y >= 24 && y <= 41 && x >= 9 && x <= 38)
                        return x >= 13 && x <= 34 && (y == 30 || y == 35) ? Rgb(0x998888) : Color.white;
                    if (ax > 18 || ay > 18 || x - y > 28) return Color.white;
                    return Rgb(0x993038);
                case Icon.Settings:
                    var knob = dy < -7 ? -7 : dy > 7 ? -4 : 8;
                    var row = dy < -7 ? -13 : dy > 7 ? 13 : 0;
                    ink = (ax < 20 && Mathf.Abs(dy - row) < 2) ||
                        (Mathf.Abs(dx - knob) < 4 && Mathf.Abs(dy - row) < 5);
                    break;
                case Icon.Hide:
                    var eye = ax * ax + 2.6f * ay * ay;
                    ink = (eye < 400 && eye > 220 || r < 36) && Mathf.Abs(dx + dy) > 6
                        || Mathf.Abs(dx + dy) < 3 && ax < 18;
                    break;
                case Icon.Home:
                    ink = Mathf.Abs(ax - dy - 17) < 3 && ax < 22 ||
                        ay < 18 && dy > 1 && ax < 16 && (ax > 11 || dy > 13 && ax > 5);
                    break;
                case Icon.Help:
                    var arc = dx * dx + (dy + 7) * (dy + 7);
                    ink = r > 310 && r < 440 || arc > 16 && arc < 72 && (dy < -7 || dx > 0)
                        || ax < 2.5f && (dy > -2 && dy < 5 || dy > 8 && dy < 13);
                    break;
                case Icon.Close:
                    ink = Mathf.Abs(ax - ay) < 4 && ax + ay < 33;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(icon));
            }
            return ink ? Color.white : Color.clear;
        }

        public void Dispose()
        {
            foreach (var texture in _textures)
                UnityEngine.Object.Destroy(texture);
            _textures.Clear();
            _icons.Clear();
        }
    }
}
