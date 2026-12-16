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
                RRect(r.Inflate(1), Pal.Outline);
                RRect(r, Pal.WoodDark);
                RRect(r.Inflate(-2), Pal.Paper);
                Rect(r.X + 3, r.Y + 2, r.Width - 6, 1, Pal.PaperLight);
                Rect(r.X + 3, r.Bottom() - 3, r.Width - 6, 1, Pal.PaperDark);
                break;
            case Style.Dark:
                RRect(r.Inflate(1), new Color(20, 14, 30, 200));
                RRect(r, new Color(44, 34, 58, 215));
                Rect(r.X + 2, r.Y + 1, r.Width - 4, 1, new Color(255, 255, 255, 30));
                break;
            case Style.Wood:
                RRect(r.Inflate(1), Pal.Outline);
                RRect(r, Pal.Wood);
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
        if (!down) RRect(r.Move(0, 1), Pal.Shade(Pal.WoodDark, 0.8f));
        RRect(rr.Inflate(1), Pal.Outline);
        RRect(rr, face);
        Rect(rr.X + 2, rr.Y + 1, rr.Width - 4, 1, Pal.A(Color.White, 90));
        var tc = enabled ? (Pal.Lum(face) < 0.45f ? Pal.White : Pal.Ink) : Pal.InkLight;
        string text = label.Length <= 2 ? label : Text.Fit(label, (int)r.Width - 6);
        Text.Draw(text, rr.CX(), rr.Y + (rr.Height - 8) / 2 + 0, tc, 1, Align.Center);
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
            RRect(tr.Inflate(1), Pal.Outline);
            RRect(tr, on ? Pal.WoodDark : hover ? Pal.Mix(Pal.PaperDark, Color.White, 0.3f) : Pal.PaperDark);
            Text.Draw(tabs[i], tr.CX(), tr.Y + (tr.Height - 8) / 2, on ? Pal.PaperLight : Pal.Ink, 1, Align.Center);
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
        Rect(track.X, track.Y, track.Width * v, track.Height, Pal.Hex("8ab88a"));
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
        Raylib.DrawRectangleRec(r, back ?? new Color(60, 50, 70, 255));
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
        RRect(r.Inflate(1), Pal.Outline);
        RRect(r, new Color(44, 34, 58, 245));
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
        if (!down) RRect(r.Move(0, 2), Pal.Shade(Pal.WoodDark, 0.8f));
        RRect(rr.Inflate(1), Pal.Outline);
        RRect(rr, face);
        Rect(rr.X + 2, rr.Y + 1, rr.Width - 4, 1, Pal.A(Color.White, 110));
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

    public static void Dim(int a = 120) => Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(18, 12, 28, a));

    public static void Title(Rectangle panel, string title)
    {
        Text.Draw(title, panel.X + 10, panel.Y + 7, Pal.Ink, 2);
        Rect(panel.X + 8, panel.Y + 25, panel.Width - 16, 1, Pal.PaperDark);
    }

    /// <summary>Close (X) button in a panel's top-right corner.</summary>
    public static bool CloseButton(Rectangle panel)
    {
        var r = new Rectangle(panel.Right() - 17, panel.Y + 5, 12, 12);
        return Button(r, "X", true, false, Pal.Warn, "Close (Esc)");
    }
}
