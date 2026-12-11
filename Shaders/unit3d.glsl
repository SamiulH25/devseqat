// Real-time 3D Pixel Art unit shader (spike/3d-pixel-art, Phase 3).
// Techniques:
//   Unit3D       - stepped 4-band cel-shaded color + procedural armor/cloth micro-detail to RT0 + view normal & linear depth to RT1 (MRT)
//   Unit3DShadow - writes depth into the sun's shadow map (real 3D directional shadows!)
//
// Vertex layout: VertexPNCT (aPos, aNormal, aColor, aUV).
//   aColor.rgb = resolved material albedo * baked AO
//   aColor.a   = packed (patternId << 4) | metalQuantized(0..15)
//                patternId: 0 = smooth, 1 = chainmail rings, 2 = lamellar/scale shingles, 3 = quilted cloth, 4 = brushed steel/wood
//   aUV        = swim-free object-local meter coordinates (box-projected per triangle at load time);
//                x <= -100: a banner's picture, cell floor(-x / 100) - 1 of ClothTex (16x8 cells, BannerAtlas.cs); see-through pixels are cut
//                x >= 100: a painted texture, cell floor(x / 100) - 1 of PaintedTex (8x16 cells), the rest its UV in tiles
varying vec3 vWorld;
varying vec3 vNormal;
varying vec4 vColor;
varying vec2 vUV;
varying vec4 vLight;
#ifdef INSTANCED
varying vec2 vMeta;
#endif

#ifdef VERTEX
attribute vec4 aPos;
attribute vec3 aNormal;
attribute vec4 aColor;
attribute vec2 aUV;
#ifdef INSTANCED
attribute vec4 iRow0;
attribute vec4 iRow1;
attribute vec4 iRow2;
attribute vec4 iMeta;
#endif
#ifdef SKINNED
attribute vec4 aBones;
attribute vec4 aWeights;

mat4 GetBone(float idx)
{
    if (idx < 0.5) return Bone0;
    if (idx < 1.5) return Bone1;
    if (idx < 2.5) return Bone2;
    if (idx < 3.5) return Bone3;
    if (idx < 4.5) return Bone4;
    if (idx < 5.5) return Bone5;
    if (idx < 6.5) return Bone6;
    return Bone7;
}
#endif

void main()
{
#ifdef SKINNED
    mat4 b0 = GetBone(aBones.x), b1 = GetBone(aBones.y), b2 = GetBone(aBones.z), b3 = GetBone(aBones.w);
    vec4 lp = vec4(aPos.xyz, 1.0);
    vec4 sp = (lp * b0) * aWeights.x + (lp * b1) * aWeights.y + (lp * b2) * aWeights.z + (lp * b3) * aWeights.w;
    vec3 p = (sp * World).xyz;
    vec4 ln = vec4(aNormal, 0.0);
    vec3 sn = (ln * b0).xyz * aWeights.x + (ln * b1).xyz * aWeights.y + (ln * b2).xyz * aWeights.z + (ln * b3).xyz * aWeights.w;
    vNormal = normalize((vec4(sn, 0.0) * World).xyz);
#elif defined(INSTANCED)
    vec3 p = vec3(
        iRow0.w + dot(iRow0.xyz, aPos.xyz),
        iRow1.w + dot(iRow1.xyz, aPos.xyz),
        iRow2.w + dot(iRow2.xyz, aPos.xyz));
    vec3 nR = vec3(iRow0.x, iRow1.x, iRow2.x);
    vec3 nU = vec3(iRow0.y, iRow1.y, iRow2.y);
    vec3 nF = vec3(iRow0.z, iRow1.z, iRow2.z);
    vNormal = normalize(normalize(nR) * aNormal.x + normalize(nU) * aNormal.y + normalize(nF) * aNormal.z);
    vMeta = iMeta.xy;
#else
    vec3 p = aPos.xyz;
    vNormal = aNormal;
#endif
    vWorld = p;
    vColor = aColor;
    vUV = aUV;
#ifdef SHADOW
    gl_Position = vec4(p, 1.0) * LightViewProj;
    vLight = gl_Position;
#else
    vLight = vec4(0.0);
    gl_Position = vec4(p, 1.0) * ViewProj;
#endif
    FIXUP_POSITION
}
#endif

#ifdef FRAGMENT
// The camp's fires (CampStage.Scene.cs): the same four glows, but falling on the side turned to them.
vec3 HearthOne(vec3 w, vec3 n, vec4 g, vec4 c)
{
    if (g.w == 0.0) return vec3(0.0);
    vec3 d = g.xyz - w;
    return OneGlow(w, g, c) * clamp(dot(n, d / max(length(d), 0.001)) * 0.8 + 0.28, 0.0, 1.0);
}

float Bayer4(vec2 p)
{
    vec2 bp = mod(floor(p), 4.0);
    vec2 b1 = mod(bp, 2.0), b2 = floor(bp / 2.0);
    return (mod(2.0 * b1.x + 3.0 * b1.y, 4.0) * 4.0 + mod(2.0 * b2.x + 3.0 * b2.y, 4.0) + 0.5) / 16.0;
}

void main()
{
#ifdef CLOTH
    vec4 clothPix = vec4(1.0);
    bool cloth = vUV.x < -50.0;
    if (cloth)
    {
        float clothCell = floor(-vUV.x / 100.0) - 1.0;
        vec2 clothAt = clamp(vec2(-vUV.x - (clothCell + 1.0) * 100.0, vUV.y), 0.0005, 0.9995);
        clothPix = texture2D(ClothTex, (vec2(mod(clothCell, 16.0), floor(clothCell / 16.0)) + clothAt) * vec2(0.0625, 0.125));
        if (clothPix.a < 0.5) discard;
    }
#endif
#ifdef SHADOW
    gl_FragColor = vec4(vLight.z / vLight.w, 0.0, 0.0, 1.0);
#else
    vec3 geomN = normalize(vNormal);
    // Flat standards are visible from both sides. A reversed normal used to light the entire back as a rim.
    bool heraldry = false;
#ifdef CLOTH
    heraldry = cloth;
    if (cloth && dot(geomN, CameraPos - vWorld) < 0.0) geomN = -geomN;
#endif
    vec3 n = geomN;
    vec3 l = normalize(-SunDir);
    vec3 v = normalize(CameraPos - vWorld);
    float sh = ShadowAt(vWorld + n * 0.06) * CloudAt(vWorld);

    // Subtle distance-faded surface micro-detail (kept gentle so crisp low-poly planes stay clean, never noisy static).
    float dist = length(CameraPos - vWorld);
    float detailFade = 1.0 - smoothstep(10.0, 26.0, dist);

#ifdef INSTANCED
    float matId = floor(vColor.a * 255.0 + 0.5);
    vec4 pal = texture2D(PalTex, vec2((matId + 0.5) / 15.0, vMeta.x));
    vec3 albedo = vColor.rgb * pal.rgb;
    float pPart = floor(vMeta.y * 255.0 + 0.5);
    float patId = 0.0;
    if (abs(pPart - 1.0) < 0.5 && abs(matId - 5.0) < 0.5) patId = 1.0;
    else if (abs(pPart - 2.0) < 0.5 && matId >= 3.5 && matId <= 7.5) patId = 2.0;
    else if (abs(pPart - 3.0) < 0.5 && (matId >= 0.5 && matId <= 2.5 || matId > 13.5)) patId = 3.0;
    else if (abs(pPart - 13.0) < 0.5 && matId >= 0.5 && matId <= 2.5) patId = 13.0;
    else if (abs(pPart - 5.0) < 0.5 && matId >= 9.5 && matId <= 13.5) patId = 5.0;
    else if (abs(matId - 4.0) < 0.5) patId = 4.0;
    else if (abs(matId - 7.0) < 0.5) patId = 15.0;
    else if (abs(matId - 8.0) < 0.5) patId = 14.0;
    float metal = floor(pal.a * 255.0 + 0.5) / 15.0;
#else
    // Unpack surface pattern ID (0..15) and metallic weight (0..1) from constant-per-triangle aColor.a.
    float aInt = floor(vColor.a * 255.0 + 0.5);
    float patId = floor(aInt / 16.0);
    float metal = mod(aInt, 16.0) / 15.0;
    vec3 albedo = vColor.rgb;
#endif
    float specBoost = 1.0;
    bool painted = false;
#ifdef CLOTH
    if (cloth) { painted = true; albedo *= clothPix.rgb; }
#endif
#ifndef SKINNED
    // A thing that is its own light (a flame, a candle): UV x in -50..-40, y = how bright.
    bool emissive = vUV.x < -40.0 && vUV.x > -50.0;
    if (emissive) painted = true;
    if (vUV.x > 50.0) painted = true;
    if (vUV.x > 50.0)
    {
        float cell = floor(vUV.x / 100.0) - 1.0;
        vec2 at = fract(vec2(vUV.x - (cell + 1.0) * 100.0, vUV.y));
        at = clamp(at, 0.004, 0.996);
        vec3 paint = texture2D(PaintedTex, (vec2(mod(cell, 8.0), floor(cell / 8.0)) + at) * vec2(0.125, 0.0625)).rgb * 2.0;
        albedo *= mix(paint, vec3(1.0), smoothstep(45.0, 110.0, dist));
    }
#endif

    bool fabric = heraldry || (patId == 3.0 || (patId >= 11.0 && patId <= 13.0));
    bool leather = patId == 15.0;
    bool wood = patId == 14.0;
    if (HasUnitTex > 0.5 && !painted)
    {
#ifdef SKINNED
        vec2 bumpUV = vUV;
        vec3 texCol = texture2D(UnitTex, bumpUV).rgb;
        albedo *= texCol * (vec3(1.0) + CoatShift); // one mesh, several breeds
#else
        vec2 bumpUV = vUV;
        if (detailFade > 0.01)
        {
            // Sample crisp 32x32 PointClamp pixel-art tile; keep cloth subtle so cel-shaded planes read cleanly.
            vec2 tile = vec2(mod(floor(patId + 0.5), 4.0), floor((patId + 0.5) / 4.0));
            bumpUV = (tile + fract(vUV * 2.4)) * vec2(0.25, 0.25);
            vec3 tex = texture2D(UnitTex, bumpUV).rgb;
            float texStr = fabric ? 0.08 : 0.14;
            albedo *= mix(vec3(1.0), tex, detailFade * texStr);
        }
#endif
        // Tangent-free normal mapping from UnitTex luminance gradient (chainmail, scales, fur, plate seams)
        if (detailFade > 0.02)
        {
            float eps = 1.0 / 128.0;
            float hC = dot(texture2D(UnitTex, bumpUV).rgb, vec3(0.3, 0.59, 0.11));
            float hX = dot(texture2D(UnitTex, bumpUV + vec2(eps, 0.0)).rgb, vec3(0.3, 0.59, 0.11));
            float hY = dot(texture2D(UnitTex, bumpUV + vec2(0.0, eps)).rgb, vec3(0.3, 0.59, 0.11));
            vec3 dpdx = dFdx(vWorld);
            vec3 dpdy = dFdy(vWorld);
            vec2 duvdx = dFdx(bumpUV);
            vec2 duvdy = dFdy(bumpUV);
            vec3 r1 = cross(dpdy, n);
            vec3 r2 = cross(n, dpdx);
            float det = dot(dpdx, r1);
            if (abs(det) > 1e-6)
            {
                float bumpStr = 0.09;
#ifndef SKINNED
                if (fabric) bumpStr = 0.03;
#endif
                vec2 dh = vec2(hX - hC, hY - hC) * (bumpStr * detailFade);
                vec3 surfGrad = sign(det) * (dh.x * (r1 * duvdx.x + r2 * duvdy.x) + dh.y * (r1 * duvdx.y + r2 * duvdy.y));
                n = normalize(abs(det) * n - surfGrad);
            }
        }
    }

    float ndotl = dot(n, l);
    // Clean 4-band stepped cel shading with tight ordered Bayer dither only at band boundaries (no surface static)
    float rawLit = clamp((ndotl * 0.76 + 0.24) * mix(0.50, 1.0, sh), 0.0, 1.0);
    float ditherFade = 1.0 - smoothstep(16.0, 42.0, dist);
    float bayer = Bayer4(gl_FragCoord.xy) - 0.5;
    float litD = rawLit + bayer * 0.042 * ditherFade;
    float band = 0.26;
    band += smoothstep(0.23, 0.25, litD) * 0.25;
    band += smoothstep(0.50, 0.52, litD) * 0.26;
    band += smoothstep(0.76, 0.78, litD) * 0.23;

    if (!painted && detailFade > 0.01 && patId > 0.5 && patId < 5.5)
    {
        if (patId < 1.5)
        {
            // Pattern 1: Subtle chainmail weave tone.
            vec2 p = vUV * 20.0;
            p.x += step(1.0, mod(floor(p.y), 2.0)) * 0.5;
            float r = length(fract(p) - 0.5);
            float ring = smoothstep(0.18, 0.32, r) * (1.0 - smoothstep(0.36, 0.48, r));
            float hole = 1.0 - smoothstep(0.08, 0.20, r);
            albedo *= 1.0 + (ring * 0.05 - hole * 0.06) * detailFade;
            specBoost = 1.0 + ring * 0.18 * detailFade;
        }
        else if (patId < 2.5)
        {
            // Pattern 2: Subtle lamellar / scale horizontal bands.
            vec2 p = vUV * vec2(10.0, 10.0);
            p.x += step(1.0, mod(floor(p.y), 2.0)) * 0.5;
            vec2 f = fract(p);
            float botSeam = 1.0 - smoothstep(0.0, 0.18, f.y);
            float topLip = smoothstep(0.76, 0.92, f.y);
            albedo *= 1.0 + (topLip * 0.07 - botSeam * 0.10) * detailFade;
            specBoost = 1.0 + topLip * 0.18 * detailFade;
        }
        else if (patId < 3.5)
        {
            // Pattern 3: Very subtle cloth weave (keeps flat-shaded low-poly cloth crisp).
            vec2 p = vUV * 9.0;
            float d1 = abs(fract(p.x + p.y) - 0.5);
            float d2 = abs(fract(p.x - p.y) - 0.5);
            float stitch = 1.0 - smoothstep(0.0, 0.08, min(d1, d2));
            albedo *= 1.0 + (0.02 - stitch * 0.05) * detailFade;
        }
        else if (patId < 4.5)
        {
            // Pattern 4: Clean brushed steel.
            float grain = sin(vUV.x * 28.0 + vUV.y * 4.0) * 0.5 + 0.5;
            albedo *= 1.0 + (grain - 0.5) * 0.04 * detailFade;
        }
        else
        {
            // Pattern 5: Tufted fur / hair streaks (crisp directional pixel-art fur texture).
            vec2 p = vUV * vec2(14.0, 7.0);
            float row = floor(p.y);
            p.x += sin(row * 12.9898) * 0.5;
            float tuft = abs(fract(p.x) - 0.5) * 2.0;
            float tip = fract(p.y);
            float furShade = (1.0 - tuft * 0.14) * (0.90 + 0.14 * tip);
            albedo *= mix(1.0, furShade, detailFade);
        }
    }

    if (wood && !painted && detailFade > 0.0)
    {
        float grain = Noise2(vUV * vec2(32.0, 3.0));
        albedo *= 1.0 + (grain - 0.5) * 0.20 * detailFade;
    }

    // Sun-coupled biome ground bounce: undersides pick up sunlit ground/snow color instead of static brown.
    float sunUp = clamp(-SunDir.y * 1.4, 0.0, 1.0);
    vec3 groundBounce = GroundColor * (0.48 + 0.28 * sunUp) + SunColor * vec3(0.10, 0.12, 0.06) * sunUp;
    groundBounce = mix(groundBounce, SkyColor * 0.85 + vec3(0.28, 0.32, 0.38) * sunUp, Look.x * 0.75);
    float hemi = n.y * 0.5 + 0.5;
    float camFill = max(dot(geomN, v), 0.0) * (1.0 - clamp(dot(geomN, l), 0.0, 1.0)) * 0.25;
    vec3 amb = max(mix(groundBounce, SkyColor * 0.72, hemi) * vec3(0.90, 0.94, 1.06), vec3(0.17, 0.18, 0.19)) + (SkyColor * 0.55 + GroundColor * 0.45) * camFill;
    vec3 direct = SunColor * (band * mix(0.58, 0.82, sh));

    vec3 col = albedo * (amb + direct);

    // Crisp quantized metallic specular + glinting pixel highlights + chitin/scale armor band sheen.
    float wet = Look.w * (fabric ? 0.24 : (wood ? 0.45 : 1.0));
    float chitin = step(1.5, patId) * step(patId, 2.5);
    if (metal > 0.2 || wet > 0.01 || chitin > 0.5 || leather)
    {
        vec3 h = normalize(l + v);
        float ndh = max(dot(n, h), 0.0);
        float specPow = mix(14.0, 32.0, metal);
        float spec = pow(ndh, specPow) * sh * specBoost;
        float specBand = smoothstep(0.32, 0.38, spec + bayer * 0.05 * ditherFade);
        float specWeight = max(max(metal * 0.54, wet * 0.34), chitin * 0.24);
        col += mix(SunColor, SkyColor * 1.3, wet * 0.35) * mix(vec3(0.84, 0.90, 1.0), albedo * 1.15, 0.32) * specBand * specWeight;
        if (leather) col += SunColor * albedo * pow(ndh, 9.0) * sh * 0.24;
        if (metal > 0.25)
        {
            float gNdh = max(dot(geomN, h), 0.0);
            float glint = pow(gNdh, 36.0) * sh;
            float glintPx = smoothstep(0.42, 0.50, glint);
            col += vec3(0.98, 0.99, 1.0) * SunColor * glintPx * metal * 0.96;
        }
    }

    // Clean geometry-normal Fresnel rim light (no bump-map sparkle aliasing on backs/dusk armor).
    float gNdotl = dot(geomN, l);
    float fres = pow(1.0 - clamp(dot(geomN, v), 0.0, 1.0), 2.4);
    float sunRim = fres * max(gNdotl * 0.5 + 0.5, 0.0) * sh;
    float backRim = fres * smoothstep(-0.15, 0.85, dot(-v, l)) * (0.45 + 0.55 * sh);
    float rim = fabric ? 0.18 : mix(0.48, 0.88, metal);
    col += rim * (SunColor * 0.60 + SkyColor * 0.40) * smoothstep(0.44, 0.56, sunRim) * 0.22;
    col += rim * (SunColor * 0.85 + SkyColor * 0.15) * smoothstep(0.38, 0.58, backRim) * 0.55;

    // Night torches & moving spell glows.
    if (Hearth > 0.5)
        col += albedo * (LampLight(vWorld) + HearthOne(vWorld, geomN, Glow0, GlowCol0) + HearthOne(vWorld, geomN, Glow1, GlowCol1)
                         + HearthOne(vWorld, geomN, Glow2, GlowCol2) + HearthOne(vWorld, geomN, Glow3, GlowCol3));
    else
        col += albedo * (TorchLight(vWorld, geomN) + GlowLight(vWorld));
#ifndef SKINNED
    if (emissive) col = vColor.rgb * vUV.y;
#endif

    // Distance and map-edge fog matching world.glsl.
    col = Fog(col, vWorld);

    // RT0: lit cel-shaded color.
    gl_FragData[0] = vec4(max(col, 0.0), 1.0); // over 1 kept for the HDR post pass

    // RT1: unperturbed geometry view-space normal (RGB in 0..1) + linear depth, so outline detection stays crisp without texture bump noise.
    vec3 vn = normalize((vec4(geomN, 0.0) * View).xyz);
    float viewZ = max(0.1, -(vec4(vWorld, 1.0) * View).z);
    float encDepth = clamp(1.0 / (1.0 + viewZ * 0.065), 0.02, 1.0);
    gl_FragData[1] = vec4(vn * 0.5 + 0.5, encDepth);
#endif
}
#endif
