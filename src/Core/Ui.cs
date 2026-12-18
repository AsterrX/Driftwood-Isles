using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public enum Style { Paper, Dark, Wood, Inset }

/// <summary>Small immediate-mode UI toolkit drawn in virtual pixels.</summary>
public static class Ui
{
    static string tooltip;
    static Vector2 tooltipPos;
    static int hoverId, lastHoverId;
    static readonly Dictionary<string, float> scroll = new();

    public static void BeginFrame()
    {
        lastHoverId = hoverId;
        hoverId = 0;
        tooltip = null;
    }

    public static void EndFrame()
    {
        if (tooltip != null) DrawTooltip(tooltip, tooltipPos);
    }

    static int Id(Rectangle r) => HashCode.Combine((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);

    static void HoverSound(Rectangle r)
    {
        int id = Id(r);
        hoverId = id;
        if (id != lastHoverId) Snd.Play("hover");
    }

    public static void Rect(Rectangle r, Color c) => Raylib.DrawRectangleRec(r, c);

    public static void Rect(float x, float y, float w, float h, Color c) =>
        Raylib.DrawRectangle((int)x, (int)y, (int)w, (int)h, c);

    /// <summary>Pixel-rounded rectangle (corners cut by 1px).</summary>
    public static void RRect(Rectangle r, Color c)
    {
        int x = (int)r.X, y = (int)r.Y, w = (int)r.Width, h = (int)r.Height;
        if (w < 3 || h < 3) { Raylib.DrawRectangle(x, y, w, h, c); return; }
        Raylib.DrawRectangle(x + 1, y, w - 2, h, c);
        Raylib.DrawRectangle(x, y + 1, 1, h - 2, c);
        Raylib.DrawRectangle(x + w - 1, y + 1, 1, h - 2, c);
    }

    /// <summary>A softer rectangle: corners cut in two steps. Panels, buttons and tiles use it.</summary>
    public static void Soft(Rectangle r, Color c)
    {
        int x = (int)r.X, y = (int)r.Y, w = (int)r.Width, h = (int)r.Height;
        if (w < 7 || h < 7) { RRect(r, c); return; }
        Raylib.DrawRectangle(x + 2, y, w - 4, 1, c); Raylib.DrawRectangle(x + 2, y + h - 1, w - 4, 1, c);
        Raylib.DrawRectangle(x + 1, y + 1, w - 2, 1, c); Raylib.DrawRectangle(x + 1, y + h - 2, w - 2, 1, c);
        Raylib.DrawRectangle(x, y + 2, w, h - 4, c);
    }

    /// <summary>Sailcloth edge stitching, a few pixels inside a panel.</summary>
    static void Stitches(Rectangle r, Color c)
    {
        int x0 = (int)r.X, y0 = (int)r.Y, x1 = (int)r.Right() - 1, y1 = (int)r.Bottom() - 1;
        for (int x = x0 + 4; x < x1 - 4; x += 6) { Raylib.DrawRectangle(x, y0, 3, 1, c); Raylib.DrawRectangle(x, y1, 3, 1, c); }
        for (int y = y0 + 4; y < y1 - 4; y += 6) { Raylib.DrawRectangle(x0, y, 1, 3, c); Raylib.DrawRectangle(x1, y, 1, 3, c); }
    }

    /// <summary>A rope lashed over a corner of the frame. sx and sy point into the panel.</summary>
    static void Lashing(int x, int y, int sx, int sy)
    {
        void Px(int dx, int dy, int w, int h, Color c) => Raylib.DrawRectangle(sx > 0 ? x + dx : x - dx - w + 1, sy > 0 ? y + dy : y - dy - h + 1, w, h, c);
        Px(-2, 3, 10, 4, Pal.Outline); Px(3, -2, 4, 10, Pal.Outline); Px(-2, -2, 9, 9, Pal.Outline);
        Px(-1, -1, 7, 7, Pal.RopeDark); Px(-1, 4, 8, 2, Pal.Rope); Px(4, -1, 2, 8, Pal.Rope);
        Px(0, 0, 2, 2, Pal.Rope); Px(2, 2, 2, 2, Pal.Rope); Px(0, 3, 1, 1, Pal.Rope); Px(3, 0, 1, 1, Pal.Rope);
    }

    /// <summary>A swallow-tailed pennant with writing on it. Returns its width.</summary>
    public static int Pennant(float fx, float fy, string text, int size = 2, Color? cloth = null)
    {
        int x = (int)fx, y = (int)fy, h = size == 1 ? 13 : 19, w = Text.Width(text, size) + (size == 1 ? 16 : 24);
        Color c = cloth ?? Pal.Hull, dark = Pal.Shade(c, 0.7f), light = Pal.Mix(c, Color.White, 0.22f);
        void Cloth(int dx, int dy, int grow, Color col)
        {
            for (int j = -grow; j < h + grow; j++)
            {
                int cut = Math.Max(0, (h / 2 - Math.Abs(j - h / 2)) / 2 + 1 - grow);
                Raylib.DrawRectangle(x - grow + dx, y + j + dy, w - cut + grow * 2, 1, col);
            }
        }
        Cloth(1, 2, 1, new Color(20, 30, 44, 60));
        Cloth(0, 0, 1, Pal.Outline);
        Cloth(0, 0, 0, c);
        Raylib.DrawRectangle(x, y, w - 1, 1, light); Raylib.DrawRectangle(x, y + h - 1, w - 1, 1, dark);
        for (int i = x + 2; i < x + w - 8; i += 5) { Raylib.DrawRectangle(i, y + 2, 2, 1, light); Raylib.DrawRectangle(i, y + h - 3, 2, 1, light); }
        // the fold where it wraps round the frame
        Raylib.DrawRectangle(x - 1, y + h, 5, 1, Pal.Outline); Raylib.DrawRectangle(x, y + h, 4, 2, dark); Raylib.DrawRectangle(x + 1, y + h + 2, 3, 1, dark);
        Text.Draw(text, x + (size == 1 ? 6 : 10), y + (size == 1 ? 3 : 2), Pal.White, size, Align.Left, dark);
        return w;
    }

    public static void Frame(Rectangle r, Color c)
    {
        int x = (int)r.X, y = (int)r.Y, w = (int)r.Width, h = (int)r.Height;
        Raylib.DrawRectangle(x + 1, y, w - 2, 1, c);
        Raylib.DrawRectangle(x + 1, y + h - 1, w - 2, 1, c);
        Raylib.DrawRectangle(x, y + 1, 1, h - 2, c);
        Raylib.DrawRectangle(x + w - 1, y + 1, 1, h - 2, c);
    }

    public static void Shadow(Rectangle r, int d = 2) =>
        RRect(new Rectangle(r.X + d, r.Y + d + 1, r.Width, r.Height), new Color(20, 14, 30, 90));

    public static Rectangle Panel(Rectangle r, Style s = Style.Paper, bool shadow = true)
    {
        if (shadow) Shadow(r);
        switch (s)
        {
            case Style.Paper:
                Soft(r.Inflate(2), Pal.Outline);
                Soft(r.Inflate(1), Pal.Hull);
                Rect(r.X + 1, r.Y - 1, r.Width - 2, 1, Pal.HullLight);
                Rect(r.X + 1, r.Bottom(), r.Width - 2, 1, Pal.HullDark);
                Soft(r.Inflate(-1), Pal.HullDark);
                Soft(r.Inflate(-2), Pal.Paper);
                Rect(r.X + 4, r.Y + 2, r.Width - 8, 1, Pal.PaperLight);
                if (r.Width > 60 && r.Height > 40) Stitches(r.Inflate(-4), Pal.Mix(Pal.Paper, Pal.PaperDark, 0.8f));
                if (r.Width > 150 && r.Height > 100)
                {
                    int x0 = (int)r.X, y0 = (int)r.Y, x1 = (int)r.Right() - 1, y1 = (int)r.Bottom() - 1;
                    Lashing(x0, y0, 1, 1); Lashing(x1, y0, -1, 1); Lashing(x0, y1, 1, -1); Lashing(x1, y1, -1, -1);
                }
                break;
            case Style.Dark:
                Soft(r.Inflate(1), new Color(14, 24, 36, 190));
                Soft(r, Pal.A(Pal.Deep, 222));
                Rect(r.X + 2, r.Y, r.Width - 4, 1, Pal.A(Pal.HullLight, 120));
                break;
            case Style.Wood:
                Soft(r.Inflate(1), Pal.Outline);
                Soft(r, Pal.Wood);
                Rect(r.X + 2, r.Y + 1, r.Width - 4, 1, Pal.Shade(Pal.Wood, 1.25f));
                Rect(r.X + 2, r.Bottom() - 2, r.Width - 4, 1, Pal.WoodDark);
                break;
            case Style.Inset:
                RRect(r, Pal.PaperDark);
                Rect(r.X + 1, r.Y, r.Width - 2, 1, Pal.Shade(Pal.PaperDark, 0.88f));
                break;
        }
        return r;
    }

    public static bool Button(Rectangle r, string label, bool enabled = true, bool selected = false,
        Color? color = null, string tip = null)
    {
        bool hover = enabled && Input.Hover(r);
        bool down = hover && Input.MouseDown;
        if (hover) HoverSound(r);
        var face = color ?? Pal.PaperLight;
        if (!enabled) face = Pal.PaperDark;
        else if (selected) face = Pal.Select;
        else if (hover) face = Pal.Mix(face, Color.White, 0.35f);
        var rr = down ? r.Move(0, 1) : r;
        if (!down) Soft(r.Inflate(1).Move(0, 1), Pal.Outline);
        Soft(rr.Inflate(1), Pal.Outline);
        Soft(rr, face);
        Rect(rr.X + 2, rr.Y, rr.Width - 4, 1, Pal.Mix(face, Color.White, 0.55f));
        Rect(rr.X + 2, rr.Bottom() - 1, rr.Width - 4, 1, Pal.Shade(face, 0.82f));
        if (rr.Width > 8) Rect(rr.X + 1, rr.Bottom() - 2, rr.Width - 2, 1, Pal.Shade(face, 0.9f));
        var tc = enabled ? (Pal.Lum(face) < 0.45f ? Pal.White : Pal.Ink) : Pal.InkLight;
        string text = label.Length <= 2 ? label : Text.Fit(label, (int)r.Width - 6);
        Text.Draw(text, rr.CX(), rr.Y + (rr.Height - 7) / 2, tc, 1, Align.Center);
        if (hover && tip != null) Tooltip(tip);
        if (enabled && Input.Clicked(r))
        {
            Snd.Play("click");
            return true;
        }
        return false;
    }

    /// <summary>Invisible clickable area with hover highlight.</summary>
    public static bool Area(Rectangle r, bool highlight = true, string tip = null)
    {
        bool hover = Input.Hover(r);
        if (hover)
        {
            HoverSound(r);
            if (highlight) Frame(r, Pal.A(Pal.InkLight, 200));
            if (tip != null) Tooltip(tip);
        }
        if (Input.Clicked(r)) { Snd.Play("click"); return true; }
        return false;
    }

    public static int Tabs(Rectangle r, string[] tabs, int sel)
    {
        float x = r.X;
        int textSum = tabs.Sum(t => Text.Width(t));
        int pad = Math.Clamp((int)((r.Width - textSum - 3 * (tabs.Length - 1)) / tabs.Length), 4, 12);
        for (int i = 0; i < tabs.Length; i++)
        {
            int w = Text.Width(tabs[i]) + pad;
            var tr = new Rectangle(x, r.Y, w, r.Height);
            bool on = i == sel;
            bool hover = Input.Hover(tr);
            if (hover) HoverSound(tr);
            Soft(tr.Inflate(1), Pal.Outline);
            Soft(tr, on ? Pal.Hull : hover ? Pal.Mix(Pal.PaperDark, Color.White, 0.3f) : Pal.PaperDark);
            Text.Draw(tabs[i], tr.CX(), tr.Y + (tr.Height - 7) / 2, on ? Pal.PaperLight : Pal.Ink, 1, Align.Center);
            if (Input.Clicked(tr) && !on) { Snd.Play("tab"); sel = i; }
            x += w + 3;
        }
        return sel;
    }

    public static float Slider(Rectangle r, float v, string label)
    {
        Text.Draw(label, r.X, r.Y, Pal.Ink);
        var track = new Rectangle(r.X + 70, r.Y + 2, r.Width - 100, 4);
        RRect(track.Inflate(1), Pal.Outline);
        Rect(track, Pal.PaperDark);
        Rect(track.X, track.Y, track.Width * v, track.Height, Pal.HullLight);
        float kx = track.X + track.Width * v;
        var knob = new Rectangle(kx - 3, r.Y - 1, 7, 10);
        var hit = new Rectangle(track.X - 4, r.Y - 3, track.Width + 8, 14);
        bool hover = Input.Hover(hit);
        RRect(knob.Inflate(1), Pal.Outline);
        RRect(knob, hover ? Pal.Select : Pal.PaperLight);
        Text.Draw($"{(int)Math.Round(v * 100)}%", r.Right(), r.Y, Pal.InkLight, 1, Align.Right);
        if (hover && Input.MouseDown)
        {
            float nv = Math.Clamp((Input.Mouse.X - track.X) / track.Width, 0, 1);
            if (Math.Abs(nv - v) > 0.001f) v = nv;
            Input.ClickConsumed = true;
        }
        if (hover && Input.Wheel != 0) v = Math.Clamp(v + Input.Wheel * 0.05f, 0, 1);
        return v;
    }

    public static bool Toggle(Rectangle r, bool v, string label, string onText = "ON", string offText = "OFF")
    {
        Text.Draw(label, r.X, r.Y + 2, Pal.Ink);
        var b = new Rectangle(r.Right() - 54, r.Y, 54, 12);
        if (Button(b, v ? onText : offText, true, v)) v = !v;
        return v;
    }

    public static void Bar(Rectangle r, float frac, Color c, Color? back = null)
    {
        Raylib.DrawRectangleRec(r.Inflate(1), Pal.Outline);
        Raylib.DrawRectangleRec(r, back ?? Pal.Deep);
        frac = Math.Clamp(frac, 0, 1);
        if (frac > 0) Raylib.DrawRectangleRec(new Rectangle(r.X, r.Y, Math.Max(1, r.Width * frac), r.Height), c);
        if (r.Height > 2) Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)(r.Width * frac), 1, Pal.A(Color.White, 60));
    }

    public static int KeyCap(string label, float x, float y)
    {
        int w = Text.Width(label) + 6;
        var r = new Rectangle(x, y, w, 11);
        RRect(r.Inflate(1), Pal.Outline);
        RRect(r, Pal.PaperLight);
        Rect(r.X + 1, r.Bottom() - 1, r.Width - 2, 1, Pal.PaperDark);
        Text.Draw(label, x + 3, y + 1, Pal.Ink);
        return w + 2;
    }

    public static void Tooltip(string text)
    {
        tooltip = text;
        tooltipPos = Input.Mouse;
    }

    static void DrawTooltip(string text, Vector2 p)
    {
        var lines = Text.Wrap(text, 160);
        int w = lines.Max(l => Text.Width(l)) + 8, h = lines.Count * Text.LineH + 5;
        float x = Math.Min(p.X + 8, Game.VW - w - 2), y = Math.Min(p.Y + 10, Game.VH - h - 2);
        var r = new Rectangle(x, y, w, h);
        Soft(r.Inflate(1), Pal.Outline);
        Soft(r, Pal.A(Pal.Deep, 248));
        for (int i = 0; i < lines.Count; i++) Text.Draw(lines[i], x + 4, y + 3 + i * Text.LineH, Pal.White);
    }

    /// <summary>Starts a clipped, wheel-scrollable region. Returns the scroll offset to subtract.</summary>
    public static float BeginScroll(string id, Rectangle r, float contentH)
    {
        scroll.TryGetValue(id, out float off);
        float max = Math.Max(0, contentH - r.Height);
        if (Input.Hover(r) && Input.Wheel != 0) off -= Input.Wheel * 20;
        off = Math.Clamp(off, 0, max);
        scroll[id] = off;
        Raylib.BeginScissorMode((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
        return off;
    }

    public static void EndScroll(string id, Rectangle r, float contentH)
    {
        Raylib.EndScissorMode();
        scroll.TryGetValue(id, out float off);
        if (contentH > r.Height)
        {
            float th = r.Height;
            float h = Math.Max(10, th * r.Height / contentH);
            float y = r.Y + (th - h) * off / (contentH - r.Height);
            Rect(r.Right() + 2, r.Y, 3, th, Pal.PaperDark);
            Rect(r.Right() + 2, y, 3, h, Pal.InkLight);
        }
    }

    public static void ResetScroll(string id) => scroll.Remove(id);

    public static void ScrollTo(string id, float v) => scroll[id] = v;

    /// <summary>Speech bubble anchored at its bottom-centre tail.</summary>
    public static void Bubble(float x, float y, string text, Color? tc = null)
    {
        int w = Math.Max(9, Text.Width(text) + 6);
        var r = new Rectangle((int)(x - w / 2), (int)(y - 15), w, 11);
        RRect(r.Inflate(1), Pal.Outline);
        RRect(r, Pal.White);
        Raylib.DrawTriangle(new Vector2(x - 3, r.Bottom()), new Vector2(x, r.Bottom() + 4), new Vector2(x + 4, r.Bottom()), Pal.Outline);
        Raylib.DrawTriangle(new Vector2(x - 2, r.Bottom() - 1), new Vector2(x, r.Bottom() + 2), new Vector2(x + 2, r.Bottom() - 1), Pal.White);
        Text.Draw(text, r.CX(), r.Y + 2, tc ?? Pal.Ink, 1, Align.Center);
    }

    /// <summary>Speech bubble with a picture in it.</summary>
    public static void IconBubble(float x, float y, string icon, float pop = 1)
    {
        if (!Art.Icons.TryGetValue(icon, out var t)) return;
        int s = (int)(9 * Math.Clamp(pop, 0.3f, 1));
        var r = new Rectangle((int)x - s, (int)y - 4 - s * 2, s * 2, s * 2);
        RRect(r.Inflate(1), Pal.Outline);
        RRect(r, Pal.White);
        Raylib.DrawRectangle((int)x - 2, (int)r.Bottom(), 5, 2, Pal.Outline); Raylib.DrawRectangle((int)x - 1, (int)r.Bottom() - 1, 3, 2, Pal.White);
        Raylib.DrawRectangle((int)x - 1, (int)r.Bottom() + 2, 3, 1, Pal.Outline); Raylib.DrawRectangle((int)x, (int)r.Bottom() + 1, 1, 1, Pal.White);
        if (pop >= 0.8f) Raylib.DrawTexture(t, (int)r.CX() - t.Width / 2, (int)r.CY() - t.Height / 2, Color.White);
    }

    /// <summary>A big square button with a picture on it.</summary>
    public static bool Tile(Rectangle r, string icon, string key = null, string tip = null, string caption = null, Color? color = null, bool enabled = true, Action<float, float> draw = null)
    {
        bool hover = enabled && Input.Hover(r), down = hover && Input.MouseDown;
        if (hover) HoverSound(r);
        var face = color ?? Pal.PaperLight;
        if (!enabled) face = Pal.PaperDark; else if (hover) face = Pal.Mix(face, Color.White, 0.4f);
        var rr = down ? r.Move(0, 1) : r;
        if (!down) Soft(r.Inflate(1).Move(0, 1), Pal.Outline);
        Soft(rr.Inflate(1), Pal.Outline);
        Soft(rr, face);
        Rect(rr.X + 2, rr.Y, rr.Width - 4, 1, Pal.Mix(face, Color.White, 0.55f));
        Rect(rr.X + 1, rr.Bottom() - 2, rr.Width - 2, 1, Pal.Shade(face, 0.9f));
        Rect(rr.X + 2, rr.Bottom() - 1, rr.Width - 4, 1, Pal.Shade(face, 0.82f));
        float cy = rr.CY() - (caption != null ? 5 : 0) - (hover ? 1 : 0);
        if (draw != null) draw(rr.CX(), cy); else Pics.Icon(icon, rr.CX(), cy, 2, enabled ? Color.White : new Color(255, 255, 255, 110));
        if (caption != null) Text.Draw(caption, rr.CX(), rr.Bottom() - 10, Pal.Ink, 1, Align.Center);
        if (key != null) Text.Draw(key, rr.X + 3, rr.Y + 2, Pal.InkLight);
        if (Input.Hover(r) && tip != null) Tooltip(tip);
        if (enabled && Input.Clicked(r)) { Snd.Play("click"); return true; }
        return false;
    }

    public static void Icon(Texture2D t, float x, float y, float scale = 1, Color? tint = null) =>
        Raylib.DrawTextureEx(t, new Vector2((int)x, (int)y), 0, scale, tint ?? Color.White);

    public static void Sprite(Texture2D t, float x, float y, int scale = 1, Color? tint = null) =>
        Raylib.DrawTexturePro(t, new Rectangle(0, 0, t.Width, t.Height),
            new Rectangle((int)x, (int)y, t.Width * scale, t.Height * scale), Vector2.Zero, 0, tint ?? Color.White);

    public static void SpriteFlip(Texture2D t, float x, float y, bool flip, int scale = 1, Color? tint = null) =>
        Raylib.DrawTexturePro(t, new Rectangle(0, 0, flip ? -t.Width : t.Width, t.Height),
            new Rectangle((int)x, (int)y, t.Width * scale, t.Height * scale), Vector2.Zero, 0, tint ?? Color.White);

    /// <summary>A rectangle in the middle of the screen.</summary>
    public static Rectangle Center(int w, int h) => new((Game.VW - w) / 2, (Game.VH - h) / 2, w, h);

    /// <summary>A "label  &lt; value &gt;" row. Returns -1, 0 or 1 for the arrow that was clicked.</summary>
    public static int Cycle(Rectangle r, string label, string value, float valueW = 120, bool enabled = true)
    {
        Text.Draw(label, r.X, r.Y + 2, enabled ? Pal.Ink : Pal.InkLight);
        float x = r.Right() - valueW;
        int dir = 0;
        if (Button(new Rectangle(x, r.Y, 14, 12), "<", enabled)) dir = -1;
        Text.Draw(value, x + valueW / 2, r.Y + 2, enabled ? Pal.Ink : Pal.InkLight, 1, Align.Center);
        if (Button(new Rectangle(r.Right() - 14, r.Y, 14, 12), ">", enabled)) dir = 1;
        return dir;
    }

    public static void Dim(int a = 120) => Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(12, 22, 36, a));

    /// <summary>"SELL FISH" becomes "Sell Fish".</summary>
    static string Titled(string s) => string.Join(' ', s.Split(' ').Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..].ToLowerInvariant()));

    public static void Title(Rectangle panel, string title)
    {
        Pennant(panel.X - 5, panel.Y + 5, Titled(title));
    }

    /// <summary>Close (X) button in a panel's top-right corner.</summary>
    public static bool CloseButton(Rectangle panel)
    {
        var r = new Rectangle(panel.Right() - 17, panel.Y + 5, 12, 12);
        return Button(r, "×", true, false, Pal.Warn, "Close (Esc)");
    }
}
