using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>One GLSL program with its uniforms looked up by name.</summary>
public sealed unsafe class Fx
{
    Shader sh;
    readonly Dictionary<string, int> loc = new();
    public readonly bool Ok;
    public Fx(string fs)
    {
        sh = Raylib.LoadShaderFromMemory(null, fs);
        Ok = sh.Id > 0 && Raylib.IsShaderValid(sh) && sh.Id != Rlgl.GetShaderIdDefault();
    }
    int At(string n) { if (!loc.TryGetValue(n, out int l)) loc[n] = l = Raylib.GetShaderLocation(sh, n); return l; }
    public void Begin() => Raylib.BeginShaderMode(sh);
    public void End() => Raylib.EndShaderMode();
    public Fx Set(string n, float v) { Raylib.SetShaderValue(sh, At(n), &v, ShaderUniformDataType.Float); return this; }
    public Fx Set(string n, Vector2 v) { Raylib.SetShaderValue(sh, At(n), &v, ShaderUniformDataType.Vec2); return this; }
    public Fx Set(string n, Vector3 v) { Raylib.SetShaderValue(sh, At(n), &v, ShaderUniformDataType.Vec3); return this; }
    public Fx Set(string n, Vector4 v) { Raylib.SetShaderValue(sh, At(n), &v, ShaderUniformDataType.Vec4); return this; }
    /// <summary>Call between Begin and End (at most four extra textures).</summary>
    public Fx Tex(string n, Texture2D t) { Raylib.SetShaderValueTexture(sh, At(n), t); return this; }
}

/// <summary>All the GLSL. Everything snaps to whole game pixels, so it stays pixel art.</summary>
public static class Glsl
{
    const string Head = @"#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
uniform sampler2D texture0;
out vec4 finalColor;
float hash(vec2 p){ p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p){ vec2 i=floor(p); vec2 f=fract(p); f=f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y); }
float fbm(vec2 p){ return noise(p)*0.55 + noise(p*2.1+7.7)*0.3 + noise(p*4.3+3.1)*0.15; }
float bayer(vec2 p){ ivec2 q = ivec2(mod(p, 4.0)); int i = q.x + q.y*4;
  int m[16] = int[16](0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5); return (float(m[i]) + 0.5) / 16.0; }
";

    public const string Water = Head + @"
uniform sampler2D typeTex;
uniform sampler2D fieldTex;
uniform sampler2D groundTex;
uniform sampler2D reflTex;
uniform float time;
uniform vec2 mapPx;
uniform vec2 res;
uniform vec2 cam;
uniform float detail;   // 0 simple, 1 full
uniform float refl;     // reflections on
uniform float sun;      // 0 night .. 1 day
uniform float low;      // how low the sun is (dawn and dusk)
uniform float rain;
uniform float aurora;
uniform float stars;
vec2 onScreen(vec2 w){ vec2 q = clamp((w - cam) / res, 0.0005, 0.9995); return vec2(q.x, 1.0 - q.y); }
float lavaVein(vec2 p){
  vec2 i = floor(p), f = fract(p); float a = 9.0, b = 9.0;
  for (int y=-1;y<=1;y++) for (int x=-1;x<=1;x++){ vec2 g = vec2(x,y); vec2 o = vec2(hash(i+g), hash(i+g+31.7)); o = 0.5 + 0.4*sin(time*0.25 + 6.28*o); float d = length(g+o-f); if (d<a){ b=a; a=d; } else if (d<b) b=d; }
  return b - a;
}
void main(){
  vec2 sp = vec2(gl_FragCoord.x, res.y - gl_FragCoord.y);
  vec2 world = floor(sp + cam) + 0.5;
  vec2 uv = world / mapPx;
  float type = floor(texture(typeTex, uv).r * 255.0 / 16.0 + 0.5);
  if (type < 0.5) discard;
  vec4 fv = texture(fieldTex, onScreen(world));
  float field = fv.r;
  if (field >= 0.5 || fv.g > 0.5) discard;
  float d = texture(texture0, uv).r * 40.0;
  float by = bayer(world);
  bool ocean = type == 1.0 || type == 7.0;
  bool calm = type == 4.0 || type == 9.0;

  if (type == 5.0) {
    // lava: dark plates drifting on a glowing bed
    vec2 wp = world*0.042 + (vec2(noise(world*0.05), noise(world*0.05+40.0))-0.5)*1.5 + (vec2(noise(world*0.17), noise(world*0.17+20.0))-0.5)*0.45;
    float v = lavaVein(wp + vec2(time*0.03, time*0.02));
    float hot = noise(world*0.03 - vec2(time*0.08, 0.0));
    float crack = 1.0 - smoothstep(0.0, 0.10 + hot*hot*0.55, v);
    vec3 c = mix(vec3(0.30,0.08,0.07), vec3(0.55,0.14,0.07), floor(hot*4.0 + by*0.8)/4.0);
    float g = floor(crack*4.0 + by*0.9)/4.0;
    c = mix(c, vec3(1.0,0.42,0.10), min(1.0, g*1.4)); c = mix(c, vec3(1.0,0.84,0.36), max(0.0, g*2.0-1.0));
    float pulse = 0.9 + 0.1*sin(time*1.3 + world.x*0.03);
    if (field > 0.36) c = mix(c, vec3(1.0,0.78,0.32), 0.75);
    finalColor = vec4(c*pulse, 1.0); return;
  }

  // the sea floor, bent by the waves above it
  vec2 bend = vec2(0.0);
  if (detail > 0.5) {
    bend = vec2(sin(world.y*0.35 + time*2.1 + sin(world.x*0.06)*2.0), sin(world.x*0.22 + time*1.6)) * (calm ? 0.6 : 1.25);
    bend = floor(bend + 0.5);
    vec4 f2 = texture(fieldTex, onScreen(world+bend));
    if (f2.r > 0.42 || f2.g > 0.2) bend = vec2(0.0);
  }
  vec3 c = texture(groundTex, onScreen(world + bend)).rgb;
  if (ocean) c = mix(vec3(dot(c, vec3(0.3,0.59,0.11))), c, 1.12);

  float big = noise(world*0.016 + vec2(time*0.035, time*0.02));
  if (detail > 0.5) {
    // long swells, in a few flat steps of colour
    float sw = big*0.65 + noise(world*vec2(0.03,0.06) + vec2(-time*0.10, time*0.16))*0.35;
    float st = floor((sw - 0.5)*9.0 + by*0.9 - 0.45)/9.0;
    c *= 1.0 + st * (ocean ? 0.42 : 0.20);
    // sunlight dancing on the shallow floor
    float shal = ocean ? clamp(1.2 - d/7.0, 0.0, 1.0) : calm ? 0.0 : 0.55;
    if (shal > 0.02) {
      vec2 q = world*0.085; q += vec2(noise(q*0.7 + time*0.22), noise(q*0.7 - time*0.2 + 9.0))*1.7;
      float a = abs(noise(q + time*0.13) - 0.5), b = abs(noise(q*1.35 - time*0.11 + 4.0) - 0.5);
      float net = smoothstep(0.085, 0.0, min(a, b));
      net = floor(net*2.0 + by*0.8)/2.0;
      c += vec3(0.85,1.0,0.92) * net * shal * 0.15 * (0.25 + sun);
    }
    // the sky lying on the water
    float cl = fbm(world*0.0075 + vec2(time*0.012, time*0.006));
    float clo = floor(smoothstep(0.52, 0.70, cl)*3.0 + by*0.9)/3.0;
    vec3 sky = mix(vec3(0.90,0.97,1.0), vec3(1.0,0.78,0.66), low);
    c = mix(c, sky, clo * (ocean ? 0.13 : 0.07) * (0.35 + 0.65*sun));
  }
  else c *= 1.0 + (big - 0.5)*0.16;

  // whatever stands at the water's edge, upside down and trembling
  if (refl > 0.5) {
    float row = floor(world.y*0.5);
    float wob = floor(sin(row*1.15 + time*2.6) * (calm ? 0.8 : 1.5) + sin(row*0.45 - time*1.7)*0.8 + 0.5);
    vec2 ruv = (vec2(gl_FragCoord.x + wob, gl_FragCoord.y)) / res;
    vec4 r = texture(reflTex, ruv);
    if (r.a > 0.1) c = mix(c, r.rgb*vec3(0.62,0.74,0.86), r.a * (calm ? 0.52 : 0.44));
  }

  // night sky
  if (stars > 0.01 && detail > 0.5) {
    vec2 cell = floor(world/9.0); float h = hash(cell);
    vec2 at = floor(vec2(hash(cell+3.1), hash(cell+8.7))*7.0) + 1.0; vec2 lp = floor(world - cell*9.0);
    if (h > 0.86 && d > 1.2) { float tw = 0.45 + 0.55*sin(time*(1.0+h*2.0) + h*80.0); vec2 q = abs(lp-at);
      if (q.x + q.y < 0.5) c += vec3(0.9,0.92,1.0)*stars*tw*(h > 0.975 ? 1.6 : 0.75); else if (h > 0.975 && q.x+q.y < 1.5) c += vec3(0.5,0.6,0.9)*stars*tw*0.55; }
  }
  if (aurora > 0.01) {
    float bx = world.x*0.011 + noise(vec2(world.x*0.012, time*0.08))*1.6;
    float y0 = sin(bx*1.7 + time*0.12)*46.0 + sin(bx*0.7)*40.0;
    for (int k=0;k<3;k++) {
      float yy = mod(world.y + y0 + float(k)*83.0 + 40.0, 250.0) - 60.0;
      float band = smoothstep(0.0, 8.0, yy)*(1.0 - smoothstep(8.0, 62.0, yy));
      band *= 0.5 + 0.5*noise(vec2(world.x*0.11 + float(k)*9.0, time*0.5));
      band = floor(band*5.0 + by*0.9)/5.0;
      c += mix(vec3(0.15,0.95,0.60), vec3(0.50,0.30,1.0), clamp(yy/60.0,0.0,1.0)) * band * aurora * 0.52;
    }
  }

  // glints: short dashes that fade in, drift and fade out
  vec2 cs = vec2(30.0, 13.0);
  float rowOff = hash(vec2(3.0, floor(world.y / cs.y))) * cs.x;
  vec2 gp = world + vec2(rowOff, 0.0);
  vec2 cid = floor(gp / cs); vec2 lp = floor(gp - cid * cs);
  float h1 = hash(cid), h2 = hash(cid + 17.3), h3 = hash(cid + 41.7);
  float ph = fract(time * (0.16 + h2 * 0.1) + h1 * 7.0);
  float life = smoothstep(0.0, 0.2, ph) * (1.0 - smoothstep(0.5, 0.75, ph));
  float len = 3.0 + floor(h2 * 5.0);
  float sx = floor(h1 * (cs.x - len - 5.0)) + floor(ph * 5.0);
  float sy = floor(h3 * (cs.y - 3.0)) + 1.0;
  float gl = 0.0;
  if (lp.y == sy && lp.x >= sx && lp.x < sx + len) gl = 1.0;
  else if (lp.y == sy + 1.0 && lp.x >= sx + 1.0 && lp.x < sx + len - 1.0) gl = 0.4;
  float df = ocean ? clamp(1.15 - d/18.0, 0.45, 1.0) : 0.7;
  if (calm) df = 0.28; if (type == 7.0) df = 0.22;
  vec3 gc = mix(vec3(1.0), vec3(1.0,0.83,0.62), low);
  c = mix(c, gc, gl * life * 0.5 * df);
  // sparkles where the sun (or the moon) catches a swell
  if (detail > 0.5 && !calm) {
    float patch_ = smoothstep(0.52, 0.72, noise(world*vec2(0.012,0.02) + vec2(time*0.03,0.0)));
    vec2 cell = floor(world/vec2(5.0,4.0)); float s = hash(cell + floor(time*1.6 + hash(cell)*9.0)*13.1);
    vec2 l2 = floor(world - cell*vec2(5.0,4.0));
    if (s > 0.972 - low*0.02 && patch_ > by*0.9 && l2.y < 1.0 && l2.x < 2.0) c = mix(c, mix(vec3(0.80,0.86,1.0), gc, sun), 0.55 + 0.4*sun);
  }

  // rain rings
  if (rain > 0.01) {
    vec2 cell = floor(world/13.0); float h = hash(cell + 5.0); float p = fract(time*1.1 + h*7.0); float n = floor(time*1.1 + h*7.0);
    vec2 ct = vec2(hash(cell+n*1.7), hash(cell+n*2.3+4.0))*7.0 + 3.0; vec2 q = (world - cell*13.0 - ct)*vec2(1.0,1.8);
    float rr = length(q); if (hash(cell+n) < rain && abs(rr - p*5.5) < 0.6) c = mix(c, vec3(0.86,0.94,1.0), (1.0-p)*0.6);
  }

  // surf: broken lines of foam rolling in, and a breathing edge
  float edge = 0.5 - field;
  vec3 foam = type == 4.0 ? vec3(0.70,0.80,0.62) : type == 9.0 ? vec3(0.55,0.95,0.85) : type == 6.0 ? vec3(0.82,0.84,1.0) : vec3(0.97,1.0,1.0);
  float fw = 0.11 + 0.05*sin(time*1.5 + world.x*0.045 + world.y*0.035) + (noise(world*0.13)-0.5)*0.05;
  if (edge < fw) c = mix(c, foam, calm ? 0.30 : 0.80);
  else if (edge < fw + 0.07 && !calm) c = mix(c, foam, 0.30);
  if (ocean && detail > 0.5 && d < 4.5) {
    for (int k=0;k<2;k++) {
      float p = fract(time*0.085 + float(k)*0.5 + noise(world*0.012)*0.9);
      float at = mix(3.9, 0.35, p);
      float dd = d + (noise(world*0.10 + float(k)*5.0)-0.5)*0.55;
      float w = 0.10 + 0.10*p; float on = smoothstep(0.0,0.25,p)*(1.0-smoothstep(0.86,1.0,p));
      if (abs(dd-at) < w && noise(world*0.16 + time*0.2) + on*0.35 > 0.62) c = mix(c, foam, 0.55*on);
      else if (dd > at && dd < at + 0.55 && hash(floor(world/2.0) + floor(time*3.0)) > 0.93) c = mix(c, foam, 0.4*on);
    }
  }
  else if (ocean && d < 2.2) { float ring = 1.0 + fract(time*0.22 + hash(floor(world/40.0))*0.5)*0.9; if (abs(d-ring) < 0.045) c = mix(c, foam, 0.35*(1.0-(ring-1.0)/0.9)); }

  // the special waters
  if (type == 6.0) { float s = hash(floor(world/2.0) + 3.0); if (s > 0.982) c = mix(c, vec3(1.0,0.95,0.7), 0.45 + 0.45*sin(time*3.0 + s*60.0));
    if (detail > 0.5) { float n = fbm(world*0.02 + vec2(time*0.03, -time*0.02)); c += mix(vec3(0.20,0.10,0.45), vec3(0.05,0.35,0.50), noise(world*0.013)) * floor(smoothstep(0.45,0.75,n)*4.0 + by*0.9)/4.0 * 0.7; } }
  if (type == 7.0) { float a = noise(world*0.02 + vec2(time*0.06, -time*0.04)); c = mix(c, vec3(0.01,0.02,0.10), smoothstep(0.40,0.75,a)*0.42);
    float e = smoothstep(0.70, 0.76, noise(world*0.045 + vec2(-time*0.08, time*0.05))); c += vec3(0.05,0.16,0.34) * floor(e*3.0+by*0.8)/3.0 * 0.7; }
  if (type == 8.0) { float st = fbm(world*0.045 + vec2(time*0.08, time*0.20)); c = mix(c, vec3(1.0,0.97,0.98), floor(smoothstep(0.5,0.78,st)*3.0 + by*0.9)/3.0*0.28); }
  if (type == 9.0) { float n = fbm(world*0.03 + vec2(time*0.10, -time*0.05)); float b = floor(smoothstep(0.48,0.75,n)*4.0 + by*0.9)/4.0; c += vec3(0.10,0.55,0.45)*b*0.6;
    vec2 cell = floor(world/11.0); float h = hash(cell); vec2 l2 = floor(world - cell*11.0 - vec2(h*8.0, hash(cell+2.0)*8.0)); if (h > 0.7 && abs(l2.x)+abs(l2.y) < 0.5) c = mix(c, vec3(0.7,1.0,0.9), 0.5+0.5*sin(time*2.0+h*50.0)); }
  if (type == 10.0) { c = mix(c, vec3(0.10,0.50,0.72), 0.16); float ray = smoothstep(0.58,0.80, noise(vec2((world.x + world.y*0.55)*0.07 + time*0.12, time*0.10))); c += vec3(0.75,1.0,0.95)*floor(ray*3.0+by*0.9)/3.0*0.22; }
  if (type == 3.0 && detail > 0.5) { float i = noise(world*0.05); if (abs(i-0.5) < 0.012) c = mix(c, vec3(0.92,0.98,1.0), 0.5); }
  finalColor = vec4(clamp(c, 0.0, 1.0), 1.0);
}";

    /// <summary>Turns any picture into its dark outline shape.</summary>
    public const string Shade = Head + @"
uniform float deep;
void main(){ float a = texture(texture0, fragTexCoord).a * fragColor.a; if (a < 0.35) discard; finalColor = vec4(0.0,0.0,0.0,deep); }";

    /// <summary>Somebody behind a mountain: their outline, as a soft dark shape.</summary>
    public const string Ghost = Head + @"
void main(){ float a = texture(texture0, fragTexCoord).a * fragColor.a; if (a < 0.35) discard; finalColor = vec4(0.20,0.27,0.46,0.62); }";

    public const string ShadePaint = Head + @"
uniform float power;
uniform vec3 tint;
uniform vec2 px;
void main(){ float a = texture(texture0, fragTexCoord).a;
  float b = (texture(texture0, fragTexCoord+vec2(px.x,0)).a + texture(texture0, fragTexCoord-vec2(px.x,0)).a + texture(texture0, fragTexCoord+vec2(0,px.y)).a + texture(texture0, fragTexCoord-vec2(0,px.y)).a)*0.25;
  finalColor = vec4(tint, power * (a*0.75 + b*0.25)); }";

    public const string Bright = Head + @"
uniform sampler2D lightTex;
uniform vec3 amb;
uniform float gain;
void main(){
  vec3 s = texture(texture0, fragTexCoord).rgb, L = texture(lightTex, fragTexCoord).rgb;
  vec3 lit = max(L - amb, 0.0); float m = max(s.r, max(s.g, s.b));
  vec3 c = s * L * smoothstep(0.80, 1.0, m) * gain + s * lit * smoothstep(0.6, 1.0, m) * 0.42 + lit * 0.07;
  finalColor = vec4(c, 1.0); }";

    public const string Blur = Head + @"
uniform vec2 dir;
void main(){ vec3 c = texture(texture0, fragTexCoord).rgb*0.227;
  c += (texture(texture0, fragTexCoord+dir*1.385).rgb + texture(texture0, fragTexCoord-dir*1.385).rgb)*0.316;
  c += (texture(texture0, fragTexCoord+dir*3.231).rgb + texture(texture0, fragTexCoord-dir*3.231).rgb)*0.0703;
  finalColor = vec4(c, 1.0); }";

    public const string Post = Head + @"
uniform sampler2D lightTex;
uniform sampler2D bloomTex;
uniform vec3 amb;
uniform float vignette;
uniform float time;
uniform float fog;
uniform vec3 fogCol;
uniform vec2 res;
uniform vec2 cam;
uniform float bloom;
uniform float cover;     // how much of the sky is cloud
uniform float rays;
uniform vec3 rayCol;
uniform float raySide;
uniform float grade;
uniform vec3 shadowTint;
uniform vec3 highTint;
uniform float sat;
uniform float contrast;
uniform float haze;
uniform float bright;
uniform float flash;
uniform float night;
void main(){
  vec2 pxy = vec2(gl_FragCoord.x, res.y - gl_FragCoord.y);
  vec2 w = floor(pxy + cam) + 0.5;
  vec2 uv = fragTexCoord;
  if (haze > 0.0) { float h = sin(w.y*0.30 + time*5.0)*noise(w*0.03 + vec2(0.0, time*0.6)); uv.x += floor(h*haze*2.2 + 0.5)/res.x; }
  float by = bayer(pxy);
  vec3 s = texture(texture0, uv).rgb;
  vec3 L = texture(lightTex, uv).rgb;
  // lamps roll off gently instead of burning everything out
  vec3 lit = max(L - amb, 0.0); float lm = max(lit.r, max(lit.g, lit.b)); vec3 soft = lit / (1.0 + lm*0.95);
  soft = mix(vec3(dot(soft, vec3(0.333))), soft, 0.82);
  vec3 A = amb;
  float cl = 0.0;
  if (cover > 0.0) {
    vec2 q = w*vec2(0.0052,0.0078) - vec2(time*0.022, time*0.009);
    cl = floor(smoothstep(0.62 - cover*0.30, 0.74 - cover*0.18, fbm(q))*3.0 + by*0.95)/3.0;
    A *= mix(vec3(1.0), vec3(0.74,0.80,0.90), cl * (1.0 - night*0.6));
  }
  vec3 col = s * min(A + soft, vec3(1.25)) + s*soft*0.22 + soft*0.035;
  if (bloom > 0.0) { vec3 b = texture(bloomTex, uv).rgb; col += b*bloom; }
  if (rays > 0.0) {
    float u = (w.x*raySide + w.y*0.62);
    float r = noise(vec2(u*0.020 + time*0.02, 3.0))*0.6 + noise(vec2(u*0.052 - time*0.03, 9.0))*0.4;
    r = smoothstep(0.52, 0.78, r) * (1.0 - cl*0.8) * (1.0 - 0.65*pxy.y/res.y);
    r = floor(r*5.0 + by*0.95)/5.0;
    col += rayCol * r * rays * (0.35 + 0.65*dot(col, vec3(0.333)));
  }
  if (fog > 0.0) {
    float n = fbm(w*0.011 + vec2(time*0.03, time*0.008))*0.65 + noise(w*0.03 - vec2(time*0.05, time*0.01))*0.35;
    float f = clamp(fog*(0.20 + 0.95*n), 0.0, 0.92); f = floor(f*9.0 + by)/9.0;
    col = mix(col, fogCol, f);
  }
  if (grade > 0.5) {
    float l = dot(col, vec3(0.3,0.59,0.11));
    col = mix(vec3(l), col, sat);
    col = mix(col, col*col*(3.0-2.0*clamp(col,0.0,1.0)), contrast);
    float dk = (1.0-clamp(l,0.0,1.0)); col += shadowTint*dk*dk; col *= mix(vec3(1.0), highTint, clamp(l*1.3,0.0,1.0));
  }
  col += flash*vec3(0.75,0.80,1.0)*(0.25 + s*0.8);
  vec2 p = pxy/res - 0.5; float v = dot(p,p)*vignette; col *= 1.0 - v;
  col *= bright;
  if (grade > 0.5) col = floor(col*44.0 + by)/44.0;
  finalColor = vec4(col, 1.0);
}";

    /// <summary>The walls of weather that close off islands.</summary>
    public const string Seal = Head + @"
uniform float time;
uniform vec2 res;
uniform vec2 cam;
uniform vec2 mid;
uniform vec2 rad;
uniform float open;      // 0 closed .. 1 gone
uniform vec2 me;         // it thins out around the player, so you never lose your boat in it
uniform vec3 cA; uniform vec3 cB; uniform vec3 cC; uniform vec3 cD;
uniform float swirl;
uniform float spark;     // 0 none, 1 rising sparks, 2 twinkles, 3 snow
uniform float foam;
vec2 rot(vec2 p, float a){ float c = cos(a), s = sin(a); return vec2(c*p.x - s*p.y, s*p.x + c*p.y); }
void main(){
  vec2 sp = vec2(gl_FragCoord.x, res.y - gl_FragCoord.y);
  vec2 w = floor(sp + cam) + 0.5;
  vec2 rel = (w - mid); vec2 e2 = rel / rad; float e = length(e2);
  if (e > 1.42) discard;
  float by = bayer(w);
  vec2 q = rot(vec2(rel.x, rel.y*1.25), swirl*(2.2*e) - time*0.10*(0.35 + swirl)*(0.8));
  float n = fbm(q*0.021 + vec2(time*0.03, -time*0.02));
  float n2 = fbm(rot(q, 0.7)*vec2(0.038,0.055) - vec2(time*0.10, time*0.04));
  // thick around the rim, a little thinner over the island
  float dens = smoothstep(1.30, 1.02, e + (n - 0.5)*0.55);
  float inner = smoothstep(0.95, 0.35, e)*0.20;
  dens = clamp(dens - inner*smoothstep(0.35,0.65,n2), 0.0, 1.0);
  // it tears open from the rim inwards
  if (open > 0.0) dens *= smoothstep(open*1.5 - 0.28, open*1.5 + 0.08, n*0.6 + n2*0.5);
  dens *= 0.12 + 0.88*smoothstep(16.0, 58.0, length((w - me)*vec2(1.0, 1.25)) + (n - 0.5)*26.0);
  float a = floor(dens*4.0 + by*0.98)/4.0;
  if (a <= 0.02) discard;
  float tone = n2*0.75 + n*0.45 - 0.08 + (1.0 - smoothstep(0.9, 1.25, e))*0.04;
  tone += e2.y*-0.06;
  float lv = clamp((tone - 0.28)/0.46, 0.0, 0.999)*4.0; lv = floor(lv + by*0.75 - 0.2);
  vec3 c = lv < 0.5 ? cA : lv < 1.5 ? cB : lv < 2.5 ? cC : cD;
  if (foam > 0.0) { // racing water: foam pulled into arcs
    float arc = noise(vec2(e*26.0 + n*3.0, atan(e2.y, e2.x)*3.0*0.0 + fbm(q*0.03)*7.0));
    if (arc > 0.66 && e > 0.55) c = mix(c, cD, 0.8);
  }
  if (spark > 0.5) {
    float sz = spark > 2.5 ? 7.0 : 10.0; vec2 mv = spark < 1.5 ? vec2(sin(time+w.y*0.05)*2.0, time*26.0) : spark > 2.5 ? vec2(time*18.0, -time*22.0) : vec2(0.0);
    vec2 g = floor((w + mv)/sz); float h = hash(g); vec2 l = floor(w + mv - g*sz - vec2(hash(g+3.0), hash(g+5.0))*(sz-2.0));
    if (h > 0.72 && l.x >= 0.0 && l.y >= 0.0 && l.x + l.y < (h > 0.93 ? 2.0 : 1.0)) { float tw = spark > 1.5 && spark < 2.5 ? 0.5+0.5*sin(time*3.0 + h*90.0) : 1.0; c = mix(c, spark < 1.5 ? vec3(1.0,0.62,0.20) : vec3(1.0,0.98,0.90), tw); }
  }
  finalColor = vec4(c, min(1.0, a) * (e < 0.8 ? 0.97 : 1.0));
}";
}
