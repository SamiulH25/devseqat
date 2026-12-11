// Spell effects (Vfx.cs): every flame, bolt, rune, crack and dome is shaped here from noise, so nothing needs a texture.
// UV is -1..1 across the shape. Data: x = age 0..1, y = seed 0..1, z = brightness (over 1 feeds the bloom), w = kind.
// Output is premultiplied (BlendState.AlphaBlend): alpha 0 adds light, alpha 1 covers. UV is snapped to the art pixel grid.
varying vec4 vColor;
varying vec2 vUV;
varying vec4 vData;

#ifdef VERTEX
attribute vec4 aPos;
attribute vec4 aColor;
attribute vec2 aUV;
attribute vec4 aData;

void main()
{
    vColor = aColor;
    vUV = aUV;
    vData = aData;
    gl_Position = aPos * ViewProj;
    FIXUP_POSITION
}
#endif

#ifdef FRAGMENT
float Hash(vec2 p) { p = fract(p * vec2(123.34, 345.45)); p += dot(p, p + 34.345); return fract(p.x * p.y); }
float Noise(vec2 p)
{
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(Hash(i), Hash(i + vec2(1.0, 0.0)), f.x), mix(Hash(i + vec2(0.0, 1.0)), Hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float Fbm(vec2 p) { return Noise(p) * 0.55 + Noise(p * 2.13 + 7.3) * 0.3 + Noise(p * 4.41 + 3.1) * 0.15; }
// Zero radius occurs on the first frame of expanding spells.
float Falloff(float inner, float outer, float d)
{
    return outer > inner ? 1.0 - smoothstep(inner, outer, d) : 0.0;
}

float Band(float d, float w) { return 1.0 - smoothstep(0.0, w, abs(d)); }

void main()
{
    vec2 texel = max(fwidth(vUV) * Pixel, vec2(1e-4));
    vec2 uv = (floor(vUV / texel) + 0.5) * texel;
    float age = vData.x, seed = vData.y * 61.0, bright = vData.z;
    int kind = int(vData.w + 0.5);
    float white = 1.0; // how much of its white a shape keeps
    if (kind >= 32) { kind -= 32; white = 0.15; if (bright > 1.0) bright = 1.0 + (bright - 1.0) * 0.3; }
    float r = length(uv), ang = atan(uv.y, uv.x);
    vec3 col = vColor.rgb;
    float a = 0.0, cover = 0.0; // a = how much of the shape is here, cover = how much it hides what is behind

    if (kind == 0) // glow: a hot core in a wide halo
    {
        float h = max(0.0, 1.0 - r);
        a = h * h * 0.7 + Falloff(0.0, 0.35, r) * 0.8;
        col = mix(col, vec3(1.0), (Falloff(0.0, 0.3, r) * 0.75) * white);
    }
    else if (kind == 1) // spark: a streak along u with a bright head
    {
        a = max(0.0, 1.0 - abs(uv.y)) * smoothstep(-1.0, 0.4, uv.x) * Falloff(0.75, 1.0, uv.x);
        col = mix(col, vec3(1.0), (smoothstep(0.2, 0.9, uv.x) * 0.8) * white);
    }
    else if (kind == 2) // flame: a torn tongue that burns from white through its colour to deep red
    {
        vec2 q = vec2(uv.x * 1.5, uv.y * 0.9);
        float n = Fbm(vec2(uv.x * 2.6 + seed, uv.y * 2.0 - Time * 3.4));
        float width = mix(0.95, 0.15, smoothstep(-0.7, 1.0, uv.y));
        float shape = 1.0 - length(vec2(q.x / width + (n - 0.5) * 0.9 * (uv.y + 0.7), max(0.0, q.y + 0.25) * 0.75 + min(0.0, q.y + 0.25) * 1.5));
        float heat = shape + (n - 0.5) * 1.5 - age * 0.8;
        a = smoothstep(0.02, 0.18, heat);
        col = mix(col * vec3(0.55, 0.16, 0.06), col, smoothstep(0.1, 0.4, heat));
        col = mix(col, vec3(1.0, 0.95, 0.65), (smoothstep(0.45, 0.8, heat)) * white);
        cover = a * 0.35;
    }
    else if (kind == 3) // smoke: a lumpy cloud, lit from above, eaten away as it ages
    {
        float n = Fbm(uv * 2.1 + seed + vec2(0.0, -Time * 0.35));
        float d = 1.0 - r + (n - 0.5) * 1.1;
        a = smoothstep(age * 0.75, age * 0.75 + 0.45, d);
        float lit = Fbm(uv * 2.1 + seed + vec2(0.0, -Time * 0.35 - 0.35));
        col *= 0.78 + clamp((n - lit) * 2.2, -0.25, 0.55) + uv.y * 0.18;
        cover = a * 0.72;
    }
    else if (kind == 4) // shock ring on the ground
    {
        float n = Fbm(vec2(ang * 5.0 + seed, Time * 2.0));
        float front = 0.9 + (n - 0.5) * 0.12;
        a = Band(r - front, 0.09) + smoothstep(0.35, front, r) * step(r, front) * 0.35 * n;
        col = mix(col, vec3(1.0), (Band(r - front, 0.04) * 0.6) * white);
    }
    else if (kind == 5) // rune circle: rings, a star and a band of marks, drawn round as it is born
    {
        float turn = ang + Time * 0.35;
        float lines = Band(r - 0.96, 0.025) + Band(r - 0.84, 0.018) + Band(r - 0.52, 0.02) + Band(r - 0.22, 0.016);
        float sides = 3.0 + floor(mod(seed, 4.0));
        float seg = 6.28318 / sides;
        float poly = r * cos(mod(ang - Time * 0.25, seg) - seg * 0.5);
        float poly2 = r * cos(mod(ang - Time * 0.25 + seg * 0.5, seg) - seg * 0.5);
        lines += (Band(poly - 0.52, 0.016) + Band(poly2 - 0.52, 0.016)) * step(r, 0.84);
        vec2 cell = vec2(floor(turn / 6.28318 * 26.0), floor((r - 0.855) / 0.03));
        float inCell = step(0.855, r) * step(r, 0.945) * step(0.18, fract(turn / 6.28318 * 26.0)) * step(fract(turn / 6.28318 * 26.0), 0.82);
        lines += inCell * step(0.5, Hash(cell + seed)) * 0.9;
        lines += Band(sin(ang * sides * 2.0 - Time * 0.5), 0.07) * step(0.55, r) * step(r, 0.82) * 0.7;
        float drawn = step(fract((ang + 3.14159) / 6.28318), clamp(age * 6.0, 0.0, 1.0));
        a = (min(lines, 1.0) + Falloff(0.0, 1.0, r) * 0.1) * drawn * step(r, 1.0);
        col = mix(col, vec3(1.0), (min(lines, 1.0) * 0.25) * white);
    }
    else if (kind == 6) // shaft of light: u across, v up, streaks running down it
    {
        float side = max(0.0, 1.0 - abs(uv.x));
        float streak = Fbm(vec2(uv.x * 5.0 + seed, uv.y * 1.2 + Time * 3.0));
        a = (side * side * (0.35 + streak * 0.8) + Falloff(0.0, 0.3, abs(uv.x)) * 0.5) * Falloff(0.45, 1.0, uv.y);
        col = mix(col, vec3(1.0), (Falloff(0.0, 0.35, abs(uv.x)) * 0.7) * white);
    }
    else if (kind == 7) // bolt: a white core in a coloured sheath, v across
    {
        float d = abs(uv.y);
        a = Falloff(0.1, 1.0, d) * 0.5 + Falloff(0.14, 0.34, d);
        col = mix(col, vec3(1.0), (Falloff(0.1, 0.34, d) * clamp(bright - 1.0, 0.0, 1.0)) * white); // dim strips are solid things, not light
        if (bright <= 1.0) { col *= 1.25 - d * 0.7; cover = a; a = step(0.05, a); cover = a; }
    }
    else if (kind == 8) // shard: a hard chip of stone or ice, one face lit
    {
        float k = 1.0 - (abs(uv.x) * (1.0 + 0.5 * Hash(vec2(seed, 1.0))) + abs(uv.y) * (0.8 + 0.5 * Hash(vec2(seed, 2.0))));
        a = step(0.0, k);
        col *= uv.x + uv.y > 0.0 ? 1.25 : 0.7;
        cover = a;
    }
    else if (kind == 9) // wisp: a curling strip, u along (1 = head), v across
    {
        float wave = sin(uv.x * 6.0 - Time * 7.0 + seed) * 0.28 * (1.0 - uv.x * 0.5 - 0.5);
        float d = abs(uv.y - wave);
        float taper = smoothstep(-1.0, 0.7, uv.x);
        a = Falloff(0.0, taper * 0.75, d) * Falloff(0.8, 1.0, uv.x) * (0.55 + Fbm(vec2(uv.x * 3.0 - Time * 4.0, uv.y * 3.0 + seed)));
        col = mix(col, vec3(1.0), (Falloff(0.0, 0.18, d) * taper * 0.35) * white);
    }
    else if (kind == 10) // dome: u round (-1..1), v from rim to crown; a lattice that shines at the rim
    {
        vec2 g = vec2(uv.x * 13.0 + Time * 0.4, (uv.y * 0.5 + 0.5) * 8.0);
        g.x += step(1.0, mod(g.y, 2.0)) * 0.5;
        vec2 f = fract(g) - 0.5;
        float hex = max(abs(f.y) * 1.1 + abs(f.x) * 0.55, abs(f.x));
        float edge = smoothstep(0.36, 0.5, hex);
        float pulse = pow(Noise(floor(g) + floor(Time * 3.0) * 0.37 + seed), 6.0);
        float rim = pow(abs(bright > 0.0 ? vData.x : 0.0), 2.0); // facing, from the builder
        a = edge * 0.12 + pulse * 0.3 * edge + rim * 0.6 + Band(uv.y + 0.96, 0.05);
        a *= clamp(vColor.a, 0.0, 1.0);
    }
    else if (kind == 11) // cracks in the ground, lit from beneath, spreading from the middle
    {
        float n = Fbm(uv * 3.0 + seed);
        float arms = 7.0;
        float wob = (Fbm(vec2(r * 5.0 + seed, ang)) - 0.5) * 1.5;
        float d = abs(sin((ang + wob) * arms * 0.5)) * r;
        float branch = abs(Fbm(uv * 4.5 + seed * 2.0) - 0.5);
        float reach = clamp(age * 5.0, 0.0, 1.0) * (0.75 + n * 0.35);
        float crack = max(Falloff(0.0, 0.07 * (1.0 - r) + 0.012, d), Falloff(0.0, 0.028, branch) * 0.8) * step(r, reach);
        float heat = 1.0 - smoothstep(0.35, 1.0, age);
        a = crack + Falloff(0.0, reach, r) * 0.22 * heat;
        cover = crack * (1.0 - heat) * 0.8;
        col = mix(vec3(0.03, 0.02, 0.02), col, heat);
        bright = mix(1.0, bright, heat);
    }
    else if (kind == 12) // mote: a small hard diamond with a soft skirt
    {
        float d = abs(uv.x) + abs(uv.y);
        a = step(d, 0.55) + max(0.0, 1.0 - d) * 0.35;
        col = mix(col, vec3(1.0), (step(d, 0.25) * 0.7) * white);
    }
    else if (kind == 13) // a pool: mud or shadow lying on the ground, bubbling
    {
        float n = Fbm(uv * 2.6 + seed);
        float grow = clamp(age * 5.0, 0.0, 1.0) * (1.0 - smoothstep(0.85, 1.0, age));
        float d = 1.0 - r + (n - 0.5) * 0.7 - (1.0 - grow);
        a = smoothstep(0.0, 0.1, d) * Falloff(0.86, 1.0, r); // never to the quad's corners
        vec2 b = uv * 6.0 + seed;
        vec2 id = floor(b), f = fract(b) - 0.5;
        float life = fract(Time * (0.5 + Hash(id) * 0.7) + Hash(id + 3.0));
        float bubble = Band(length(f) - life * 0.4, 0.09) * step(0.6, Hash(id + 9.0)) * (1.0 - life);
        float swirl = Fbm(uv * 3.0 + vec2(sin(Time * 0.4), cos(Time * 0.3)));
        col = col * (0.55 + swirl * 0.8) + col * (bubble * 2.2 + Band(d - 0.07, 0.07) * 1.1);
        cover = a * 0.92;
    }
    else if (kind == 14) // a bank of fog: very soft, very ragged
    {
        float n = Fbm(uv * 1.7 + seed + vec2(Time * 0.12, 0.0));
        a = smoothstep(0.05, 0.85, 1.0 - r + (n - 0.5) * 1.2) * smoothstep(-0.9, -0.2, uv.y); // soft underneath: no cut line
        float lit = Fbm(uv * 1.7 + seed + vec2(Time * 0.12, -0.3));
        col *= 0.8 + clamp((n - lit) * 1.8, -0.2, 0.35) + uv.y * 0.24;
        cover = a * 0.7;
    }
    else if (kind == 15) // ray: a wedge of light from a centre, u out, v across
    {
        float out_ = uv.x * 0.5 + 0.5;
        a = Falloff(0.0, out_ * 0.9 + 0.1, abs(uv.y)) * (1.0 - out_) * (0.6 + Noise(vec2(out_ * 6.0 - Time * 4.0, seed)));
        col = mix(col, vec3(1.0), ((1.0 - out_) * 0.5) * white);
    }

    // Light on bright grass would only wash to white: the flat shapes also cover a little, so their colour holds.
    if (kind == 4 || kind == 5 || kind == 11) cover = max(cover, a * 0.55);
    if (kind == 7 || kind == 9 || kind == 2) cover = max(cover, a * 0.45);
    if (kind == 10) cover = a * 0.2;

    // Posterised in steps, so the light falls in bands like the rest of the pixel art.
    a = clamp(a, 0.0, 1.0);
    a = floor(a * 6.0 + 0.5) / 6.0 * (kind == 10 ? 1.0 : vColor.a);
    cover = clamp(cover, 0.0, 1.0) * vColor.a;
    if (a < 0.02) discard;
    gl_FragColor = vec4(col * bright * a, cover);
}
#endif
