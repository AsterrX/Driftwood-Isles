using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Draws the world into render textures: scene, lighting and final composite.</summary>
public static unsafe class Render
{
    public static RenderTexture2D Scene, LightRT, Final;
    static Shader water, post;
    static int wTime, wMap, wType, wNight, wField;
    static int pLight, pAmb, pVig, pTime, pFog, pRes, pCam, pWarm;
    static Texture2D clouds, fogTex;
    static readonly List<Vector3> rain = new();
    static bool shadersOk;

    const string WaterFs = @"#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
uniform sampler2D texture0;
uniform sampler2D typeTex;
uniform sampler2D fieldTex;
uniform float time;
uniform vec2 mapPx;
uniform float night;
out vec4 finalColor;
float hash(vec2 p){ return fract(sin(dot(p, vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p); vec2 f=fract(p); f=f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y); }
void main(){
  vec2 world = floor(fragTexCoord * mapPx) + 0.5;
  vec2 uv = world / mapPx;
  float type = floor(texture(typeTex, uv).r * 255.0 / 32.0 + 0.5);
  if (type < 0.5) { finalColor = vec4(0.0); return; }
  vec4 fv = texture(fieldTex, uv);
  float field = fv.r;
  if (field >= 0.5 || fv.g > 0.5) { finalColor = vec4(0.0); return; }
  float d = texture(texture0, uv).r * 40.0;
  if (type == 5.0) {
    float n = noise(world*0.07 + vec2(time*0.25, time*0.18));
    float n2 = noise(world*0.19 - vec2(time*0.4, time*0.1));
    float glow = smoothstep(0.55, 0.9, n*0.65 + n2*0.45);
    vec4 c = vec4(1.0, 0.86, 0.45, glow*0.7);
    float crust = smoothstep(0.62, 0.7, noise(world*0.11 + vec2(time*0.05, 0.0)));
    c = mix(c, vec4(0.35, 0.12, 0.08, 0.55), crust*0.7);
    if (field > 0.38) c = mix(c, vec4(1.0, 0.8, 0.35, 0.85), 0.7);
    finalColor = c; return;
  }
  // soft large-scale shimmer
  float big = noise(world*0.016 + vec2(time*0.035, time*0.02)) - 0.5;
  vec4 c = big > 0.0 ? vec4(1.0, 1.0, 1.0, big*0.09) : vec4(0.02, 0.06, 0.18, -big*0.09);
  // pixel-art wave glints: short dashes on a jittered grid that fade in, drift and fade out
  vec2 cs = vec2(30.0, 13.0);
  float rowOff = hash(vec2(3.0, floor(world.y / cs.y))) * cs.x;
  vec2 gp = world + vec2(rowOff, 0.0);
  vec2 cid = floor(gp / cs);
  vec2 lp = floor(gp - cid * cs);
  float h1 = hash(cid), h2 = hash(cid + 17.3), h3 = hash(cid + 41.7);
  float ph = fract(time * (0.16 + h2 * 0.1) + h1 * 7.0);
  float life = smoothstep(0.0, 0.2, ph) * (1.0 - smoothstep(0.5, 0.75, ph));
  float len = 3.0 + floor(h2 * 4.0);
  float sx = floor(h1 * (cs.x - len - 5.0)) + floor(ph * 5.0);
  float sy = floor(h3 * (cs.y - 3.0)) + 1.0;
  float glint = 0.0;
  if (lp.y == sy && lp.x >= sx && lp.x < sx + len) glint = 1.0;
  else if (lp.y == sy + 1.0 && lp.x >= sx + 1.0 && lp.x < sx + len - 1.0) glint = 0.4;
  float depthFade = type == 1.0 ? clamp(1.15 - d / 16.0, 0.4, 1.0) : 0.75;
  if (type == 4.0) depthFade = 0.3;
  if (type == 7.0) depthFade = 0.25;
  float ga = glint * life * 0.45 * depthFade;
  if (ga > c.a) c = vec4(1.0, 1.0, 1.0, ga);
  // foam hugging the smooth shoreline: a soft band that breathes in and out
  float fw = 0.13 + 0.06 * sin(time * 1.5 + world.x * 0.045 + world.y * 0.035);
  if (field > 0.5 - fw) c = vec4(0.97, 1.0, 1.0, type == 4.0 ? 0.3 : 0.75);
  else if (field > 0.5 - fw - 0.07 && type != 4.0) c = vec4(0.97, 1.0, 1.0, max(c.a, 0.28));
  float ring = 1.0 + fract(time*0.22 + hash(floor(world/40.0))*0.5) * 0.9;
  if (abs(d - ring) < 0.045 && type != 4.0) { c = vec4(1.0,1.0,1.0, max(c.a, 0.35*(1.0-(ring-1.0)/0.9))); }
  vec2 cell = floor(world/6.0);
  float sp = hash(cell + floor(time*0.8 + hash(cell)*9.0)*13.1);
  if (sp > 0.994 && mod(world.x, 6.0) < 1.0 && mod(world.y, 6.0) < 1.0 && type != 4.0) c = vec4(1.0,1.0,1.0, 0.9);
  if (type == 6.0) {
    float s = hash(floor(world/2.0) + 3.0);
    if (s > 0.982) c = vec4(1.0, 0.95, 0.7, 0.45 + 0.45*sin(time*3.0 + s*60.0));
  }
  if (type == 7.0) {
    float sw = noise(world*0.02 + vec2(time*0.06, -time*0.04));
    c = mix(c, vec4(0.0, 0.0, 0.05, 1.0), smoothstep(0.45, 0.75, sw)*0.35);
    c.a = max(c.a, smoothstep(0.45, 0.75, sw)*0.35);
  }
  finalColor = c;
}";

    const string PostFs = @"#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
uniform sampler2D texture0;
uniform sampler2D lightTex;
uniform vec3 amb;
uniform float vignette;
uniform float time;
uniform float fog;
uniform vec2 res;
uniform vec2 cam;
uniform float warm;
out vec4 finalColor;
float hash(vec2 p){ return fract(sin(dot(p, vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p); vec2 f=fract(p); f=f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y); }
void main(){
  vec3 s = texture(texture0, fragTexCoord).rgb;
  vec3 L = texture(lightTex, fragTexCoord).rgb;
  vec3 lit = max(L - amb, 0.0);
  vec3 col = s * L + s * lit * 0.35 + lit * 0.05;
  // soft glow: sample the light map around
  vec2 px = 1.0 / res;
  vec3 g = vec3(0.0);
  for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) g += max(texture(lightTex, fragTexCoord + vec2(i, j) * px * 3.0).rgb - amb, 0.0);
  col += g / 25.0 * 0.08;
  // colour grading
  float lum = dot(col, vec3(0.3, 0.59, 0.11));
  col = mix(col, col * vec3(1.06, 1.0, 0.92), warm);
  col += vec3(0.0, 0.01, 0.03) * (1.0 - lum) * (1.0 - warm);
  if (fog > 0.0) {
    vec2 w = vec2(fragTexCoord.x, 1.0 - fragTexCoord.y) * res + cam;
    float n = noise(w * 0.012 + vec2(time * 0.03, 0.0)) * 0.6 + noise(w * 0.03 - vec2(time * 0.05, time*0.01)) * 0.4;
    col = mix(col, vec3(0.86, 0.88, 0.92) * max(amb, vec3(0.35)), fog * (0.35 + 0.45 * n));
  }
  vec2 p = fragTexCoord - 0.5;
  col *= 1.0 - dot(p, p) * vignette;
  finalColor = vec4(col, 1.0);
}";

    /// <summary>(Re)creates the render textures at the current view size.</summary>
    public static void Resize()
    {
        foreach (var rt in new[] { Scene, LightRT, Final }) if (rt.Id != 0) Raylib.UnloadRenderTexture(rt);
        Scene = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        LightRT = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        Final = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        Raylib.SetTextureFilter(LightRT.Texture, TextureFilter.Bilinear);
        rain.Clear();
        int drops = Game.VW * Game.VH / 1000;
        for (int i = 0; i < drops; i++) rain.Add(new Vector3(Util.Rand(0, Game.VW), Util.Rand(0, Game.VH), Util.Rand(0.7f, 1.3f)));
    }

    public static void Init()
    {
        water = Raylib.LoadShaderFromMemory(null, WaterFs);
        post = Raylib.LoadShaderFromMemory(null, PostFs);
        shadersOk = water.Id > 0 && post.Id > 0 && Raylib.IsShaderValid(water) && Raylib.IsShaderValid(post);
        wTime = Raylib.GetShaderLocation(water, "time");
        wMap = Raylib.GetShaderLocation(water, "mapPx");
        wType = Raylib.GetShaderLocation(water, "typeTex");
        wNight = Raylib.GetShaderLocation(water, "night");
        wField = Raylib.GetShaderLocation(water, "fieldTex");
        pLight = Raylib.GetShaderLocation(post, "lightTex");
        pAmb = Raylib.GetShaderLocation(post, "amb");
        pVig = Raylib.GetShaderLocation(post, "vignette");
        pTime = Raylib.GetShaderLocation(post, "time");
        pFog = Raylib.GetShaderLocation(post, "fog");
        pRes = Raylib.GetShaderLocation(post, "res");
        pCam = Raylib.GetShaderLocation(post, "cam");
        pWarm = Raylib.GetShaderLocation(post, "warm");
        // cloud shadows
        var c = new Canvas(256, 192);
        var r = new Random(3);
        for (int i = 0; i < 7; i++)
        {
            float cx = r.Next(20, 236), cy = r.Next(20, 172), rx = r.Next(24, 50), ry = r.Next(14, 26);
            for (int y = 0; y < 192; y++)
                for (int x = 0; x < 256; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d < 1) c.Blend(x, y, new Color(20, 30, 50, (int)((1 - d) * 40)));
                }
        }
        clouds = c.ToTexture();
        Raylib.SetTextureFilter(clouds, TextureFilter.Bilinear);
        Raylib.SetTextureWrap(clouds, TextureWrap.Repeat);
        var f = new Canvas(128, 72);
        for (int i = 0; i < 18; i++)
        {
            float cx = r.Next(0, 128), cy = r.Next(0, 72), rx = r.Next(12, 30), ry = r.Next(6, 12);
            for (int y = 0; y < 72; y++)
                for (int x = 0; x < 128; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d < 1) f.Blend(x, y, new Color(230, 234, 240, (int)((1 - d) * 50)));
                }
        }
        fogTex = f.ToTexture();
        Raylib.SetTextureFilter(fogTex, TextureFilter.Bilinear);
        Raylib.SetTextureWrap(fogTex, TextureWrap.Repeat);
    }

    static readonly (float h, Color c)[] AmbientKeys =
    {
        (0, Pal.Rgb(60, 68, 132)), (4.5f, Pal.Rgb(66, 74, 140)), (6.0f, Pal.Rgb(190, 150, 170)), (7.3f, Pal.Rgb(255, 228, 205)),
        (9, Pal.Rgb(255, 255, 255)), (17, Pal.Rgb(255, 250, 240)), (18.7f, Pal.Rgb(255, 190, 150)), (20.0f, Pal.Rgb(130, 112, 170)),
        (21.5f, Pal.Rgb(70, 78, 145)), (24, Pal.Rgb(60, 68, 132)),
    };

    public static Color Ambient(Session s)
    {
        if (s.InCave) return s.W.CaveAt(s.Pl.X, s.Pl.Y)?.Id switch { "cave_frost" => Pal.Rgb(86, 104, 168), "cave_ember" => Pal.Rgb(112, 70, 78), _ => Pal.Rgb(70, 84, 112) };
        float h = s.P.Clock;
        Color a = AmbientKeys[0].c;
        for (int i = 0; i < AmbientKeys.Length - 1; i++)
            if (h >= AmbientKeys[i].h && h <= AmbientKeys[i + 1].h)
            {
                a = Pal.Mix(AmbientKeys[i].c, AmbientKeys[i + 1].c, (h - AmbientKeys[i].h) / (AmbientKeys[i + 1].h - AmbientKeys[i].h));
                break;
            }
        float k = s.P.Weather switch { "rain" => 0.8f, "cloudy" => 0.93f, "fog" => 0.9f, "starfall" => 1.05f, _ => 1f };
        a = Pal.Rgb((int)(a.R * k), (int)(a.G * k), (int)(a.B * (s.P.Weather == "rain" ? 0.9f : k)));
        if (s.Region == "starfall" && s.IsNight) a = Pal.Mix(a, Pal.Rgb(110, 100, 180), 0.25f);
        return a;
    }

    // ------------------------------------------------------------------ world
    public static void DrawScene(Session s, bool fancy)
    {
        float shake = s.Shake > 0 && Game.Settings.ScreenShake ? s.Shake * 6 : 0;
        int cx = (int)MathF.Floor(s.CamX + Util.Rand(-shake, shake)), cy = (int)MathF.Floor(s.CamY + Util.Rand(-shake, shake));
        float t = s.Time;
        var W = s.W;
        Raylib.BeginTextureMode(Scene);
        Raylib.ClearBackground(Pal.Hex("1f477c"));
        Raylib.DrawTextureRec(W.Ground, new Rectangle(cx, cy, Game.VW, Game.VH), Vector2.Zero, Color.White);
        if (fancy && shadersOk)
        {
            Raylib.BeginShaderMode(water);
            float tt = t;
            var mp = new Vector2(World.W * 16, World.H * 16);
            float night = s.IsNight ? 1 : 0;
            Raylib.SetShaderValue(water, wTime, &tt, ShaderUniformDataType.Float);
            Raylib.SetShaderValue(water, wMap, &mp, ShaderUniformDataType.Vec2);
            Raylib.SetShaderValue(water, wNight, &night, ShaderUniformDataType.Float);
            Raylib.SetShaderValueTexture(water, wType, W.TypeTex);
            Raylib.SetShaderValueTexture(water, wField, W.FieldTex);
            Raylib.DrawTexturePro(W.DepthTex, new Rectangle(0, 0, World.W, World.H),
                new Rectangle(-cx, -cy, World.W * 16, World.H * 16), Vector2.Zero, 0, Color.White);
            Raylib.EndShaderMode();
        }
        else SimpleWater(s, cx, cy, t);

        // hotspots
        foreach (var h in s.Hotspots)
        {
            float hx = h.X - cx, hy = h.Y - cy;
            if (hx < -30 || hy < -30 || hx > Game.VW + 30 || hy > Game.VH + 30) continue;
            float ph = (t * 0.8f + h.X * 0.01f) % 1f;
            float rad = 4 + ph * 11;
            Raylib.DrawEllipseLines((int)hx, (int)hy, rad, rad / 2, Pal.A(Pal.Hex("fffadc"), 1 - ph));
            for (int i = 0; i < 4; i++)
            {
                float a = t * 1.5f + i * 1.57f;
                float by = hy - (t * 12 + i * 5) % 12;
                Raylib.DrawRectangle((int)(hx + MathF.Cos(a) * 6), (int)by, 2, 2, new Color(240, 250, 255, 220));
            }
            if (((int)(t * 4 + h.X)) % 3 == 0) Raylib.DrawPixel((int)(hx + MathF.Sin(t * 3) * 8), (int)hy - 3, Pal.Gold);
        }
        s.Fish.DrawUnder(cx, cy);
        foreach (var f in s.Here) f.Puppet.Fish.DrawUnder(cx, cy);
        foreach (var f in s.Afloat)
        {
            var tex = Art.T["float_" + f.Kind];
            int fx = (int)(f.X - cx), fy = (int)(f.Y - cy + MathF.Sin(t * 2 + f.Phase) * 1.4f);
            float rr = (t * 0.7f + f.Phase) % 1f;
            Raylib.DrawEllipseLines(fx, (int)(f.Y - cy) + 3, 8 + rr * 7, 3 + rr * 3, new Color(240, 250, 255, (int)(170 * (1 - rr))));
            Raylib.DrawTexture(tex, fx - tex.Width / 2, fy - tex.Height + 5, Color.White);
            if ((int)(t * 2 + f.Phase) % 3 == 0) { Raylib.DrawRectangle(fx + 4, fy - 8, 1, 3, Color.White); Raylib.DrawRectangle(fx + 3, fy - 7, 3, 1, Color.White); }
        }
        DrawFalls(s, cx, cy, t);
        s.DrawRace(cx, cy);

        // entities
        var ents = W.Visible(cx, cy, Game.VW, Game.VH, s.IsNight).ToList();
        if (!s.InBoat) ents.Add(s.Pl);
        var puppets = new Dictionary<Entity, Session> { [s.Pl] = s };
        foreach (var f in s.Here)
        {
            var p = f.Puppet;
            bool Near(float x, float y) => Math.Abs(x - cx - Game.VW / 2) < Game.VW && Math.Abs(y - cy - Game.VH / 2) < Game.VH;
            if (!p.InBoat && Near(p.Pl.X, p.Pl.Y)) { ents.Add(p.Pl); puppets[p.Pl] = p; }
            if (Near(p.Boat.X, p.Boat.Y)) { ents.Add(p.Boat); SeatSailor(p); }
        }
        foreach (var b in W.Balls) if (Math.Abs(b.X - cx - Game.VW / 2) < Game.VW && Math.Abs(b.Y - cy - Game.VH / 2) < Game.VH) ents.Add(b);
        if (Math.Abs(s.Boat.X - cx - Game.VW / 2) < Game.VW && Math.Abs(s.Boat.Y - cy - Game.VH / 2) < Game.VH) ents.Add(s.Boat);
        foreach (var e in ents) e.DrawShadow(cx, cy);
        DrawSeaLife(s, cx, cy, t);
        ents.Sort((a, b) => a.SortY.CompareTo(b.SortY));
        SeatSailor(s);
        foreach (var e in ents)
        {
            if (e is Player)
            {
                var who = puppets[e];
                bool behind = who.Fish.RodBehind;
                if (behind) who.Fish.DrawRod(cx, cy);
                e.Draw(cx, cy, t);
                if (!behind) who.Fish.DrawRod(cx, cy);
                DrawHeldFish(who, cx, cy);
            }
            else e.Draw(cx, cy, t);
        }
        if (s.InBoat) DrawHeldFish(s, cx, cy);
        foreach (var f in s.Here) { if (f.Puppet.InBoat) DrawHeldFish(f.Puppet, cx, cy); f.Puppet.Fish.DrawWorld(cx, cy, t); }
        s.Fish.DrawWorld(cx, cy, t);

        foreach (var r in s.Rockets)
        {
            int rx = (int)(r.X - cx), ry = (int)(r.Y - r.Z - cy);
            Raylib.DrawRectangle(rx - 2, ry - 8, 4, 8, Pal.Outline); Raylib.DrawRectangle(rx - 1, ry - 7, 2, 6, r.C); Raylib.DrawRectangle(rx - 1, ry, 2, 3, (int)(t * 30) % 2 == 0 ? Pal.Gold : Color.White);
        }
        // world particles
        foreach (var p in s.Parts)
        {
            int x = (int)(p.X - cx), y = (int)(p.Y - cy);
            switch (p.Kind)
            {
                case "heart":
                    Raylib.DrawTexture(Art.Icons["heart"], x - 6, y - 6, Pal.A(Color.White, Math.Min(1, p.Life)));
                    break;
                case "butterfly":
                    int flap = ((int)(t * 10 + p.G * 5)) % 2;
                    Raylib.DrawRectangle(x - 2, y - flap, 2, 2, p.C);
                    Raylib.DrawRectangle(x + 1, y - flap, 2, 2, p.C);
                    Raylib.DrawRectangle(x, y, 1, 2, Pal.Outline);
                    break;
                case "firefly":
                {
                    float on = Math.Clamp(MathF.Sin(t * 2.4f + p.G * 4) * 1.6f, 0, 1) * Math.Min(1, p.Life);
                    if (on > 0.05f) { Raylib.DrawRectangle(x - 1, y - 1, 3, 3, Pal.A(p.C, on * 0.35f)); Raylib.DrawRectangle(x, y, 1, 1, Pal.A(p.C, on)); }
                    break;
                }
                case "ring":
                    Raylib.DrawEllipseLines(x, y, 2 + (1 - p.Life / p.Max) * 8, 1 + (1 - p.Life / p.Max) * 4, Pal.A(p.C, p.Life / p.Max));
                    break;
                case "star":
                    for (int k = 0; k < 6; k++) Raylib.DrawPixel(x - (int)(p.Vx * k * 0.012f), y - (int)(p.Vy * k * 0.012f), Pal.A(p.C, 1 - k / 6f));
                    break;
                default:
                    Raylib.DrawRectangle(x, y, p.Size, p.Size, Pal.A(p.C, Math.Min(1, p.Life / Math.Max(0.01f, p.Max) * 2)));
                    break;
            }
        }

        // weather overlays
        if (s.P.Weather is "cloudy" or "rain" && !s.InCave)
        {
            float ox = cx * 1.0f - t * 8, oy = cy * 1.0f - t * 3;
            Raylib.DrawTexturePro(clouds, new Rectangle(ox * 0.5f, oy * 0.5f, Game.VW / 2f, Game.VH / 2f), new Rectangle(0, 0, Game.VW, Game.VH), Vector2.Zero, 0, Color.White);
        }
        if (s.P.Weather == "rain" && !s.InCave)
        {
            float dt = Raylib.GetFrameTime();
            for (int i = 0; i < rain.Count; i++)
            {
                var d = rain[i];
                d.X -= 70 * dt * d.Z; d.Y += 270 * dt * d.Z;
                if (d.Y > Game.VH)
                {
                    float sx = Util.Rand(0, Game.VW), sy = Util.Rand(0, Game.VH);
                    var z = W.ZoneAt(sx + cx, sy + cy);
                    if (z != null && z != "lava" && Util.Chance(0.5))
                        s.Parts.Add(new Particle { X = sx + cx, Y = sy + cy, Life = 0.4f, Max = 0.4f, C = new Color(200, 225, 240, 255), Kind = "ripple" });
                    d.Y -= Game.VH + 10; d.X = Util.Rand(0, Game.VW + 60);
                }
                if (d.X < -10) d.X += Game.VW + 20;
                rain[i] = d;
                Raylib.DrawLine((int)d.X, (int)d.Y, (int)(d.X - 2), (int)(d.Y + 6), new Color(175, 205, 235, 170));
            }
            foreach (var p in s.Parts.Where(p => p.Kind == "ripple"))
            {
                float rr = 1 + (0.4f - p.Life) * 18;
                Raylib.DrawEllipseLines((int)(p.X - cx), (int)(p.Y - cy), rr, rr / 2, Pal.A(p.C, p.Life * 2));
            }
        }
        if (s.P.Weather == "fog" && !fancy && !s.InCave)
        {
            float ox = cx * 0.5f + t * 6;
            Raylib.DrawTexturePro(fogTex, new Rectangle(ox * 0.25f, cy * 0.1f, Game.VW / 4f, Game.VH / 4f), new Rectangle(0, 0, Game.VW, Game.VH), Vector2.Zero, 0, new Color(255, 255, 255, 220));
        }
        Raylib.EndTextureMode();

        DrawLights(s, cx, cy);
    }

    /// <summary>Waterfalls (and one lavafall) pouring over the cliffs.</summary>
    static void DrawFalls(Session s, int cx, int cy, float t)
    {
        foreach (var (top, w, kind) in s.W.Falls)
        {
            int x0 = (int)(top.X - w / 2) - cx, y0 = (int)top.Y - 5 - cy, h = World.FaceH + 8;
            if (x0 < -40 || y0 < -60 || x0 > Game.VW + 40 || y0 > Game.VH + 40) continue;
            bool lava = kind == "lava";
            var (a, b, c) = lava ? (Pal.Hex("ff7a2a"), Pal.Hex("ffc050"), Pal.Hex("d8481a")) : (Pal.Hex("7cc8d8"), Pal.Hex("e8fbff"), Pal.Hex("5aa8c0"));
            float speed = lava ? 9 : 46;
            for (int x = 0; x < (int)w; x++)
            {
                int edge = Math.Min(x, (int)w - 1 - x), sy = edge == 0 ? 2 : edge == 1 ? 1 : 0;
                Raylib.DrawRectangle(x0 + x, y0 + sy, 1, h - sy, edge < 2 ? c : a);
                // streaks falling at their own pace
                float off = Util.Hash01(x, 7, 91) * 40, len = 4 + Util.Hash01(x, 8, 91) * 7, v = speed * (0.8f + Util.Hash01(x, 9, 91) * 0.5f);
                for (int k = 0; k < 2; k++)
                {
                    int yy = (int)((t * v + off + k * 19) % (h + len) - len), y1 = Math.Max(sy, yy), y2 = Math.Min(h, yy + (int)len);
                    if (y2 > y1 && Util.Hash01(x, k, 92) > 0.35f) Raylib.DrawRectangle(x0 + x, y0 + y1, 1, y2 - y1, Pal.A(b, lava ? 0.9f : 0.75f));
                }
            }
            // where it lands
            for (int k = 0; k < (lava ? 4 : 11); k++)
            {
                float ph = (t * (lava ? 0.8f : 1.9f) + Util.Hash01(k, 3, 93)) % 1f;
                int fx = x0 - 2 + (int)(Util.Hash01(k, 4, 93) * (w + 4)), r = 1 + (int)(MathF.Sin(ph * MathF.PI) * 3);
                Raylib.DrawCircle(fx, y0 + h - 1 - (int)(ph * 3), r, Pal.A(b, 0.85f - ph * 0.5f));
            }
        }
    }

    /// <summary>Dolphins that race the boat, the odd whale, and small fish jumping near the shore.</summary>
    static void DrawSeaLife(Session s, int cx, int cy, float t)
    {
        foreach (var d in s.SeaLife)
        {
            float k = d.T / d.Len;
            if (k < 0) continue;
            int x = (int)(d.X - cx), y = (int)(d.Y - cy);
            if (d.Kind == "whale")
            {
                float up = Math.Clamp(Math.Min(k, 1 - k) * 6, 0, 1);
                var w = k < 0.72f ? Art.T["whale"] : Art.T["fluke"];
                int show = (int)(w.Height * up);
                Raylib.DrawTextureRec(w, new Rectangle(0, 0, d.Right ? w.Width : -w.Width, show), new Vector2(x - w.Width / 2, y - show), Color.White);
                for (int i = -3; i <= 3; i++) Raylib.DrawRectangle(x + i * 9 - 4, y + (int)(MathF.Sin(t * 3 + i) * 1), 7, 1, new Color(240, 250, 255, (int)(200 * up)));
                continue;
            }
            float z = MathF.Sin(k * MathF.PI) * d.High;
            if (d.Kind == "dolphin")
            {
                var f = Art.Anim["dolphin"][Math.Clamp((int)(k * 5), 0, 4)];
                Raylib.DrawTextureRec(f, new Rectangle(0, 0, d.Right ? f.Width : -f.Width, f.Height), new Vector2(x - 16, y - 18 - z), Color.White);
            }
            else Raylib.DrawTextureRec(FishArt.Get(d.Kind), new Rectangle(0, 0, d.Right ? 24 : -24, 16), new Vector2(x - 12, y - 10 - z), Color.White);
        }
    }

    /// <summary>Puts whoever is sailing a boat on its bench, rod and all.</summary>
    static void SeatSailor(Session s) => s.Boat.DrawSailor = !s.InBoat ? null : (ox, oy) =>
    {
        var at = s.Body;
        bool behind = s.Fish.RodBehind;
        if (behind) s.Fish.DrawRod(ox, oy);
        Raylib.DrawTextureRec(People.Sheet(s.Pl.Look), new Rectangle(0, (int)s.Pl.Face * 16, 16, 13), new Vector2((int)(at.X - 8 - ox), (int)(at.Y - 15 - oy)), Color.White);
        if (!behind) s.Fish.DrawRod(ox, oy);
    };

    static void DrawHeldFish(Session s, float cx, float cy)
    {
        if (s.Fish.Busy || s.Pl.Swimming) return;
        var it = s.HeldFish;
        if (it == null) return;
        var tex = FishArt.Get(it.Fid, it.Mut);
        int scale = it.W >= 100 ? 3 : it.W >= 5 ? 2 : 1;
        float x = s.Body.X - 12 * scale - cx, y = s.Body.Y - 13 - 13 * scale - cy;
        if (s.SwingT > 0)
        {
            // swung like a club: from over the head down to the front
            float k = 1 - s.SwingT / 0.28f, side = s.Pl.Face == Dir.Left ? -1 : 1;
            var f = Player.Vec(s.Pl.Face);
            float ang = s.Pl.Face is Dir.Left or Dir.Right ? side * (-80 + 130 * MathF.Min(1, k * 1.6f)) : side * (-60 + 120 * k);
            var at = new Vector2(s.Body.X - cx, s.Body.Y - 8 - cy) + f * (6 + 7 * MathF.Sin(k * MathF.PI));
            Raylib.DrawTexturePro(tex, new Rectangle(0, 0, side < 0 ? -24 : 24, 16), new Rectangle(at.X, at.Y, 24 * scale, 16 * scale), new Vector2(side < 0 ? 22 * scale : 2 * scale, 8 * scale), ang, Color.White);
            return;
        }
        Raylib.DrawTexturePro(tex, new Rectangle(0, 0, 24, 16), new Rectangle((int)x, (int)y, 24 * scale, 16 * scale), Vector2.Zero, 0, Color.White);
    }

    static void SimpleWater(Session s, int cx, int cy, float t)
    {
        var W = s.W;
        int x0 = cx / 16, y0 = cy / 16;
        for (int ty = Math.Max(0, y0); ty < Math.Min(World.H, y0 + Game.VH / 16 + 2); ty++)
            for (int tx = Math.Max(0, x0); tx < Math.Min(World.W, x0 + Game.VW / 16 + 2); tx++)
            {
                byte tt = W.T[ty * World.W + tx];
                if (!Tl.Water(tt)) continue;
                float h = Util.Hash01(tx, ty, 3);
                int X = tx * 16 - cx, Y = ty * 16 - cy;
                if (tt == Tl.Lava)
                {
                    float ph = (t * 0.5f + h * 10) % 1f;
                    if (h < 0.45f) Raylib.DrawCircle(X + (int)(h * 97) % 12 + 2, Y + (int)(h * 53) % 10 + 3, (int)(ph * 3), ph < 0.7f ? new Color(255, 200, 90, 255) : new Color(255, 150, 60, 255));
                    continue;
                }
                if (h < 0.5f)
                {
                    float ph = (t * 0.35f + h * 7) % 1f;
                    float a = MathF.Sin(ph * MathF.PI);
                    if (a > 0.2f) Raylib.DrawRectangle(X + (int)(h * 97) % 11 + (int)(ph * 3), Y + (int)(h * 53) % 12 + 2, 3, 1, Pal.A(Color.White, a * 0.6f));
                }
            }
    }

    static void DrawLights(Session s, int cx, int cy)
    {
        var amb = Ambient(s);
        float dark = Math.Clamp((1 - Pal.Lum(amb)) * 1.7f, 0, 1);
        Raylib.BeginTextureMode(LightRT);
        Raylib.ClearBackground(amb);
        if (dark > 0.02f)
        {
            Raylib.BeginBlendMode(BlendMode.Additive);
            foreach (var e in s.W.Visible(cx, cy, Game.VW, Game.VH, s.IsNight))
                foreach (var (x, y, r, c) in e.Lights(s.Time))
                    Glow(x - cx, y - cy, r, c, dark);
            foreach (var p in s.Parts) if (p.Kind == "firefly") Glow(p.X - cx, p.Y - cy, 12, new Color(150, 190, 70, 255), dark * Math.Clamp(MathF.Sin(s.Time * 2.4f + p.G * 4) * 1.6f, 0, 1));
            foreach (var l in s.W.LavaLights) Glow(l.X - cx, l.Y - cy, 120, new Color(255, 110, 40, 255), Math.Max(dark, 0.3f));
            if (s.InCave)
            {
                // a little lantern of your own, and daylight at the way out
                Glow(s.Pl.X - cx, s.Pl.Y - 8 - cy, 78 + MathF.Sin(s.Time * 7) * 1.5f, new Color(190, 160, 120, 255), dark);
                foreach (var c in World.Caves) Glow(c.DoorX * 16 + 8 - cx, c.DoorY * 16 + 8 - cy, 74, new Color(255, 244, 210, 255), 1);
            }
            else Glow(s.Pl.X - cx, s.Pl.Y - 8 - cy, 30, new Color(70, 58, 48, 255), dark);
            foreach (var f in s.W.Falls) if (f.kind == "lava") Glow(f.top.X - cx, f.top.Y + 14 - cy, 54, new Color(255, 120, 50, 255), Math.Max(dark, 0.3f));
            foreach (var (fx, fy, fc, ft) in s.Flashes) Glow(fx - cx, fy - cy, 150, fc, dark * Math.Min(1, ft) * 0.38f);
            foreach (var r in s.Rockets) Glow(r.X - cx, r.Y - r.Z - cy, 40, new Color(255, 200, 120, 255), dark);
            foreach (var f in s.Here) { var b = f.Puppet.Body; Glow(b.X - cx, b.Y - 8 - cy, f.Puppet.InBoat ? 56 : s.InCave ? 78 : 30, f.Puppet.InBoat ? new Color(255, 200, 130, 255) : s.InCave ? new Color(190, 160, 120, 255) : new Color(70, 58, 48, 255), dark); }
            if (s.InBoat) Glow(s.Boat.X - cx, s.Boat.Y - cy - 4, 56, new Color(255, 200, 130, 255), dark);
            if (s.P.Flag("lighthouse_lit"))
            {
                var top = s.W.LighthouseTop;
                Glow(top.X - cx, top.Y - cy, 90, new Color(255, 240, 180, 255), dark * 0.5f);
                float ang = s.Time * 40 % 360;
                for (int k = 0; k < 2; k++)
                {
                    var tint = Pal.A(new Color(255, 245, 200, 255), dark * 0.4f);
                    Raylib.DrawTexturePro(Art.Beam, new Rectangle(0, 0, 128, 32), new Rectangle(top.X - cx, top.Y - cy, 520, 110),
                        new Vector2(0, 55), ang + k * 180, tint);
                }
            }
            if (s.Region == "starfall" || s.P.Weather == "starfall")
                Glow(41 * 16 - cx, 36 * 16 - cy, 220, new Color(120, 110, 220, 255), dark * 0.7f);
            Raylib.EndBlendMode();
        }
        Raylib.EndTextureMode();
    }

    static void Glow(float x, float y, float r, Color c, float k)
    {
        if (x < -r || y < -r || x > Game.VW + r || y > Game.VH + r) return;
        var tint = new Color((int)(c.R * k), (int)(c.G * k), (int)(c.B * k), 255);
        Raylib.DrawTexturePro(Art.Light, new Rectangle(0, 0, 64, 64), new Rectangle(x - r, y - r, r * 2, r * 2), Vector2.Zero, 0, tint);
    }

    /// <summary>Combines scene and lighting into Final. Leaves Final in texture mode for HUD drawing.</summary>
    public static void Composite(Session s, bool fancy)
    {
        var amb = Ambient(s);
        Raylib.BeginTextureMode(Final);
        Raylib.ClearBackground(Color.Black);
        var src = new Rectangle(0, 0, Game.VW, -Game.VH);
        var dst = new Rectangle(0, 0, Game.VW, Game.VH);
        if (fancy && shadersOk)
        {
            Raylib.BeginShaderMode(post);
            var a = new Vector3(amb.R / 255f, amb.G / 255f, amb.B / 255f);
            float vig = s.InCave ? 1.5f : 0.55f, tt = s.Time, fog = s.P.Weather == "fog" && !s.InCave ? 0.75f : 0f;
            var res = new Vector2(Game.VW, Game.VH);
            var cam = new Vector2(s.CamX, s.CamY);
            float warm = s.IsNight ? 0.2f : 0.7f;
            Raylib.SetShaderValue(post, pAmb, &a, ShaderUniformDataType.Vec3);
            Raylib.SetShaderValue(post, pVig, &vig, ShaderUniformDataType.Float);
            Raylib.SetShaderValue(post, pTime, &tt, ShaderUniformDataType.Float);
            Raylib.SetShaderValue(post, pFog, &fog, ShaderUniformDataType.Float);
            Raylib.SetShaderValue(post, pRes, &res, ShaderUniformDataType.Vec2);
            Raylib.SetShaderValue(post, pCam, &cam, ShaderUniformDataType.Vec2);
            Raylib.SetShaderValue(post, pWarm, &warm, ShaderUniformDataType.Float);
            Raylib.SetShaderValueTexture(post, pLight, LightRT.Texture);
            Raylib.DrawTexturePro(Scene.Texture, src, dst, Vector2.Zero, 0, Color.White);
            Raylib.EndShaderMode();
        }
        else
        {
            Raylib.DrawTexturePro(Scene.Texture, src, dst, Vector2.Zero, 0, Color.White);
            Raylib.BeginBlendMode(BlendMode.Multiplied);
            Raylib.DrawTexturePro(LightRT.Texture, src, dst, Vector2.Zero, 0, Color.White);
            Raylib.EndBlendMode();
        }
    }
}
