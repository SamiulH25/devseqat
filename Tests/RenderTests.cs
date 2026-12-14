using Microsoft.Xna.Framework;

namespace Ironfield;

public static partial class SelfTest
{
    /// The view rotates the light in screen space. A coastal river must clear its bed without lying on the sea plane.
    static void RenderMath()
    {
        var sun = Vector3.Normalize(new Vector3(-1, -1, 0));
        var front = Sky.ScreenLight(Matrix.Identity, sun);
        var back = Sky.ScreenLight(Matrix.CreateRotationY(MathF.PI), sun);
        Check(front.X > 0 && front.Y < 0 && MathF.Abs(front.X + back.X) < 0.001f && back.Y < 0, "orbit reverses horizontal contact light only");
        Check(Sky.ScreenLight(Matrix.Identity, Vector3.UnitZ) == Vector2.Zero, "no ray looking into light");
        Check(World.ChannelLevel(3, 2, 0) == 3, "preserve clear channel");
        Check(World.ChannelLevel(-1, 1, 0) > 1, "raised river bed stays covered");
        float mouth = World.ChannelLevel(-2, -3, 0);
        Check(mouth < 0 && mouth > -0.1f, "river meets sea just below its surface");
        var box = new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 5, 10));
        Check(World.BoxDistSq(box, new Vector3(0, 2, 0)) == 0f, "point inside box has zero distance");
        Check(MathF.Abs(World.BoxDistSq(box, new Vector3(15, 2, 0)) - 25f) < 1e-4f, "face distance squared matches axis gap");
        Check(MathF.Abs(World.BoxDistSq(box, new Vector3(13, 9, -10)) - 25f) < 1e-4f, "corner distance squared sums excess axes");
    }

    /// The native performance monitor tracks rolling FPS, latency percentiles, stage timings, stutters and ring wrap.
    static void PerfStatsTracksLatency()
    {
        var p = new PerfStats();
        for (int i = 0; i < 98; i++) p.Record(7.0f, updMs: 1.0f, drwMs: 2.5f, prsMs: 3.0f, limMs: 0.5f, allocKilobytes: 12f, calls: 200, primCount: 80_000, targetCount: 6);
        p.Record(25.0f, updMs: 1.5f, drwMs: 3.5f, prsMs: 20.0f, limMs: 0f, allocKilobytes: 20f, calls: 200, primCount: 80_000, targetCount: 6);
        p.Record(40.0f, updMs: 2.0f, drwMs: 4.0f, prsMs: 34.0f, limMs: 0f, allocKilobytes: 30f, calls: 200, primCount: 80_000, targetCount: 6);
        var s = p.Compute();
        Check(s.Frames == 100, "perf window counts recorded frames");
        Check(MathF.Abs(s.P50Ms - 7.0f) < 0.01f, "perf median stays at steady frame time");
        Check(s.P99Ms >= 25.0f && MathF.Abs(s.MaxMs - 40.0f) < 0.01f, "perf p99 and max capture latency spikes");
        Check(s.Low1Fps <= 40.1f && s.MinFps <= 25.1f, "perf 1% low and min FPS reflect spikes");
        Check(s.Stutters == 2 && s.Hitches == 1, "perf counts stutters (>2x median / >=20ms) and hitches (>=33.3ms)");
        Check(s.Bottleneck == "STUTTER", "perf diagnoses stutter spikes");
        Check(s.DrawCalls == 200 && MathF.Abs(s.PrimK - 80f) < 0.1f && s.Targets == 6, "perf averages GPU draw counters");

        var smooth = new PerfStats();
        for (int i = 0; i < PerfStats.Window + 20; i++)
            smooth.Record(6.944f, updMs: 1.0f, drwMs: 2.5f, prsMs: 2.5f, limMs: 0.944f, allocKilobytes: 4f, calls: 150, primCount: 50_000, targetCount: 4);
        var ok = smooth.Compute();
        Check(ok.Frames == PerfStats.Window, "perf ring caps at window size");
        Check(ok.AvgFps > 143f && ok.AvgFps < 145f, "perf computes smooth 144 FPS average");
        Check(ok.Stutters == 0 && ok.Hitches == 0 && ok.Bottleneck == "SMOOTH", "perf reports smooth pacing with no stutters");
        Check(MathF.Abs(smooth.HistoryMs(0) - 6.944f) < 0.01f && MathF.Abs(smooth.HistoryMs(PerfStats.Window - 1) - 6.944f) < 0.01f, "perf history wraps cleanly");
        string line = PerfStats.FormatLine(ok);
        string report = smooth.FormatReport("Battle", "High", 1920, 1080, true, 144, "TestGPU");
        Check(line.Contains("fps") && line.Contains("[SMOOTH]"), "perf log line formats FPS and status");
        Check(report.Contains("Latency:") && report.Contains("Stages:") && report.Contains("TestGPU"), "perf report includes latency, stages and adapter");
    }
}
