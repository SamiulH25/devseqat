// Terrain and foliage. Techniques define TERRAIN or FOLIAGE, plus SHADOW for the sun's depth pass.
// Foliage vertices carry (sway, leaf) in their UV: sway = how far wind moves it, leaf = how leafy (soft, translucent) it is.
varying vec3 vWorld;
varying vec3 vNormal;
varying vec4 vColor;
varying vec2 vUV;
varying vec4 vLight;
varying float vTrample;

#ifdef VERTEX
attribute vec4 aPos;
attribute vec3 aNormal;
attribute vec4 aColor;
attribute vec2 aUV;

void main()
{
    vec3 p = aPos.xyz;
#ifdef FOLIAGE
    // Wind: two waves travelling over the field, slow gusts, and a steady lean (Wind.w), scaled by sway.
    float phase = dot(p.xz, vec2(0.13, 0.17));
    float gust = 0.6 + 0.4 * sin(Time * 0.35 + p.x * 0.01);
    float w = (sin(Time * 1.9 + phase) * 0.6 + sin(Time * 3.7 + phase * 2.3) * 0.25) * gust;
    float sway = aUV.y >= -9.5 && aUV.x < 50.0 ? aUV.x : 0.0; // exclude water coordinates and field patches
    p.xz += Wind.xy * (w + Wind.w) * Wind.z * sway;
    p.y -= abs(w) * Wind.z * sway * 0.25;
    // Grass where many men have walked lies flattened (the ground map's red channel; blades only: lit straight up).
    vTrample = 0.0;
    if (Field.y > 0.5 && aNormal.y > 0.999 && aUV.y > 0.99)
    {
        vTrample = texture2DLod(GroundMap, p.xz * Field.x + 0.5, 0.0).r;
        p.y -= min(vTrample * 0.7, 0.45) * aUV.x;
        p.xz += Wind.xy * vTrample * 0.22 * aUV.x;
    }
    // Grass right at the lens would fill the view as big flat spikes: inside ~5 m the blade tips sink into the ground.
    if (aNormal.y > 0.999 && aUV.y > 0.99 && aUV.x > 0.0)
        p.y -= (1.0 - smoothstep(1.5, 5.0, length(p - CameraPos))) * 0.6;
#else
    vTrample = 0.0;
#endif
    vWorld = p;
    vNormal = aNormal;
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
#ifndef SHADOW
// The broad mottling MapLand gives the grass, for ground that keeps its own colour (sand, frost; WM3).
float patchyOwn(vec2 w) { return texture2D(Detail, w * 0.0105 + vec2(0.13, 0.71)).r; }
// The campaign map's land colour (the grounded look): olive rather than lime, drifting in hue across the country, in
// patches tens of metres across (lush hollows, sun-bleached rises), with grass texture. Shared by the ground and the
// field plots laid on it, so a plot's feathered edge meets the meadow in the same colour.
vec3 MapLandSample(vec3 c, vec4 fine, vec4 mid, float broad, vec4 patchy)
{
    vec3 land = c * mix(vec3(0.93, 1.0, 0.9), vec3(1.07, 1.0, 0.88), broad);
    land = mix(land, vec3(dot(land, vec3(0.3, 0.55, 0.15))) * vec3(0.95, 1.0, 0.7), 0.3);
    float dry = smoothstep(0.38, 0.68, patchy.a * 0.7 + broad * 0.3);
    land = mix(land * vec3(0.84, 0.96, 0.82), land * vec3(1.12, 1.04, 0.74), dry);
    land *= 0.86 + 0.28 * patchy.r;
    return land * (0.8 + 0.4 * mix(fine.r, mid.r, 0.35));
}
vec3 MapLand(vec3 c, vec2 w)
{
    return MapLandSample(c, texture2D(Detail, w * 0.12), texture2D(Detail, w * 0.031 + vec2(0.37, 0.61)),
        texture2D(Detail, w * 0.0035).a, texture2D(Detail, w * 0.0105 + vec2(0.13, 0.71)));
}
// Subtle low-lying valley & river mist near water level on the campaign map, stronger at dawn/dusk/night.
vec3 ValleyMist(vec3 col, vec3 world)
{
    if (Field.y > 0.5 || world.y >= 8.0) return col;
    float valley = 1.0 - smoothstep(1.5, 8.0, world.y);
    float lowSun = 1.0 - smoothstep(0.05, 0.45, max(-SunDir.y, 0.0));
    float mistTime = mix(0.28, 1.0, max(Look.z, lowSun));
    float drift = 0.75 + 0.25 * Noise2(world.xz * 0.025 + vec2(Time * 0.008, 0.0));
    float mist = valley * mistTime * drift * 0.28;
    return mix(col, FogColor, mist);
}
#endif
#ifndef SHADOW
// Campaign fog of war: land never seen lies under cloud, land out of sight is dimmed. War: x = 1 / width of the land,
// y = on, z = ragged edge in metres. WarMap: r = explored, g = in sight.
vec3 Veil(vec3 col, vec3 world)
{
    if (War.y < 0.5) return col;
    vec2 wp = world.xz * 0.03 + Wind.xy * Time * 0.02;
    vec2 ragged = (vec2(Noise2(wp), Noise2(wp + vec2(7.1, 3.3))) - 0.5) * War.z;
    vec2 k = texture2D(WarMap, (world.xz + ragged) * War.x + 0.5).rg;
    float g = dot(col, vec3(0.299, 0.587, 0.114));
    vec3 dim = mix(col, vec3(g) * vec3(0.84, 0.9, 1.02), 0.55) * 0.7;
    float billow = Noise2(wp * 0.6) * 0.65 + Noise2(wp * 1.7 + vec2(4.0, 9.0)) * 0.35;
    vec3 cloud = mix(FogColor * 0.46, FogColor * 0.7, billow) + vec3(g * 0.07);
    return mix(cloud, mix(dim, col, k.g), smoothstep(0.1, 0.9, k.r));
}

#ifdef FOLIAGE
float Revealed(vec4 s, vec3 r)
{
    if (s.w <= 0.0) return 0.0;
    float h = vWorld.y - s.y;
    if (h < 0.15) return 0.0;
    vec2 q = vWorld.xz + r.xz * (h / -r.y); // where this leaf covers the ground, seen from here
    return 1.0 - smoothstep(0.75, 1.0, length(q - s.xz) / s.w);
}
#endif
#endif
void main()
{
#ifndef SHADOW
#ifdef FOLIAGE
    // Campaign map: leaves and trunks standing between the camera and a party or camp are thinned away (Reveal: xyz = a spot
    // on the ground, w = the radius kept clear; 0 = unused), so nothing on the road is lost under a wood.
    if (Reveal0.w > 0.0 && Field.y < 0.5 && (vUV.x > 0.0 || vUV.y > 0.05) && vUV.x < 50.0 && vNormal.y < 0.999)
    {
        vec3 r = normalize(vWorld - CameraPos);
        if (r.y <= -0.1)
        {
            float thinned = max(max(max(Revealed(Reveal0, r), Revealed(Reveal1, r)), max(Revealed(Reveal2, r), Revealed(Reveal3, r))),
                                max(max(Revealed(Reveal4, r), Revealed(Reveal5, r)), max(Revealed(Reveal6, r), Revealed(Reveal7, r))));
            if (thinned > 0.0)
            {
                vec2 rp = mod(floor(gl_FragCoord.xy), 4.0);
                vec2 r1 = mod(rp, 2.0), r2 = floor(rp / 2.0);
                if ((mod(2.0 * r1.x + 3.0 * r1.y, 4.0) * 4.0 + mod(2.0 * r2.x + 3.0 * r2.y, 4.0) + 0.5) / 16.0 < thinned * 0.88) discard;
            }
        }
    }
#endif
#endif
#ifdef SHADOW
    if (vUV.y < -0.43 && vUV.y > -0.47) discard; // birds throw no shadow (MapLife.Bird)
#endif
#ifdef FOLIAGE
    // Command view: how far a tree's leaves are thinned away for lying well in front of the camera's focus (CutEye: xyz =
    // the camera, w = its distance to the focus across the ground, 0 = off). Shared by the sun's pass, so a thinned tree drops its shadow too.
    float nearCut = 0.0;
    if (CutEye.w > 0.0 && Field.y > 0.5 && vUV.y > 0.05 && vUV.x > 0.22 && vUV.x < 50.0 && vNormal.y < 0.999) // not bushes and hedges: they hide nothing
        nearCut = 1.0 - smoothstep(0.6, 0.68, length(vWorld.xz - CutEye.xz) / CutEye.w); // across the ground, so a whole tree goes at once
#endif
#ifdef SHADOW
#ifdef FOLIAGE
    if (nearCut > 0.5) discard;
#endif
    gl_FragColor = vec4(vLight.z / vLight.w, 0.0, 0.0, 1.0);
#elif defined(DEPTH_ONLY)
#ifdef FOLIAGE
    // Depth-only pass for pixel-art 3D units: keep battle command-view leaf thinning so soldiers under trees stay visible.
    float fieldTagD = step(50.0, vUV.x);
    float leafD = max(vUV.y, 0.0) * (1.0 - fieldTagD);
    if (Cut > 0.0 && Field.y > 0.5 && leafD > 0.05 && vNormal.y < 0.999)
    {
        vec3 r = normalize(vWorld - CameraPos);
        float thin = nearCut;
        if (r.y < -0.15)
        {
            float men = 0.0;
            for (int i = 0; i < 5; i++)
            {
                vec3 q = vWorld + r * (float(i) * 2.2 / -r.y);
                men = max(men, texture2D(GroundMap, q.xz * Field.x + 0.5).g);
            }
            thin = max(thin, men * Cut * 0.9);
        }
        vec2 bp = mod(floor(gl_FragCoord.xy), 4.0);
        vec2 b1 = mod(bp, 2.0), b2 = floor(bp / 2.0);
        float bayer = (mod(2.0 * b1.x + 3.0 * b1.y, 4.0) * 4.0 + mod(2.0 * b2.x + 3.0 * b2.y, 4.0) + 0.5) / 16.0;
        if (bayer < thin) discard;
    }
#endif
    gl_FragColor = vec4(0.0);
#else
    float camDist = length(vWorld - CameraPos);
    // Campaign map pixels past FogParams.y have fogAmt == 1.0 (pure mistCol), so skip all textures, water, shadows and noise.
    if (Field.y < 0.5 && FogParams.y > 0.0 && camDist >= FogParams.y)
    {
        gl_FragColor = vec4(Veil(Fog(vec3(0.0), vWorld), vWorld), 1.0);
        return;
    }
    vec3 albedo = vColor.rgb;
    vec3 n = normalize(vNormal);
    float puddle = 0.0;
    float fieldTag = step(50.0, vUV.x); // a field patch: x = 100 + metres across its rows, y = how strongly they show
    float leaf = max(vUV.y, 0.0) * (1.0 - fieldTag);
#ifdef FOLIAGE
    if (vUV.y < -9.5) // water (World.Water.cs): rivers carry x = across (-1..1), y = -10 - metres along; still water x = 5
    {
        float still = step(2.0, vUV.x);
        float along = -10.0 - vUV.y;
        vec2 q = mix(vec2(along * 0.45 - Time * 0.9, vUV.x * 1.6), vWorld.xz * 0.45 + vec2(Time * 0.05, Time * 0.04), still);
        float rip = Noise2(q) * 0.6 + Noise2(q * 2.7 + vec2(-Time * 0.3, 3.0)) * 0.4;
        float rad = (vUV.x - 5.0) / 1.12; // still water: 0 at the middle, 1 at the shore
        float shelf = rad + (rip - 0.5) * 0.09;
        float edge = mix(abs(vUV.x), smoothstep(0.08, 1.1, shelf), still);
        vec3 wc = vColor.rgb * mix(vec3(1.0), vec3(1.22, 1.18, 1.04), smoothstep(0.5, 1.0, edge)); // paler shallows by the banks
        float drift = Noise2(vWorld.xz * 0.012 + vec2(Time * 0.004, 0.0)) * 0.6 + Noise2(vWorld.xz * 0.045 + 5.0) * 0.4;
        float bands = floor(drift * 4.0) / 3.0 + smoothstep(0.42, 0.5, fract(drift * 4.0)) / 3.0; // painted: a few tones with soft-edged steps
        wc *= mix(vec3(1.0), mix(vec3(0.86, 0.9, 0.94), vec3(1.12, 1.1, 1.04), clamp(bands, 0.0, 1.0)), still); // still water: broad lighter and darker reaches
        wc = mix(vec3(dot(wc, vec3(0.299, 0.587, 0.114))), wc, Palette.x) * Palette.y;
        vec3 wl = -SunDir;
        vec3 vw = normalize(CameraPos - vWorld);
        float wdist = length(CameraPos - vWorld);
        float wsh = ShadowAt(vWorld + vec3(0.0, ShadowParams.w, 0.0)) * CloudAt(vWorld);
        vec3 wamb = SkyColor;
        // Wave normals from the slope of the moving height; rivers run theirs downstream. Chop and then swell fade with
        // distance, so the far water lies calm instead of shimmering.
        vec2 wp = mix(vec2(along * 0.8 - Time * 1.2, vUV.x * 3.4), vWorld.xz * 0.75, still);
        float chop = 1.0 - smoothstep(25.0, 90.0, wdist);
        float swell = mix(1.0, 0.25, smoothstep(60.0, 420.0, wdist));
        float h0 = Waves(wp, chop);
        vec2 slope = vec2(Waves(wp + vec2(0.12, 0.0), chop), Waves(wp + vec2(0.0, 0.12), chop)) - h0;
        vec3 rn = normalize(vec3(-slope.x * 1.8 * swell, 1.0, -slope.y * 1.8 * swell));
        // Body of the water: turquoise over the shallows, deep blue-green in the middle, lit by sun and sky.
        float shallow = smoothstep(0.24, 0.98, edge);
        vec3 body = mix(vec3(0.015, 0.095, 0.15), vec3(0.09, 0.34, 0.33), shallow);
        body = mix(body, wc * 0.7, 0.25);
        body *= wamb * 1.1 + SunColor * max(wl.y, 0.0) * wsh * 0.9;
        body += vec3(0.05, 0.22, 0.2) * SunColor * pow(max(h0 - 0.45, 0.0), 1.0) * wsh * (0.35 + 0.65 * shallow); // light through the crests
        // What it mirrors, more the flatter you look at it.
        vec3 mir = reflect(-vw, rn);
        mir.y = abs(mir.y);
        float fres = 0.04 + 0.96 * pow(1.0 - max(dot(vw, rn), 0.0), 4.0);
        vec3 wcol = mix(body, SkyMirror(mir), clamp(fres * 1.15 + 0.1, 0.0, 0.92));
        // The sun's path across it: a broad sheen and hard sparks, over 1 so the glow takes them.
        float sd = max(dot(mir, wl), 0.0);
        wcol += (1.0 - 0.65 * shallow) * SunColor * (pow(sd, 60.0) * mix(0.5, 1.4, Look.z) + pow(sd, 600.0) * mix(7.0, 11.0, Look.z)) * wsh; // a silver road under the moon
        float glint = step(0.985, Noise2(wp * 9.0 + vec2(Time * 2.0, -Time))) * pow(sd, 8.0) * chop;
        wcol += SunColor * glint * 5.0 * wsh;
        float streak = (1.0 - smoothstep(0.0, 0.4, abs(vUV.x))) * smoothstep(0.45, 0.75, Noise2(vec2(along * 0.06 - Time * 0.3, vUV.x * 0.7))) * (1.0 - still);
        wcol += (wamb + SunColor * 0.5) * vec3(0.13, 0.15, 0.16) * streak;                                // the bright thread of the current
        float foam = smoothstep(0.8, 1.0, edge) * smoothstep(0.45, 0.75, Noise2(q * 3.0 + 1.0)) * (1.0 - still);
        wcol = mix(wcol, vec3(0.86, 0.88, 0.86) * (wamb + SunColor * 0.6), foam * 0.45);                  // foam at the banks
        float surf = smoothstep(0.66, 1.0, shelf) * (0.55 + 0.35 * sin(shelf * 22.0 - Time * 1.5)) * smoothstep(0.25, 0.5, Noise2(vWorld.xz * 0.3 + Time * 0.05)) * still;
        wcol = mix(wcol, vec3(0.92, 0.94, 0.92) * (wamb + SunColor * 0.6), surf * 0.52);                  // a broken line of surf at the shore
        wcol += vec3(0.25) * Field.w * smoothstep(0.9, 0.97, Noise2(vWorld.xz * 6.0 + vec2(Time * 3.1, -Time * 2.3))); // rain pocks
        // Ice in winter: a cold blue sheet, cracked, darker toward a rim at the banks so it does not melt into the snow.
        float crack = 1.0 - smoothstep(0.0, 0.02, abs(Noise2(vWorld.xz * 0.3) - 0.5));
        vec3 ice = vec3(0.6, 0.72, 0.84) * (1.0 - 0.25 * crack) * mix(1.0, 0.72, smoothstep(0.6, 1.0, edge));
        wcol = mix(wcol, ice * (wamb + SunColor * max(wl.y, 0.0) * wsh), Look.x * 0.85);
        float bankFeather = smoothstep(0.74, 1.04, edge + (rip - 0.5) * 0.11);
        vec3 bankFoam = mix(GroundColor * 1.1, FogColor * 0.85, 0.35);
        bankFoam = mix(bankFoam, vec3(0.86, 0.88, 0.86) * (wamb + SunColor * max(wl.y, 0.0) * wsh), 0.25);
        wcol = mix(wcol, bankFoam, bankFeather * mix(0.46, 0.32, still));
        wcol = ValleyMist(wcol, vWorld);
        gl_FragColor = vec4(Veil(Fog(wcol, vWorld), vWorld), 1.0);
        return;
    }
    if (vUV.y < -2.5 && vUV.y > -3.5) // a window (World.Windows): dark glass by day, lamplight in most at night
    {
        float lit = smoothstep(0.15, 0.55, Look.z) * step(Hash2(floor(vWorld.xz * 1.3)), 0.7);
        if (lit > 0.01)
        {
            vec3 lamp = vec3(1.0, 0.7, 0.34) * (1.5 + 0.15 * sin(Time * 2.3 + vWorld.x * 7.0));
            gl_FragColor = vec4(Veil(Fog(mix(vColor.rgb * 0.4, lamp, lit), vWorld), vWorld), 1.0);
            return;
        }
    }
    else if (vUV.y < -1.5) // a torch flame: unlit, flickering
    {
        float fl = 0.85 + 0.25 * sin(Time * 17.0 + vWorld.x * 3.0) * sin(Time * 9.0 + vWorld.y * 5.0);
        gl_FragColor = vec4(Veil(Fog(vColor.rgb * fl * 1.25, vWorld), vWorld), 1.0);
        return;
    }
    if (vUV.y < -0.5 && vUV.y > -1.5) // masonry; the map's places (tag -1.25, docs/archive/SETTLEMENTS.md) lay finer courses
    {
        float fine = step(vUV.y, -1.1);
        albedo *= Masonry(vWorld * mix(1.0, 2.2, fine), n, length(vWorld - CameraPos) * mix(1.0, 1.5, fine));
    }
    // Command view: leaves on the line of sight to men below are thinned away (dithered), so they show through the wood.
    // The ground map's green channel marks the men; look down the view ray from this leaf to the ground for any.
    // Trees well in front of what the camera looks at are thinned away too, so a near pine never fills the view.
    // An ordered (Bayer) screen-door reads as see-through cloth, not as the sand a random dither makes.
    if (Cut > 0.0 && Field.y > 0.5 && leaf > 0.05 && n.y < 0.999)
    {
        vec3 r = normalize(vWorld - CameraPos);
        float thin = nearCut;
        if (r.y < -0.15)
        {
            float men = 0.0;
            for (int i = 0; i < 5; i++)
            {
                vec3 q = vWorld + r * (float(i) * 2.2 / -r.y);
                men = max(men, texture2D(GroundMap, q.xz * Field.x + 0.5).g);
            }
            thin = max(thin, men * Cut * 0.9);
        }
        vec2 bp = mod(floor(gl_FragCoord.xy), 4.0);
        vec2 b1 = mod(bp, 2.0), b2 = floor(bp / 2.0);
        float bayer = (mod(2.0 * b1.x + 3.0 * b1.y, 4.0) * 4.0 + mod(2.0 * b2.x + 3.0 * b2.y, 4.0) + 0.5) / 16.0;
        if (bayer < thin) discard;
    }
#endif
#ifdef TERRAIN
    if (Field.y < 0.5) // the campaign map: grounded materials (World.Materials.cs) blended by slope over the land's colour
    {
        vec2 w = vWorld.xz;
        vec4 fine = texture2D(Detail, w * 0.12), mid = texture2D(Detail, w * 0.031 + vec2(0.37, 0.61));
        float broad = texture2D(Detail, w * 0.0035).a;
        vec4 patchy = texture2D(Detail, w * 0.0105 + vec2(0.13, 0.71));
        float slope = 1.0 - n.y;
        vec3 grass = MapLandSample(vColor.rgb, fine, mid, broad, patchy), land = grass;
        vec3 earth = mix(land, vec3(0.43, 0.35, 0.26), 0.6) * (0.78 + 0.44 * mix(fine.g, mid.g, 0.4));
        vec3 rock = mix(vec3(0.46, 0.44, 0.41), vec3(0.52, 0.48, 0.42), broad) * (0.66 + 0.6 * mix(fine.b, mid.b, 0.5));
        float wEarth = smoothstep(0.16, 0.3, slope + (mid.g - 0.5) * 0.12);
        float wRock = smoothstep(0.3, 0.5, slope + (mid.b - 0.5) * 0.18);
        albedo = mix(mix(grass, earth, wEarth), rock, wRock);
        albedo = mix(albedo, vColor.rgb, smoothstep(0.75, 0.9, dot(vColor.rgb, vec3(0.333)))); // snow and pale ground keep their own colour
        float own = step(999.0, vUV.x) * clamp(vUV.x - 1000.0, 0.0, 1.0);                     // sand, frost, heath (WM3: Terrain.Own) keep theirs too
        vec3 ownLand = vColor.rgb * (0.86 + 0.28 * patchy.r) * (0.84 + 0.32 * mix(fine.r, mid.r, 0.35));
        albedo = mix(albedo, ownLand, own * (1.0 - 0.7 * wRock));
        albedo *= mix(0.62, 1.0, vColor.a);                                                   // shade in the hollows
    }
    else
    {
        albedo *= mix(vec3(1.0), texture2D(Detail, vUV).rgb, 0.72) * 1.03;
        // Broad swathes tens of metres across, seen from the command view: sun-dried rises, lush dark hollows, a drift in hue.
        float sw = Noise2(vWorld.xz * 0.016 + 7.0) * 0.65 + Noise2(vWorld.xz * 0.045 + 1.0) * 0.35;
        float lush = Noise2(vWorld.xz * 0.028 + 13.0);
        float level = smoothstep(0.8, 0.95, n.y);
        float greenish = smoothstep(-0.02, 0.05, albedo.g - albedo.r);
        float own = greenish * (1.0 - smoothstep(0.55, 0.75, dot(albedo, vec3(0.3, 0.55, 0.15)))); // snow, sand and dry earth keep their own colour (WM3)
        albedo = mix(albedo, mix(albedo * vec3(0.82, 0.96, 0.8), albedo * vec3(1.14, 1.06, 0.7), smoothstep(0.32, 0.72, sw)), level * own);
        albedo *= 0.86 + 0.26 * smoothstep(0.2, 0.8, lush);
        // Broken stone on steep faces, with a band of loose earth at the foot.
        float strata = Noise2(vWorld.xz * 0.54 + vWorld.y * vec2(2.2, 0.9));
        float grade = 1.0 - n.y + 0.13 * (strata - 0.5);
        vec3 shale = mix(vec3(0.31, 0.30, 0.29), vec3(0.53, 0.48, 0.39), strata);
        albedo = mix(albedo, albedo * vec3(1.06, 0.87, 0.73), smoothstep(0.08, 0.24, grade) * own);
        albedo = mix(albedo, shale, smoothstep(0.18, 0.48, grade) * 0.78 * (1.0 - Look.x));
    }
    // Close up, the ground breaks into mottled grass and patches of clover and dry stalks (faded in within ~40 m).
    float eyeDist = length(vWorld - CameraPos);
    float near = Look.y * (1.0 - smoothstep(20.0, 55.0, eyeDist));
    if (near > 0.0)
    {
        float m = Noise2(vWorld.xz * 3.1) * 0.6 + Noise2(vWorld.xz * 9.0) * 0.4;
        albedo *= 1.0 + (m - 0.5) * 0.45 * near;
        // At your feet: fine painterly grass & dirt brushwork with subtle ordered dithering (zero giant blocks).
        float feet = Look.y * (1.0 - smoothstep(10.0, 34.0, eyeDist));
        if (feet > 0.0)
        {
            float fine = Noise2(vWorld.xz * 6.5) * 0.55 + Noise2(vWorld.xz * 19.0 + 5.0) * 0.45;
            albedo *= 1.0 + (fine - 0.5) * 0.34 * feet;
            float dirtN = Noise2(vWorld.xz * 1.4 + 2.0) * 0.65 + Noise2(vWorld.xz * 4.8 + 9.0) * 0.35;
            float dirtMask = smoothstep(0.55, 0.80, dirtN + (fine - 0.5) * 0.24);
            albedo = mix(albedo, albedo * vec3(0.82, 0.74, 0.62), dirtMask * 0.7 * feet);
            // Blade strokes: short dark and light streaks lying with the wind, so the ground has a grain instead of a blur.
            vec2 sp = vec2(vWorld.x * 0.8 + vWorld.z * 0.6, vWorld.z * 0.8 - vWorld.x * 0.6); // not warped: bent streaks read as swirls
            float stroke = Noise2(sp * vec2(22.0, 8.0)) - Noise2(sp * vec2(19.0, 7.0) + 31.0);
            float grassCover = smoothstep(-0.02, 0.05, albedo.g - albedo.r) * (1.0 - dirtMask);
            float grain = smoothstep(0.54, 0.76, fine) - 0.23;
            albedo *= 1.0 + mix(grain * 0.18, stroke * 0.38, grassCover) * feet * (1.0 - Look.x);
        }
        float patch = Noise2(vWorld.xz * 0.35 + 3.0);
        albedo = mix(albedo, albedo * vec3(1.1, 1.05, 0.78), smoothstep(0.6, 0.78, patch) * 0.7 * near * smoothstep(-0.02, 0.05, albedo.g - albedo.r));
        albedo = mix(albedo, albedo * vec3(0.82, 0.95, 0.8), smoothstep(0.62, 0.8, 1.0 - patch) * 0.6 * near * smoothstep(-0.02, 0.05, albedo.g - albedo.r));
    }
    // The battlefield's own wear (WL6): bare, worn earth in patches and along sheep tracks, seen from any distance.
    if (Field.y > 0.5)
    {
        float worn = smoothstep(0.7, 0.8, Noise2(vWorld.xz * 0.045 + 21.0) * 0.75 + Noise2(vWorld.xz * 0.3) * 0.25);
        float track = (1.0 - smoothstep(0.0, 0.025, abs(Noise2(vWorld.xz * 0.012 + 5.0) - 0.5))) * smoothstep(0.4, 0.6, Noise2(vWorld.xz * 0.02 + 9.0));
        albedo = mix(albedo, mix(albedo * 0.8, vec3(0.4, 0.34, 0.25), smoothstep(-0.02, 0.05, albedo.g - albedo.r)) * (0.85 + 0.3 * Noise2(vWorld.xz * 1.7)), max(worn * 0.45, track * 0.4) * smoothstep(0.85, 0.97, n.y) * (1.0 - Look.x));
    }
    // Trampled earth where the fighting has been: bruised grass first, then churned mud, broken up so it is not a smooth stain.
    if (Field.y > 0.5)
    {
        float tr = texture2D(GroundMap, vWorld.xz * Field.x + 0.5).r;
        float clod = Noise2(vWorld.xz * 2.3) * 0.6 + Noise2(vWorld.xz * 7.0 + 3.0) * 0.4;
        float mud = smoothstep(0.1, 0.4, tr + (clod - 0.5) * 0.5 + (Noise2(vWorld.xz * 0.9 + 8.0) - 0.5) * 0.3);
        vec3 earth = mix(vec3(0.31, 0.25, 0.17), vec3(0.41, 0.33, 0.23), smoothstep(0.2, 0.8, clod));
        float wetClod = smoothstep(0.66, 0.72, Noise2(vWorld.xz * 6.5 + 1.0)) * smoothstep(0.3, 0.6, tr);   // dark wet clods
        float bare = smoothstep(0.7, 0.76, Noise2(vWorld.xz * 7.7 + 9.0));                                   // pale scuffed earth
        earth = mix(earth, vec3(0.17, 0.13, 0.09), wetClod * 0.55);
        earth = mix(earth, vec3(0.52, 0.45, 0.33), bare * (1.0 - wetClod) * 0.35);
        earth *= 1.0 - Field.w * 0.25;
        albedo = mix(albedo, albedo * vec3(0.86, 0.8, 0.6), smoothstep(0.0, 0.12, tr) * 0.6); // bruised
        albedo = mix(albedo, earth, mud * 0.88);
    }
    // Rain: standing water in the low flat places.
    if (Field.w > 0.0) puddle = Field.w * smoothstep(0.8, 0.86, Noise2(vWorld.xz * 0.28 + 11.0) * 0.7 + Noise2(vWorld.xz * 1.3) * 0.3) * smoothstep(0.97, 0.995, n.y);
#endif
#ifdef FOLIAGE
    albedo = mix(albedo, albedo * vec3(0.78, 0.74, 0.55), vTrample * 0.6); // bruised, flattened blades
    if (Field.y < 0.5 && fieldTag > 0.5) // map fields: the edge takes the meadow's treatment, the crop keeps its colour
        albedo = mix(MapLand(albedo, vWorld.xz), albedo * (0.86 + 0.28 * texture2D(Detail, vWorld.xz * 0.12).g), smoothstep(0.0, 0.5, vColor.a));
    if (leaf > 0.5 && fieldTag < 0.5) // tree & bush canopies: dithered pixel-art leaf clusters + soft painterly cel-volume
    {
        vec3 lw = floor(vWorld * 10.0) / 10.0;
        float clump = Noise2(vWorld.xz * 1.8 + vWorld.y * 2.2) * 0.55 + Noise2(lw.xz * 5.2 - lw.y * 4.7) * 0.45;
        float leafPx = Hash2(floor(vWorld.xz * 10.0 + vWorld.y * 7.0));
        float top = smoothstep(-0.6, 0.8, n.y);
        float ditherLeaf = Field.y > 0.5 ? (1.0 - smoothstep(14.0, 48.0, length(vWorld - CameraPos))) : 0.0;
        float bandedClump = mix(clump, floor((clump + (leafPx - 0.5) * 0.28) * 3.0 + 0.5) / 3.0, 0.65 * ditherLeaf);
        vec3 volTint = mix(vec3(0.74, 0.88, 0.92), vec3(1.12, 1.08, 0.86), top);
        albedo *= (0.76 + 0.44 * bandedClump) * volTint * mix(0.64, 1.08, top);
    }
#endif
    // The look preset (docs/archive/WORLD_LIFE.md WL0): Palette x = saturation, y = lightness, z = warmth of the land's own colours.
    albedo = mix(vec3(dot(albedo, vec3(0.299, 0.587, 0.114))), albedo, Palette.x) * Palette.y;
    albedo *= vec3(1.0 + Palette.z * 0.07, 1.0 + Palette.z * 0.02, 1.0 - Palette.z * 0.09);
    albedo *= 1.0 - Field.w * 0.22; // wet ground and leaves are darker
    float trodden = step(-0.4, vUV.y) * step(vUV.y, -0.1); // roads (World.Water.cs `Trodden`)
    albedo = mix(albedo, vec3(0.9, 0.92, 0.96), Look.x * smoothstep(0.5, 0.85, n.y) * 0.85 * (1.0 - 0.8 * trodden)); // snow lies on what faces up, little on roads
    albedo *= 1.0 - Look.x * trodden * 0.3; // trodden snow: wet dark slush
    // Grit on the road (the ribbon's colours are smooth bands; without it a road reads as a glossy tube, worst at night):
    // clods a metre across, pebbles, and hoof-churned patches.
    float bankSilt = 0.0;
#ifdef FOLIAGE
    bankSilt = step(abs(vUV.y + 0.48), 0.005);
#endif
    if (trodden > 0.0 || bankSilt > 0.5)
    {
        float grit = Noise2(vWorld.xz * 1.1) * 0.55 + Noise2(vWorld.xz * 4.3 + 7.0) * 0.3 + Noise2(vWorld.xz * 13.0 + 3.0) * 0.15;
        albedo *= mix(1.0, 0.8 + 0.36 * grit, trodden);
        if (bankSilt > 0.5) albedo *= 0.72 + 0.55 * grit; // silt and gravel on the bank
    }
#ifdef FOLIAGE
    if (fieldTag > 0.5) // furrows and crop rows, fading out with distance before they could shimmer
    {
        float rowd = length(vWorld - CameraPos);
        albedo *= 1.0 + sin((vUV.x - 100.0) * 4.49) * 0.12 * vUV.y * (1.0 - smoothstep(35.0, 110.0, rowd)) * (1.0 - Look.x); // only up close; snow hides them
    }
#endif
    vec3 l = -SunDir;
    float ndl = dot(n, l);
    float diffuse = max(ndl, 0.0);
#ifdef FOLIAGE
    diffuse = mix(diffuse, ndl * 0.5 + 0.5, leaf * 0.6); // leaves scatter light: softer terminator
#endif
    float shadow = ShadowAt(vWorld + n * ShadowParams.w) * CloudAt(vWorld);
    // On the battlefield, apply subtle pixel-grid Bayer dithering to shadows and bush/terrain shading so ground & props
    // harmonize with the cel-dithered pixel-art units.
    if (Field.y > 0.5)
    {
        vec2 bp = mod(floor(gl_FragCoord.xy * 0.5), 4.0);
        vec2 b1 = mod(bp, 2.0), b2 = floor(bp / 2.0);
        float bayer = (mod(2.0 * b1.x + 3.0 * b1.y, 4.0) * 4.0 + mod(2.0 * b2.x + 3.0 * b2.y, 4.0) + 0.5) / 16.0 - 0.5;
        float dFade = 1.0 - smoothstep(25.0, 75.0, length(vWorld - CameraPos));
        shadow = mix(shadow, clamp(floor((shadow + bayer * 0.24) * 3.0 + 0.5) / 3.0, 0.0, 1.0), 0.55 * dFade);
        diffuse = mix(diffuse, clamp(floor((diffuse + bayer * 0.14) * 4.0 + 0.5) / 4.0, 0.0, 1.0), 0.45 * dFade);
    }
    float sunUp = clamp(-SunDir.y * 1.4, 0.0, 1.0);
    vec3 wBounce = GroundColor * (0.86 + 0.24 * sunUp) + SunColor * vec3(0.08, 0.10, 0.05) * sunUp;
    wBounce = mix(wBounce, SkyColor * 0.95 + vec3(0.22, 0.25, 0.30) * sunUp, Look.x * 0.70);
    vec3 ambient = mix(wBounce, SkyColor * 1.06, n.y * 0.5 + 0.5);
    vec3 shadowTint = mix(SkyColor * 0.22, vec3(0.0), shadow);
    vec3 col = albedo * max(ambient + shadowTint + SunColor * diffuse * shadow + TorchLight(vWorld + n * 0.3) + GlowLight(vWorld + n * 0.3), vec3(0.0));
    if (Field.w > 0.0)
    {
        // A wet sheen toward the sun, and puddles that mirror the sky.
        vec3 v = normalize(CameraPos - vWorld);
        float spec = pow(max(dot(reflect(-l, n), v), 0.0), 20.0);
        col += SunColor * spec * Field.w * (0.18 + puddle * 0.8) * shadow;
        col = mix(col, mix(col * 0.45, FogColor * 0.7, 0.5), puddle * 0.6);
    }
#ifdef FOLIAGE
    // Backlit leaves glow.
    vec3 toCam = normalize(CameraPos - vWorld);
    col += albedo * SunColor * pow(max(dot(-toCam, l), 0.0), 4.0) * leaf * 0.6 * shadow;
#endif
    col = ValleyMist(col, vWorld);
    gl_FragColor = vec4(Veil(Fog(col, vWorld), vWorld), 1.0);
#endif
}
#endif
