// Full-screen pass over the HDR scene: FXAA (the game runs without MSAA), glow and sun shafts (bloom.glsl), filmic curve,
// colour grade, vignette.
// Grade: x = saturation, y = contrast, z = vignette strength, w = FXAA on (1) / off (0). Texel = 1 / screen size.
// Tint: rgb = the light's colour grade by hour and weather (1,1,1 = none), w unused.
// Awe (docs/archive/SPECTACLE.md S1): colour drains outside a circle: xy = its centre (uv), z = radius (in screen heights), w = amount.
// Smear: motion blur, the screen distance (uv) to average along. Bright: the player's brightness.
// Time: seconds, for the shimmer. Awe.z < 0 drains inside the circle (a dread). Warp: the Black Flame at the screen's edge.
// Shock: bent air running out from a blow: xy = centre (uv), z = radius (in screen heights), w = strength.
// Moment: x = letterbox bars (fraction of the height each), y = heat shimmer strength, z = white flash, w = shimmer top (uv y).
// Immersion: x = concussion edge blur/chromatic split, y = low-HP/daze colour drain, z = gallop radial speed blur, w = sun/fire lens warmth.
varying vec2 vUV;

#ifdef VERTEX
attribute vec4 aPos;
attribute vec2 aUV;

void main()
{
    vUV = aUV;
    gl_Position = vec4(aPos.xy, 0.0, 1.0);
    FIXUP_POSITION
}
#endif

#ifdef FRAGMENT
const vec3 Luma = vec3(0.299, 0.587, 0.114);

// FXAA in its compact "console" form (after Timothy Lottes): blur only along detected edges.
vec3 Fxaa(vec2 uv)
{
    vec2 px = Texel;
    vec3 nw = texture2D(Scene, uv + vec2(-1.0, -1.0) * px).rgb;
    vec3 ne = texture2D(Scene, uv + vec2(1.0, -1.0) * px).rgb;
    vec3 sw = texture2D(Scene, uv + vec2(-1.0, 1.0) * px).rgb;
    vec3 se = texture2D(Scene, uv + vec2(1.0, 1.0) * px).rgb;
    vec3 m = texture2D(Scene, uv).rgb;
    float lNW = dot(nw, Luma), lNE = dot(ne, Luma), lSW = dot(sw, Luma), lSE = dot(se, Luma), lM = dot(m, Luma);
    float lMin = min(lM, min(min(lNW, lNE), min(lSW, lSE)));
    float lMax = max(lM, max(max(lNW, lNE), max(lSW, lSE)));
    vec2 dir = vec2(-((lNW + lNE) - (lSW + lSE)), (lNW + lSW) - (lNE + lSE));
    float reduce = max((lNW + lNE + lSW + lSE) * 0.03125, 1.0 / 128.0);
    float rcp = 1.0 / (min(abs(dir.x), abs(dir.y)) + reduce);
    dir = clamp(dir * rcp, vec2(-8.0), vec2(8.0)) * px;
    vec3 a = 0.5 * (texture2D(Scene, uv + dir * (1.0 / 3.0 - 0.5)).rgb + texture2D(Scene, uv + dir * (2.0 / 3.0 - 0.5)).rgb);
    vec3 b = a * 0.5 + 0.25 * (texture2D(Scene, uv - dir * 0.5).rgb + texture2D(Scene, uv + dir * 0.5).rgb);
    float lB = dot(b, Luma);
    return (lB < lMin || lB > lMax) ? a : b;
}

// Is this a man's pixel, his ink outline, or the ground beside it? Those stay as hard as they were drawn. The FXAA taps reach
// four screen pixels, so the ring is two art pixels wide (the outline is the first). Men.a = a man's depth, 0 where there is none.
bool NearMen(vec2 uv)
{
    if (MenTexel.x <= 0.0) return false;
    float m = texture2D(Men, uv).a;
    for (int i = 0; i < 8; i++)
    {
        float a = float(i) * 0.7854;
        vec2 o = floor(vec2(cos(a), sin(a)) * 1.5 + 0.5) * MenTexel;
        m = max(m, max(texture2D(Men, uv + o).a, texture2D(Men, uv + o * 2.0).a));
    }
    return m > 0.005;
}

// HDR to screen: a filmic curve (Narkowicz's ACES fit) with deep shadows, rich middles and highlights that roll off
// to white instead of clipping. Glare: x = glow strength, y = sun-shaft strength, z = exposure.
vec3 Filmic(vec3 x)
{
    x = max(x * Glare.z, 0.0);
    return clamp((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14), 0.0, 1.0);
}

void main()
{
    if (vUV.y < Moment.x || vUV.y > 1.0 - Moment.x) { gl_FragColor = vec4(0.0, 0.0, 0.0, 1.0); return; } // the beat's bars
    vec2 uv = vUV;
    if (Moment.y > 0.0) // heat over fire: the air wavers, more toward the bottom of the screen
    {
        float rise = smoothstep(Moment.w - 0.25, Moment.w + 0.2, uv.y);
        uv.x += sin(uv.y * 90.0 + uv.x * 13.0 - Time * 7.0) * 0.0025 * Moment.y * rise;
    }
    if (Shock.w > 0.0)
    {
        vec2 d = vec2((uv.x - Shock.x) * (Texel.y / Texel.x), uv.y - Shock.y);
        float l = length(d), band = 1.0 - smoothstep(0.0, 0.07, abs(l - Shock.z));
        uv -= vec2(d.x * (Texel.x / Texel.y), d.y) / max(l, 0.001) * band * Shock.w * 0.035;
    }
    vec3 col = Grade.w > 0.5 && !NearMen(uv) ? Fxaa(uv) : texture2D(Scene, uv).rgb;
    if (dot(Smear, Smear) > 0.0) // the head turns: average along the way the picture moved
    {
        col = vec3(0.0);
        for (int i = 0; i < 9; i++) col += texture2D(Scene, clamp(uv + Smear * (float(i) / 8.0 - 0.5), vec2(0.0), vec2(1.0))).rgb;
        col /= 9.0;
    }
    // Peripheral immersion optics: concussion daze chromatic/edge blur & gallop radial speed focus (center stays razor sharp).
    vec2 rad = uv - 0.5;
    float edgeMask = smoothstep(0.26, 0.72, length(rad * vec2(1.25, 1.0)));
    if (Immersion.x > 0.01 && edgeMask > 0.01)
    {
        vec2 off = rad * (Immersion.x * edgeMask * 0.014);
        vec3 blur = (texture2D(Scene, clamp(uv + off, vec2(0.0), vec2(1.0))).rgb
            + texture2D(Scene, clamp(uv - off, vec2(0.0), vec2(1.0))).rgb) * 0.5;
        // Subtle red/blue impact fringe on the outer rim
        float rCh = texture2D(Scene, clamp(uv + off * 0.85, vec2(0.0), vec2(1.0))).r;
        float bCh = texture2D(Scene, clamp(uv - off * 0.85, vec2(0.0), vec2(1.0))).b;
        vec3 dazed = mix(blur, vec3(rCh, blur.g, bCh), 0.45);
        col = mix(col, dazed, clamp(Immersion.x * edgeMask * 0.85, 0.0, 0.75));
    }
    if (Immersion.z > 0.01 && edgeMask > 0.01)
    {
        vec2 stepDir = rad * (Immersion.z * edgeMask * 0.016);
        vec3 rush = col * 0.4
            + texture2D(Scene, clamp(uv - stepDir * 0.5, vec2(0.0), vec2(1.0))).rgb * 0.35
            + texture2D(Scene, clamp(uv - stepDir, vec2(0.0), vec2(1.0))).rgb * 0.25;
        col = mix(col, rush, clamp(Immersion.z * edgeMask * 0.72, 0.0, 0.6));
    }
    col += texture2D(BloomTex, vUV).rgb * Glare.x;
    col += texture2D(ShaftTex, vUV).rgb * SunColor * Glare.y;
    if (Immersion.w > 0.01)
    {
        // Soft warm golden sun/fire lens veil breathing across the upper & outer frame
        float warmMask = clamp(0.35 + 0.65 * edgeMask + 0.35 * (1.0 - vUV.y), 0.0, 1.0);
        col += vec3(0.24, 0.14, 0.04) * (Immersion.w * warmMask * 0.55);
    }
    col *= mix(vec3(1.0), Tint.rgb, 0.6);
    col = Filmic(col);
    col = mix(vec3(dot(col, Luma)), col, 1.16); // the curve greys the colours a little: give them back
    float l = dot(col, Luma);
    float sat = Grade.x * (1.0 - clamp(Immersion.y * 0.52, 0.0, 0.52));
    col = mix(vec3(l), col, sat);
    col = (col - 0.5) * Grade.y + 0.5;
    // Split tone: warm highlights, cool shadows (the same idea as the sprite ramps).
    col += vec3(0.035, 0.018, -0.02) * smoothstep(0.45, 1.0, l) + vec3(-0.02, 0.0, 0.03) * (1.0 - smoothstep(0.0, 0.45, l));
    vec2 c = (vUV - 0.5) * vec2(1.3, 1.0);
    col *= 1.0 - Grade.z * smoothstep(0.35, 0.95, length(c));
    if (Awe.w > 0.0)
    {
        vec2 d = vec2((vUV.x - Awe.x) * (Texel.y / Texel.x), vUV.y - Awe.y); // in screen heights, so the circle is round
        float r = abs(Awe.z), outside = smoothstep(r * 0.7, r * 1.3, length(d));
        if (Awe.z < 0.0) outside = 1.0 - outside; // a dread: the colour drains from inside the circle instead
        float g = dot(col, Luma);
        col = mix(col, vec3(g) * vec3(0.92, 0.95, 1.0), Awe.w * outside * 0.82); // a trace of colour stays: men still read by side
        if (Awe.z > 0.0) col *= 1.0 + vec3(0.1, 0.07, 0.02) * Awe.w * (1.0 - outside); // the one who matters stands in warm light
    }
    if (Warp > 0.0) // the Black Flame: the edges of the world burn dark and waver
    {
        float e = smoothstep(0.28, 0.85, length(c) + sin(vUV.y * 23.0 + Time * 3.0) * 0.04 * Warp);
        col = mix(col, vec3(0.16, 0.04, 0.22) * (0.6 + 0.4 * sin(Time * 5.0 + vUV.x * 9.0)), e * Warp * 0.85);
    }
    col = pow(max(col, vec3(0.0)), vec3(1.0 / Bright)); // lifts or sinks the middle tones, black and white stay
    col = mix(col, vec3(1.0), Moment.z);
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
}
#endif
