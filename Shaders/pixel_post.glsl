// Real-time 3D Pixel Art composite + unified outline + convex catchlight + upscale pass (spike/3d-pixel-art).
// Samples the low-res pixel-art Scene & NormDepth targets with PointClamp (zero blur, zero mixels!).
//
// Texel      = 1 / pixelTargetSize (size of one crisp pixel-art pixel in UV space)
// Grade      = (saturation, contrast, vignette, pixelModeFlag)
// Tint       = (rgb color grade, bloom strength)
// OutlineCfg = (outerOutlineStrength, depthSepStrength, convexHighlightStrength, background: -1 sheet, 0 scene, 1 transparent)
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

vec3 UnpackNormal(vec3 rgb) { return normalize(rgb * 2.0 - 1.0); }

void main()
{
    if (vUV.y < Moment.x || vUV.y > 1.0 - Moment.x) { gl_FragColor = vec4(0.0, 0.0, 0.0, 1.0); return; }

    vec2 uv = vUV;
    if (Moment.y > 0.0)
    {
        float rise = smoothstep(Moment.w - 0.25, Moment.w + 0.2, uv.y);
        uv.x += sin(uv.y * 90.0 + uv.x * 13.0 - Time * 7.0) * 0.0025 * Moment.y * rise;
    }

    // Snap strictly to pixel-art texel centers so every edge is 100% razor-sharp!
    vec2 puv = (floor(uv / Texel) + 0.5) * Texel;
    vec3 col = texture2D(Scene, puv).rgb;

    vec4 ndC = texture2D(NormDepth, puv);
    float ownDepth = ndC.a;
    vec4 ndL = texture2D(NormDepth, puv + vec2(-Texel.x, 0.0));
    vec4 ndR = texture2D(NormDepth, puv + vec2( Texel.x, 0.0));
    vec4 ndU = texture2D(NormDepth, puv + vec2(0.0, -Texel.y));
    vec4 ndD = texture2D(NormDepth, puv + vec2(0.0,  Texel.y));

    bool isUnit = ndC.a > 0.005;
    float maxNA = max(max(ndL.a, ndR.a), max(ndU.a, ndD.a));

    bool transparentBg = OutlineCfg.w > 0.5;
    float outAlpha = 1.0;
    if (!isUnit)
    {
        // Case 1: Adaptive 1-pixel tinted navy-charcoal silhouette around units & horses.
        // Naturally fades in opacity on distant crowds and thin features (spears, sword blades, banner poles)
        // so formations stay crisp without black visual noise.
        if (maxNA > 0.005 && OutlineCfg.x > 0.01)
        {
            vec2 bestOff = vec2(-Texel.x, 0.0);
            float bestA = ndL.a;
            if (ndR.a > bestA) { bestA = ndR.a; bestOff = vec2(Texel.x, 0.0); }
            if (ndU.a > bestA) { bestA = ndU.a; bestOff = vec2(0.0, -Texel.y); }
            if (ndD.a > bestA) { bestA = ndD.a; bestOff = vec2(0.0, Texel.y); }

            // Measure feature thickness along bestOff: 1px spears/poles/bows fade strongly, solid torsos stay crisp.
            float beyond1 = texture2D(NormDepth, puv + bestOff * 2.0).a;
            float beyond2 = texture2D(NormDepth, puv + bestOff * 3.0).a;
            float thinFade = beyond1 > 0.005 ? (beyond2 > 0.005 ? 1.0 : 0.48) : 0.16;
            // Adaptive depth fade: foreground stays crisp, mid-range softens, distant crowds drop outlines cleanly.
            float distFade = smoothstep(0.18, 0.52, bestA);
            float outlineAlpha = clamp(OutlineCfg.x * distFade * thinFade * 0.82, 0.0, 0.84);

            vec3 uCol = texture2D(Scene, puv + bestOff).rgb;
            // Dark navy-charcoal ink (#1C263B) harmonized with the unit's own albedo — never stark black.
            vec3 ink = mix(max(uCol * 0.42, vec3(0.07, 0.09, 0.14)), vec3(0.12, 0.16, 0.24), 0.62);
            if (transparentBg)
            {
                if (outlineAlpha < 0.09)
                {
                    if (DepthAB.x != 0.0) discard;
                    gl_FragColor = vec4(0.0, 0.0, 0.0, 0.0);
                    return;
                }
                col = ink;
                outAlpha = outlineAlpha;
                ownDepth = bestA; // even faint ink must not write the fullscreen quad’s near depth
            }
            else
            {
                col = mix(col, ink, outlineAlpha);
                if (outlineAlpha > 0.42) ownDepth = bestA;
            }
        }
        else if (transparentBg)
        {
            if (DepthAB.x != 0.0) discard;
            gl_FragColor = vec4(0.0, 0.0, 0.0, 0.0);
            return;
        }
    }
    else
    {
        // Case 2: Internal depth separation (shield over chest, rider over horse, near soldier over far soldier).
        // Smooth joints (knees, elbows, horse neck) have continuous depth -> ZERO ugly boxes across joints!
        float closerDiff = maxNA - ndC.a;
        float depthThresh = 0.015 + 0.028 * ndC.a; // perspective-scaled depth step
        float nearWeight = smoothstep(0.22, 0.54, ndC.a); // soften internal edges in crowds and Command Overview
        if (closerDiff > depthThresh && OutlineCfg.y > 0.01)
        {
            vec3 ink = mix(max(col * 0.44, vec3(0.08, 0.10, 0.16)), vec3(0.13, 0.17, 0.26), 0.56);
            col = mix(col, ink, OutlineCfg.y * 0.68 * nearWeight);
        }
        else if (OutlineCfg.z > 0.01 && nearWeight > 0.05)
        {
            // Case 3: Subtle t3ssel8r convex armor/muscle catchlight & concave crease!
            vec3 nC = UnpackNormal(ndC.rgb);
            float convex = 0.0;
            float concave = 0.0;

            // Compare against upper and left neighbors (facing light direction) for crisp pixel-art highlights.
            if (ndL.a > 0.005 && abs(ndC.a - ndL.a) < depthThresh)
            {
                vec3 nL = UnpackNormal(ndL.rgb);
                float d = 1.0 - dot(nC, nL);
                if (d > 0.30)
                {
                    if (ndC.a >= ndL.a - 0.002) convex = max(convex, d);
                    else concave = max(concave, d);
                }
            }
            if (ndU.a > 0.005 && abs(ndC.a - ndU.a) < depthThresh)
            {
                vec3 nU = UnpackNormal(ndU.rgb);
                float d = 1.0 - dot(nC, nU);
                if (d > 0.30)
                {
                    if (ndC.a >= ndU.a - 0.002) convex = max(convex, d);
                    else concave = max(concave, d);
                }
            }

            if (convex > 0.36) col *= 1.0 + OutlineCfg.z * 0.16 * nearWeight;
            else if (concave > 0.38) col *= 1.0 - OutlineCfg.z * 0.14 * nearWeight;

            // 4-tap diagonal contact AO + half-res SSGI-Lite (1-bounce color bleeding from nearby sunlit surfaces)
            float occ = 0.0;
            vec3 gi = vec3(0.0);
            vec2 dOff = Texel * 2.2;
            vec2 offs[4];
            offs[0] = vec2(-dOff.x, -dOff.y);
            offs[1] = vec2( dOff.x, -dOff.y);
            offs[2] = vec2(-dOff.x,  dOff.y);
            offs[3] = vec2( dOff.x,  dOff.y);
            for (int i = 0; i < 4; i++)
            {
                vec4 dK = texture2D(NormDepth, puv + offs[i]);
                float fg = step(0.005, dK.a);
                occ += clamp((dK.a - ndC.a) * 35.0, 0.0, 1.0) * fg;
                float close = 1.0 - smoothstep(0.015, 0.075, abs(dK.a - ndC.a));
                vec3 nK = UnpackNormal(dK.rgb);
                vec3 dirToC = normalize(vec3(-offs[i] / Texel, 0.35));
                float facing = max(dot(nK, dirToC), 0.0) * 0.65 + 0.35;
                vec3 sK = texture2D(Scene, puv + offs[i]).rgb;
                gi += sK * facing * close * mix(0.45, 1.0, fg);
            }
            // 5-step screen-space contact shadow raymarch along SunScreen on NormDepth (thin shields/weapons/limbs)
            float contactSh = 0.0;
            vec2 rayStep = SunScreen * Texel * 1.35;
            for (int s = 1; s <= 5; s++)
            {
                vec4 shSample = texture2D(NormDepth, puv + rayStep * float(s));
                float diff = shSample.a - ndC.a;
                if (shSample.a > 0.005 && diff > 0.0022 + 0.0060 * smoothstep(0.80, 0.92, ndC.a) && diff < 0.028)
                {
                    contactSh = max(contactSh, 1.0 - float(s - 1) * 0.16);
                }
            }
            col *= 1.0 - (occ * 0.055 + contactSh * 0.22 * min(length(SunScreen), 1.0)) * nearWeight;
            col += (gi * 0.25) * (0.14 * nearWeight) * (0.35 + 0.65 * col);
        }
    }

    // Soft HD-2D highlight bloom + subtle tilt-shift diorama depth of field at extreme horizon/foreground
    if (!transparentBg && OutlineCfg.w >= 0.0)
    {
        float tilt = max(1.0 - smoothstep(0.0, 0.22, vUV.y), smoothstep(0.82, 1.0, vUV.y));
        float blurAmt = clamp(tilt * 0.42, 0.0, 0.45);
        if (blurAmt > 0.001)
        {
            vec2 dOff = Texel * 1.6;
            vec3 blurCol = (
                texture2D(Scene, puv + vec2(-dOff.x, -dOff.y)).rgb +
                texture2D(Scene, puv + vec2( dOff.x, -dOff.y)).rgb +
                texture2D(Scene, puv + vec2(-dOff.x,  dOff.y)).rgb +
                texture2D(Scene, puv + vec2( dOff.x,  dOff.y)).rgb
            ) * 0.25;
            col = mix(col, blurCol, blurAmt);
        }
        vec2 bOff = Texel * 2.5;
        vec3 b0 = texture2D(Scene, puv + vec2(-bOff.x, -bOff.y)).rgb;
        vec3 b1 = texture2D(Scene, puv + vec2( bOff.x, -bOff.y)).rgb;
        vec3 b2 = texture2D(Scene, puv + vec2(-bOff.x,  bOff.y)).rgb;
        vec3 b3 = texture2D(Scene, puv + vec2( bOff.x,  bOff.y)).rgb;
        vec3 bloomCol = max(b0 - 0.75, 0.0) + max(b1 - 0.75, 0.0) + max(b2 - 0.75, 0.0) + max(b3 - 0.75, 0.0);
        col += bloomCol * 0.32;
    }

    // Color grade & split-tone (skipped when compositing over sh.Scene(), since post.glsl applies it once to the whole frame).
    if (!transparentBg)
    {
        col *= mix(vec3(1.0), Tint.rgb, 0.6);
        float l = dot(col, Luma);
        col = mix(vec3(l), col, Grade.x);
        col = (col - 0.5) * Grade.y + 0.5;
        col += vec3(0.042, 0.022, -0.022) * smoothstep(0.45, 1.0, l) + vec3(-0.024, 0.0, 0.036) * (1.0 - smoothstep(0.0, 0.45, l));
        vec2 c = (vUV - 0.5) * vec2(1.3, 1.0);
        if (OutlineCfg.w >= 0.0) col *= 1.0 - Grade.z * smoothstep(0.35, 0.95, length(c));
        if (Awe.w > 0.0)
        {
            vec2 d = vec2((vUV.x - Awe.x) * (Texel.y / Texel.x), vUV.y - Awe.y);
            float r = abs(Awe.z), outside = smoothstep(r * 0.7, r * 1.3, length(d));
            if (Awe.z < 0.0) outside = 1.0 - outside;
            float g = dot(col, Luma);
            col = mix(col, vec3(g) * vec3(0.92, 0.95, 1.0), Awe.w * outside * 0.82);
            if (Awe.z > 0.0) col *= 1.0 + vec3(0.1, 0.07, 0.02) * Awe.w * (1.0 - outside);
        }
        if (Warp > 0.0)
        {
            float e = smoothstep(0.28, 0.85, length(c) + sin(vUV.y * 23.0 + Time * 3.0) * 0.04 * Warp);
            col = mix(col, vec3(0.16, 0.04, 0.22) * (0.6 + 0.4 * sin(Time * 5.0 + vUV.x * 9.0)), e * Warp * 0.85);
        }
        col = mix(col, vec3(1.0), Moment.z);
    }
    gl_FragColor = vec4(max(col, 0.0), outAlpha);
    // Their depth goes into the scene with them, so what is drawn next (the fallen, dropped arms, arrows, dust, rings) is
    // hidden behind a man who stands in front of it. A little deep, so marks at his feet are not cut by his boots.
    if (DepthAB.x != 0.0 && ownDepth > 0.0)
    {
        float viewZ = (1.0 / ownDepth - 1.0) / 0.065 + 0.12;
        gl_FragDepth = clamp(DepthAB.x + DepthAB.y / viewZ, 0.0, 1.0);
    }
    else gl_FragDepth = gl_FragCoord.z;
}
#endif
