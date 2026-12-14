// Shared lighting helpers for world.glsl and sprite.glsl (fragment stage only, but the noise is for both).
// Needs uniforms Cascade0..2, ShadowBias, ShadowParams, CameraPos, SunDir, SunColor, FogColor, FogParams, Field, Look and the ShadowMap sampler.
// Field: x = 1 / ground-map size in metres, y = ground map on (1), z = cloud shadow strength, w = wetness.
// Look: x = snow cover, y = close-up ground detail on (1), z = night (0 day .. 1 full night), w = rain.

// Cheap value noise (docs/archive/VISUALS.md V4): mottled ground, patches, puddles, cloud shadows.
float Hash2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float Noise2(vec2 p)
{
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(Hash2(i), Hash2(i + vec2(1.0, 0.0)), f.x), mix(Hash2(i + vec2(0.0, 1.0)), Hash2(i + vec2(1.0, 1.0)), f.x), f.y);
}

#ifdef FRAGMENT

// Shadows of clouds drifting over the land with the wind: 1 = in sun.
float CloudAt(vec3 world)
{
    if (Field.z <= 0.0) return 1.0;
    vec2 p = world.xz * 0.011 + Wind.xy * Time * 0.018;
    float n = Noise2(p) * 0.65 + Noise2(p * 2.3 + 7.0) * 0.35;
    return 1.0 - Field.z * smoothstep(0.48, 0.72, n);
}

// Fraction of sunlight reaching `world` (1 = lit): a 3x3 percentage-closer filter over the sun's shadow map.
// The map holds three cascades in a row (near, middle, far); the finest one that covers the point is used.
// ShadowParams: x = texel size within a cascade, z = enabled. ShadowBias: depth bias of each cascade.
// The shadow map was rendered into a render target, which MonoGame's GL path stores upside down: hence 0.5 - 0.5 y.
float ShadowTap(vec2 uv, float cascade, float d)
{
    return step(d, texture2D(ShadowMap, vec2((clamp(uv.x, 0.0, 1.0) + cascade) / 3.0, uv.y)).r);
}

float ShadowAt(vec3 world)
{
    if (ShadowParams.z < 0.5) return 1.0;
    float cascade = 0.0, bias = ShadowBias.x;
    vec3 c = (vec4(world, 1.0) * Cascade0).xyz; // orthographic: w is 1
    if (max(abs(c.x), abs(c.y)) > 0.97) { cascade = 1.0; bias = ShadowBias.y; c = (vec4(world, 1.0) * Cascade1).xyz; }
    if (max(abs(c.x), abs(c.y)) > 0.97) { cascade = 2.0; bias = ShadowBias.z; c = (vec4(world, 1.0) * Cascade2).xyz; }
    float edge = max(abs(c.x), abs(c.y));
    if (edge > 1.0 || c.z > 1.0) return 1.0;
    vec2 uv = vec2(c.x * 0.5 + 0.5, 0.5 - c.y * 0.5);
    float d = c.z - bias;
    // A continuous 3x3 tent filter (9 taps) weighted by sub-texel position, smooth across texels without stepping.
    float penumbra = ShadowParams.x * 1.35;
    vec2 tc = uv / ShadowParams.x;
    vec2 f = fract(tc) - 0.5;
    vec2 base = (floor(tc) + 0.5) * ShadowParams.x;
    float s = 0.0;
    for (int i = -1; i <= 1; i++)
    {
        float wx = i == 0 ? 1.0 : (i < 0 ? 0.5 - f.x : 0.5 + f.x);
        for (int j = -1; j <= 1; j++)
        {
            float wy = j == 0 ? 1.0 : (j < 0 ? 0.5 - f.y : 0.5 + f.y);
            s += ShadowTap(base + vec2(float(i), float(j)) * penumbra, cascade, d) * wx * wy;
        }
    }
    s *= 0.25;
    return cascade > 1.5 ? mix(s, 1.0, smoothstep(0.85, 1.0, edge)) : s; // fade out only at the last map's edge
}

// Light from a besieged town's torches (Torch: x = the row's z, y = its height, z = strength, w = spacing): the nearest
// torch on the row, flickering, falling off with distance. The row is fixed, so there is no list of lights.
// Torches carried in a night battle (BattleScreen.Torches.cs): warm pools in the blue.
float OneLamp(vec3 w, vec4 l, vec3 normal)
{
    if (l.w <= 0.0) return 0.0;
    vec3 d = w - l.xyz;
    float d2 = dot(d, d);
    // A little wrap keeps faces readable. A zero normal preserves the flat sprite and ground lighting.
    float facing = dot(normal, -d) * inversesqrt(max(0.01, d2));
    float weight = mix(1.0, 0.25 + 0.75 * max(facing, 0.0), dot(normal, normal));
    return weight * l.w / (d2 + 3.0) * (1.0 - smoothstep(90.0, 256.0, d2));
}
// Firefly swarms: small yellow-green pools, gone by four times FlyReach.
float OneFly(vec3 w, vec4 l)
{
    if (l.w <= 0.0) return 0.0;
    vec3 d = w - l.xyz;
    float k = dot(d, d) / (FlyReach * FlyReach);
    return l.w / (1.0 + k * 0.35) * (1.0 - smoothstep(4.0, 16.0, k));
}
vec3 FlyLight(vec3 w)
{
    if (Fly0.w <= 0.0) return vec3(0.0);
    float s = OneFly(w, Fly0) + OneFly(w, Fly1) + OneFly(w, Fly2) + OneFly(w, Fly3) + OneFly(w, Fly4) + OneFly(w, Fly5)
            + OneFly(w, Fly6) + OneFly(w, Fly7) + OneFly(w, Fly8) + OneFly(w, Fly9) + OneFly(w, Fly10) + OneFly(w, Fly11);
    return vec3(0.62, 0.9, 0.2) * min(s, 1.3);
}
vec3 LampLight(vec3 w, vec3 normal)
{
    vec3 res = FlyLight(w);
    if (Lamp0.w <= 0.0) return res;
    float s = OneLamp(w, Lamp0, normal) + OneLamp(w, Lamp1, normal) + OneLamp(w, Lamp2, normal) + OneLamp(w, Lamp3, normal)
            + OneLamp(w, Lamp4, normal) + OneLamp(w, Lamp5, normal) + OneLamp(w, Lamp6, normal) + OneLamp(w, Lamp7, normal);
    return vec3(1.05, 0.48, 0.15) * min(s * 9.0, 1.1) + res;
}

vec3 TorchLight(vec3 w, vec3 normal)
{
    if (Torch.z <= 0.0) return LampLight(w, normal);
    float x = floor(w.x / Torch.w + 0.5) * Torch.w;
    if (abs(x) > 240.5) return LampLight(w, normal);
    vec3 d = w - vec3(x, Torch.y, Torch.x);
    float d2 = dot(d, d);
    float flick = 0.86 + 0.14 * sin(Time * 13.0 + x * 1.7) * sin(Time * 7.3 + x * 0.6);
    return LampLight(w, normal) + vec3(1.05, 0.54, 0.22) * Torch.z * flick * 8.5 / (d2 + 2.6) * (1.0 - smoothstep(60.0, 160.0, d2));
}

// Moving lights (docs/archive/SPECTACLE.md S1): up to four a frame, picked by the battle screen (a smite's pillar, a bolt, fire,
// a Transcendent captain). Glow: xyz = place, w = strength (negative takes light away: the Black Flame). GlowCol: rgb =
// colour, w = reach in metres; the light falls off smoothly and is gone by three times the reach.
vec3 LampLight(vec3 w) { return LampLight(w, vec3(0.0)); }
vec3 TorchLight(vec3 w) { return TorchLight(w, vec3(0.0)); }

vec3 OneGlow(vec3 w, vec4 g, vec4 c)
{
    if (g.w == 0.0) return vec3(0.0);
    vec3 d = w - g.xyz;
    float k = dot(d, d) / (c.w * c.w);
    return c.rgb * g.w / (1.0 + k * 6.0) * (1.0 - smoothstep(2.0, 9.0, k));
}
vec3 GlowLight(vec3 w)
{
    if (Glow0.w == 0.0) return vec3(0.0);
    return OneGlow(w, Glow0, GlowCol0) + OneGlow(w, Glow1, GlowCol1) + OneGlow(w, Glow2, GlowCol2) + OneGlow(w, Glow3, GlowCol3);
}

// Dressed stone: courses 0.55 m high of blocks 1.1 m long, alternate courses offset, darker mortar, each block its own
// shade, and rain streaks down the face; fades to plain far away (the lines would shimmer).
float Masonry(vec3 w, vec3 n, float dist)
{
    vec2 p = abs(n.y) > 0.7 ? w.xz : abs(n.x) > abs(n.z) ? vec2(w.z, w.y) : vec2(w.x, w.y);
    float row = floor(p.y / 0.55);
    float u = p.x / 1.1 + row * 0.5;
    vec2 f = vec2(fract(u) * 1.1, fract(p.y / 0.55) * 0.55);
    float mortar = min(min(f.x, 1.1 - f.x), min(f.y, 0.55 - f.y));
    float shade = (0.78 + Hash2(vec2(floor(u), row)) * 0.30) * mix(0.45, 1.0, smoothstep(0.02, 0.065, mortar));
    shade *= 0.86 + 0.14 * Noise2(vec2(w.x * 0.9 + w.z * 0.9, w.y * 0.12));
    return mix(shade, 0.95, smoothstep(80.0, 200.0, dist));
}

// The sky along `r`, as still water gives it back: the same gradient, clouds and sun as sky.glsl, cheaper.
vec3 SkyMirror(vec3 r)
{
    float h = max(r.y, 0.0);
    float night = Look.z;
    vec3 col = mix(FogColor, Zenith, pow(h, 0.5));
    vec2 uv = r.xz / (h + 0.12) * 0.9 + Time * vec2(0.006, 0.002);
    float n = Noise2(uv * 1.4) * 0.55 + Noise2(uv * 2.9) * 0.3 + Noise2(uv * 6.1) * 0.15;
    col = mix(col, mix(vec3(1.0, 0.99, 0.96), FogColor, night), smoothstep(0.52, 0.8, n) * 0.8 * smoothstep(0.0, 0.18, h) * (1.0 - night * 0.7));
    float sd = max(dot(r, -SunDir), 0.0);
    col += SunColor * (pow(sd, 12.0) * 0.35 + pow(sd, 120.0) * mix(0.8, 2.2, night));
    // The far bank: low reflections near the horizon are land, not sky.
    return mix(col * vec3(0.32, 0.4, 0.34), col, smoothstep(0.02, 0.14, h));
}

// Height of the moving water at a point (metres of noise space): two crossing swells and a fine chop.
float Waves(vec2 p, float chop)
{
    float h = Noise2(p * 0.9 + vec2(Time * 0.55, Time * 0.31)) * 0.55;
    h += Noise2(p * 2.1 - vec2(Time * 0.43, -Time * 0.74)) * 0.3;
    h += Noise2(p * 5.3 + vec2(-Time * 1.1, Time * 0.9)) * 0.15 * chop;
    return h;
}

// Distance fog, thinner on high ground, tinted warm toward the sun.
// FogParams: x = start, y = end, z = how much fog remains 40 m up.
// MapFog: xy = active map focus on the ground, z = inner radius (clear), w = outer radius (full mist; 0 = off).
vec3 Fog(vec3 col, vec3 world)
{
    vec3 v = world - CameraPos;
    float d = length(v);
    float f = clamp((d - FogParams.x) / max(FogParams.y - FogParams.x, 1.0), 0.0, 1.0);
    f = f * f * (3.0 - 2.0 * f);
    float fDist = f * mix(1.0, FogParams.z, clamp(world.y / 40.0, 0.0, 1.0));
    fDist = mix(fDist, f, smoothstep(0.75, 1.0, f)); // let tall peaks finish fading before the far clip plane
    float edge = 0.0;
    if (MapFog.w > 0.0)
    {
        float r = length(world.xz - MapFog.xy);
        vec2 wp = world.xz * 0.012 + Wind.xy * Time * 0.012;
        float billow = (Noise2(wp) * 0.65 + Noise2(wp * 2.4 + vec2(5.3, 1.7)) * 0.35) - 0.5;
        float span = max(MapFog.w - MapFog.z, 1.0);
        edge = clamp((r + billow * span * 0.34 - MapFog.z) / span, 0.0, 1.0);
        edge = edge * edge * (3.0 - 2.0 * edge);
        edge = clamp(edge * (0.88 + 0.24 * Noise2(wp * 1.6 + vec2(11.1, 3.7))), 0.0, 1.0);
    }
    float fogAmt = max(fDist, edge);
    // The country beyond a battlefield (World.Horizon.cs) keeps its shape: out there the haze stops short of the sky's white.
    float far = Field.y > 0.5 ? smoothstep(120.0, 320.0, max(abs(world.x), abs(world.z))) : 0.0;
    fogAmt = mix(fogAmt, min(fogAmt, 0.5), far); // eased in from well inside the edge: no pale rim where the haze changes
    float sun = pow(max(dot(v / max(d, 0.001), -SunDir), 0.0), 8.0);
    vec3 nightTint = mix(FogColor, SkyColor * 0.85, Look.z * 0.35);
    vec3 mistCol = mix(FogColor, nightTint * 0.94 + SkyColor * 0.12, edge * 0.65) + SunColor * sun * 0.28;
    // Air between: a thin haze from near by, blue away from the sun and gold toward it.
    float toward = pow(max(dot(v / max(d, 0.001), -SunDir), 0.0), 3.0);
    float air = (1.0 - exp(-max(d - mix(80.0, 25.0, Look.z), 0.0) * mix(0.0014, 0.004, Look.z))) // moon mist lies nearer and thicker
         * (MapFog.w > 0.0 ? 0.0 : 1.0);
    col = mix(col, mix(SkyColor * vec3(0.8, 0.98, 1.25), SunColor * mix(vec3(0.85, 0.66, 0.46), vec3(0.55, 0.62, 0.72), Look.z), toward), air * mix(0.39, 0.27, Look.z));
    return mix(col, mix(mistCol, mistCol * vec3(0.76, 0.82, 0.84), far), fogAmt);
}

#endif
