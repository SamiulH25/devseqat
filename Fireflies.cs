using Microsoft.Xna.Framework;

namespace Ironfield;

/// Fireflies on warm, dry nights, in battle and on the map: swarms over fixed cells of the ground, each swarm a small light.
/// Drawing only; placed from a hash and the clock, so there is nothing to keep or save.
sealed class Fireflies
{
    const int PerSwarm = 11;
    readonly List<(Vector3 At, float Lit, float Size)> flies = new();
    readonly List<(Vector4 Light, float Far)> swarms = new();

    /// Gather the swarms within `radius` of `focus`. `scale` 1 = battle metres; the map draws them larger.
    public void Gather(Terrain terrain, Vector2 focus, float radius, float cell, float scale, float time, float amount)
    {
        flies.Clear(); swarms.Clear();
        if (amount <= 0.02f) return;
        int x0 = (int)MathF.Floor((focus.X - radius) / cell), x1 = (int)MathF.Floor((focus.X + radius) / cell);
        int z0 = (int)MathF.Floor((focus.Y - radius) / cell), z1 = (int)MathF.Floor((focus.Y + radius) / cell);
        for (int cx = x0; cx <= x1; cx++)
        for (int cz = z0; cz <= z1; cz++)
        {
            uint h = Hash((uint)(cx * 73856093 ^ cz * 19349663));
            if ((h & 7) > 4) continue; // gaps between swarms
            var mid = new Vector2(cx + (h >> 3 & 255) / 255f, cz + (h >> 11 & 255) / 255f) * cell;
            float far = Vector2.Distance(mid, focus), fade = amount * Math.Clamp((radius - far) / (radius * 0.25f), 0, 1);
            if (fade <= 0.02f || terrain.WaterDepth(mid) > 0.2f) continue;
            float ground = terrain.Height(mid), sum = 0;
            for (int i = 0; i < PerSwarm; i++)
            {
                uint f = Hash(h + (uint)i * 2654435761u);
                float ph = (f & 1023) / 1023f * MathF.Tau, r = (0.6f + (f >> 10 & 255) / 255f * 3f) * scale;
                var p = mid + new Vector2(MathF.Cos(ph + time * 0.23f) * r + MathF.Sin(time * 0.9f + ph * 3) * 0.5f * scale,
                    MathF.Sin(ph * 2 + time * 0.19f) * r + MathF.Cos(time * 0.7f + ph * 5) * 0.5f * scale);
                float up = (0.4f + (f >> 18 & 255) / 255f * 1.5f + MathF.Sin(time * 1.1f + ph) * 0.3f) * scale;
                float blink = Math.Clamp(0.35f + 0.9f * MathF.Sin(time * (1.1f + (f >> 26 & 7) * 0.13f) + ph * 7), 0, 1);
                sum += blink;
                if (blink > 0.03f) flies.Add((new Vector3(p.X, MathF.Max(terrain.Height(p), ground) + up, p.Y), blink * fade, scale));
            }
            swarms.Add((new Vector4(mid.X, ground + 1.1f * scale, mid.Y, fade * (0.45f + sum / PerSwarm)), far));
        }
        swarms.Sort((a, b) => a.Far.CompareTo(b.Far));
    }

    /// Hand the swarms nearest the focus to the shaders as lights (none on Low quality).
    public void Light(Shading sh, Quality quality, float reach)
    {
        Array.Clear(sh.Flies);
        sh.FlyReach = reach;
        int n = quality == Quality.High ? sh.Flies.Length : quality == Quality.Medium ? sh.Flies.Length / 2 : 0;
        for (int i = 0; i < Math.Min(n, swarms.Count); i++) sh.Flies[i] = swarms[i].Light;
    }

    /// The glowing bodies, into the puppet's soft batch.
    public void Draw(Puppet puppet, Vector3 eye)
    {
        foreach (var (at, lit, size) in flies)
            puppet.Glow(at, 0.8f * size * Math.Clamp(Vector3.Distance(at, eye) / 16, 0.2f, 1), new Color(206, 250, 90) * lit); // one by the eye stays a spark
    }

    static uint Hash(uint x)
    {
        x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b;
        return x ^ x >> 16;
    }
}
