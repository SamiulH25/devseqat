// The glow chain and the sun's shafts, run before post.glsl. Scene colours are HDR (half float), so only what is truly
// bright (sun, clouds round it, glitter on water, spells, fire) passes the threshold.
// Bright: threshold and halve. Down: halve. Up: spread a level and add it to the next finer one (additive blend).
// Shafts: smear the bright picture away from the sun, so ridges, trees and men cut rays out of its light.
// Texel = 1 / source size. Param: xy = the sun on screen (uv), z = bright threshold.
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
vec3 Tap(float x, float y) { return texture2D(Source, vUV + vec2(x, y) * Texel).rgb; }

void main()
{
#ifdef SHAFTS
    vec2 step_ = (Param.xy - vUV) / 48.0;
    vec2 uv = vUV;
    vec3 sum = vec3(0.0);
    float w = 1.0;
    for (int i = 0; i < 48; i++)
    {
        sum += texture2D(Source, clamp(uv, vec2(0.0), vec2(1.0))).rgb * w;
        uv += step_;
        w *= 0.955;
    }
    gl_FragColor = vec4(sum / 20.0, 1.0);
#else
#ifdef UP
    vec3 c = Tap(-1.0, -1.0) + Tap(1.0, -1.0) + Tap(-1.0, 1.0) + Tap(1.0, 1.0);
    c += 2.0 * (Tap(0.0, -1.0) + Tap(0.0, 1.0) + Tap(-1.0, 0.0) + Tap(1.0, 0.0)) + 4.0 * Tap(0.0, 0.0);
    gl_FragColor = vec4(c / 16.0, 1.0);
#else
    vec3 c = (Tap(-1.0, -1.0) + Tap(1.0, -1.0) + Tap(-1.0, 1.0) + Tap(1.0, 1.0)) * 0.25;
#ifdef BRIGHT
    float top = max(c.r, max(c.g, c.b));
    c *= max(top - Param.z, 0.0) / max(top, 0.001);
    c = min(c, vec3(6.0)); // one white-hot pixel must not flood the screen
#endif
    gl_FragColor = vec4(c, 1.0);
#endif
#endif
}
#endif
