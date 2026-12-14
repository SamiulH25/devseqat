using System.Diagnostics;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Immutable rolling snapshot of frame rate, latency percentiles, stage timings, stutters, GPU counters and GC pressure.
public readonly record struct PerfSnapshot(
    int Frames, float AvgFps, float Low1Fps, float MinFps,
    float AvgMs, float P50Ms, float P95Ms, float P99Ms, float MaxMs,
    float UpdateMs, float DrawMs, float PresentMs, float LimitMs,
    int Stutters, int Hitches,
    float AllocKb, float AllocMbPerSec, float HeapMb, int Gen0, int Gen1, int Gen2, int Gen2Delta,
    int DrawCalls, float PrimK, int Targets, string Bottleneck);

/// Native zero-allocation frame telemetry collector (240-frame rolling window, headless-safe for unit tests).
/// Captures real wall-clock frame latency, CPU update/draw, Present/VSync, frame-limiter wait, stutter spikes,
/// GPU draw/primitive/target counters and GC allocations.
public sealed class PerfStats
{
    public const int Window = 240;
    readonly float[] frameMs = new float[Window];
    readonly float[] updateMs = new float[Window];
    readonly float[] drawMs = new float[Window];
    readonly float[] presentMs = new float[Window];
    readonly float[] limitMs = new float[Window];
    readonly float[] allocKb = new float[Window];
    readonly int[] drawCalls = new int[Window];
    readonly int[] prims = new int[Window];
    readonly int[] targets = new int[Window];
    readonly float[] scratch = new float[Window];

    int head, count;
    long lastFrameAt, lastSnapAt, lastLogAt, lastAllocBytes;
    long updStart, drawStart, presStart, limStart;
    float curUpd, curDraw, curPres, curLim;
    int lastGen2, gen2Delta;
    PerfSnapshot snap;

    public static readonly bool LogOn = Environment.GetEnvironmentVariable("IRONFIELD_PERF_LOG") == "1";

    public int Count => count;
    public PerfSnapshot Snapshot => snap;

    /// Frame time (ms) at `age` frames before the latest (0 = oldest shown up to Count-1 = newest).
    public float HistoryMs(int index)
    {
        if (count == 0) return 0;
        int start = count < Window ? 0 : head;
        return frameMs[(start + Math.Clamp(index, 0, count - 1)) % Window];
    }

    public void BeginUpdate() => updStart = Stopwatch.GetTimestamp();
    public void EndUpdate() { if (updStart != 0) curUpd = (float)Stopwatch.GetElapsedTime(updStart).TotalMilliseconds; }
    public void BeginDraw() => drawStart = Stopwatch.GetTimestamp();
    public void EndDraw() { if (drawStart != 0) curDraw = (float)Stopwatch.GetElapsedTime(drawStart).TotalMilliseconds; }
    public void BeginPresent() => presStart = Stopwatch.GetTimestamp();
    public void EndPresent() { if (presStart != 0) curPres = (float)Stopwatch.GetElapsedTime(presStart).TotalMilliseconds; }
    public void BeginLimit() => limStart = Stopwatch.GetTimestamp();
    public void EndLimit() { if (limStart != 0) curLim = (float)Stopwatch.GetElapsedTime(limStart).TotalMilliseconds; }

    /// Record one completed frame using wall-clock Stopwatch timing (called right after Present + LimitFrames).
    public void EndFrame(bool sampleMetrics, int calls = 0, int primCount = 0, int targetCount = 0)
    {
        long now = Stopwatch.GetTimestamp();
        if (lastFrameAt == 0)
        {
            lastFrameAt = lastSnapAt = lastLogAt = now;
            lastAllocBytes = GC.GetTotalAllocatedBytes(false);
            lastGen2 = GC.CollectionCount(2);
            return;
        }
        float ms = (float)Stopwatch.GetElapsedTime(lastFrameAt, now).TotalMilliseconds;
        lastFrameAt = now;
        float kb = 0;
        if (sampleMetrics)
        {
            long allocNow = GC.GetTotalAllocatedBytes(false);
            kb = lastAllocBytes > 0 ? MathF.Max(0, (allocNow - lastAllocBytes) / 1024f) : 0;
            lastAllocBytes = allocNow;
        }
        Record(ms, curUpd, curDraw, curPres, curLim, kb, calls, primCount, targetCount);
        curUpd = curDraw = curPres = curLim = 0;

        if (sampleMetrics && Stopwatch.GetElapsedTime(lastSnapAt, now).TotalSeconds >= 0.20)
        {
            lastSnapAt = now;
            int g2 = GC.CollectionCount(2);
            gen2Delta = g2 - lastGen2;
            lastGen2 = g2;
            snap = Compute();
        }
        if (LogOn && Stopwatch.GetElapsedTime(lastLogAt, now).TotalSeconds >= 1.0)
        {
            lastLogAt = now;
            snap = Compute();
            Console.WriteLine(FormatLine(snap));
        }
    }

    /// Push a synthetic or measured sample into the ring buffer (also used directly by unit tests).
    public void Record(float totalMs, float updMs = 0, float drwMs = 0, float prsMs = 0, float limMs = 0,
        float allocKilobytes = 0, int calls = 0, int primCount = 0, int targetCount = 0)
    {
        int i = head;
        frameMs[i] = MathF.Max(0.01f, totalMs);
        updateMs[i] = MathF.Max(0, updMs);
        drawMs[i] = MathF.Max(0, drwMs);
        presentMs[i] = MathF.Max(0, prsMs);
        limitMs[i] = MathF.Max(0, limMs);
        allocKb[i] = MathF.Max(0, allocKilobytes);
        drawCalls[i] = calls;
        prims[i] = primCount;
        targets[i] = targetCount;
        head = (head + 1) % Window;
        if (count < Window) count++;
    }

    /// Recompute averages, percentiles (P50/P95/P99/Max), 1% low FPS, stutter counts and bottleneck diagnosis.
    public PerfSnapshot Compute()
    {
        int n = count;
        if (n == 0) return default;
        float sumF = 0, sumU = 0, sumD = 0, sumP = 0, sumL = 0, sumAlloc = 0;
        long sumCalls = 0, sumPrims = 0, sumTargets = 0;
        for (int i = 0; i < n; i++)
        {
            float f = frameMs[i];
            scratch[i] = f;
            sumF += f; sumU += updateMs[i]; sumD += drawMs[i]; sumP += presentMs[i]; sumL += limitMs[i];
            sumAlloc += allocKb[i];
            sumCalls += drawCalls[i]; sumPrims += prims[i]; sumTargets += targets[i];
        }
        Array.Sort(scratch, 0, n);
        float p50 = scratch[n / 2];
        float p95 = scratch[Math.Min(n - 1, (int)(n * 0.95f))];
        float p99 = scratch[Math.Min(n - 1, (int)(n * 0.99f))];
        float max = scratch[n - 1];
        float avgMs = sumF / n;
        float stutterCut = MathF.Max(20f, p50 * 2f);
        int stutters = 0, hitches = 0;
        for (int i = 0; i < n; i++)
        {
            if (frameMs[i] >= stutterCut) stutters++;
            if (frameMs[i] >= 33.33f) hitches++;
        }
        float avgFps = 1000f / MathF.Max(0.01f, avgMs);
        float low1Fps = 1000f / MathF.Max(0.01f, p99);
        float minFps = 1000f / MathF.Max(0.01f, max);
        float avgAllocKb = sumAlloc / n;
        float avgU = sumU / n, avgD = sumD / n, avgP = sumP / n, avgL = sumL / n;
        string bottleneck = hitches > 0 || stutters >= 3 || p99 > MathF.Max(20f, p50 * 2.2f) ? "STUTTER"
            : avgL > avgMs * 0.35f ? "LIMIT"
            : avgU + avgD > avgMs * 0.72f ? "CPU"
            : avgP > avgMs * 0.45f ? "GPU/VSYNC"
            : "SMOOTH";
        return snap = new PerfSnapshot(
            n, avgFps, low1Fps, minFps,
            avgMs, p50, p95, p99, max,
            avgU, avgD, avgP, avgL,
            stutters, hitches,
            avgAllocKb, avgAllocKb * avgFps / 1024f, GC.GetTotalMemory(false) / 1048576f,
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), gen2Delta,
            (int)(sumCalls / n), sumPrims / (float)n / 1000f, (int)(sumTargets / n), bottleneck);
    }

    public static string FormatLine(in PerfSnapshot s) =>
        $"perf ({s.Frames}f): {s.AvgFps:0.0} fps (1% {s.Low1Fps:0.0}, min {s.MinFps:0.0}) | " +
        $"lat {s.AvgMs:0.00} ms (p50 {s.P50Ms:0.00}, p95 {s.P95Ms:0.00}, p99 {s.P99Ms:0.00}, max {s.MaxMs:0.00}) | " +
        $"upd {s.UpdateMs:0.00} drw {s.DrawMs:0.00} prs {s.PresentMs:0.00} lim {s.LimitMs:0.00} | " +
        $"stutters {s.Stutters} (hitches {s.Hitches}) | calls {s.DrawCalls} tris {s.PrimK:0.0}k rt {s.Targets} | " +
        $"alloc {s.AllocKb:0.0} KB/f ({s.AllocMbPerSec:0.0} MB/s) gc {s.Gen0}/{s.Gen1}/{s.Gen2} [{s.Bottleneck}]";

    /// Build a multi-line diagnostic report saved by Shift+F8 into Settings.Folder.
    public string FormatReport(string mode, string quality, int width, int height, bool vsync, int frameLimit, string adapter)
    {
        var s = Compute();
        var sb = new StringBuilder();
        sb.AppendLine($"Ironfield Performance Report, {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"OS: {Environment.OSVersion}  64-bit: {Environment.Is64BitProcess}  .NET {Environment.Version}  CPUs: {Environment.ProcessorCount}");
        sb.AppendLine($"Adapter: {adapter}  Resolution: {width}x{height}  Quality: {quality}  Mode: {mode}");
        sb.AppendLine($"Pacing: VSync={vsync}  FrameLimit={(frameLimit > 0 ? frameLimit.ToString() : "None")}  Borderless={Settings.Current.Borderless}  Fullscreen={Settings.Current.Fullscreen}");
        sb.AppendLine($"Window: {s.Frames} frames  Status: {s.Bottleneck}");
        sb.AppendLine($"FPS:     avg {s.AvgFps:0.1}  |  1% low {s.Low1Fps:0.1}  |  min {s.MinFps:0.1}");
        sb.AppendLine($"Latency: avg {s.AvgMs:0.00} ms  |  p50 {s.P50Ms:0.00} ms  |  p95 {s.P95Ms:0.00} ms  |  p99 {s.P99Ms:0.00} ms  |  max {s.MaxMs:0.00} ms");
        sb.AppendLine($"Stages:  update {s.UpdateMs:0.00} ms  |  draw {s.DrawMs:0.00} ms  |  present {s.PresentMs:0.00} ms  |  limit {s.LimitMs:0.00} ms");
        sb.AppendLine($"Stutter: {s.Stutters} spikes (>2x median or >=20 ms)  |  {s.Hitches} hitches (>=33.3 ms)");
        sb.AppendLine($"Render:  {s.DrawCalls} draw calls/f  |  {s.PrimK:0.1}k prims/f  |  {s.Targets} render targets/f");
        sb.AppendLine($"Memory:  heap {s.HeapMb:0.0} MB  |  alloc {s.AllocKb:0.1} KB/f ({s.AllocMbPerSec:0.1} MB/s)  |  GC gen0={s.Gen0} gen1={s.Gen1} gen2={s.Gen2}");
        return sb.ToString();
    }

    public string? SaveReport(string mode, string quality, int width, int height, bool vsync, int frameLimit, string adapter)
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            string name = $"perf-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
            string path = Path.Combine(Settings.Folder, name);
            File.WriteAllText(path, FormatReport(mode, quality, width, height, vsync, frameLimit, adapter));
            return name;
        }
        catch (Exception e) { Console.WriteLine("perf report failed: " + e.Message); return null; }
    }
}

/// Native in-game performance overlay drawn by ScreenHost (Compact = level 1, Full + sparkline = level 2).
/// Toggled with F8; Shift+F8 writes a full diagnostic snapshot to Settings.Folder.
sealed class PerfOverlay
{
    readonly Ui ui;
    string savedNote = "";
    float savedUntil;

    public PerfOverlay(SpriteBatch sb, Art art, PixelFont font) => ui = new Ui(sb, art, font);

    public void NotifySaved(string file, float now) { savedNote = $"SAVED {file.ToUpperInvariant()}"; savedUntil = now + 3.2f; }

    static Color LatencyColor(float ms) =>
        ms <= 8.5f ? Style.Ok : ms <= 16.7f ? Style.Accent : ms <= 33.3f ? Style.Orange : Style.Bad;

    static Color StatusColor(string status) => status switch
    {
        "SMOOTH" => Style.Ok,
        "LIMIT" => Style.Friendly,
        "STUTTER" => Style.Bad,
        _ => Style.Warn,
    };

    public void Draw(GraphicsDevice gd, PerfStats stats, int level, string mode, Quality quality, float lod, float now)
    {
        if (level <= 0 || stats.Count == 0) return;
        var s = stats.Snapshot.Frames > 0 ? stats.Snapshot : stats.Compute();
        ui.Begin(gd.Viewport, Point.Zero, false);
        if (level == 1) DrawCompact(s, now);
        else DrawFull(gd, stats, s, mode, quality, lod, now);
        ui.End();
    }

    void DrawCompact(in PerfSnapshot s, float now)
    {
        string text = $"{s.AvgFps:0} FPS  |  {s.AvgMs:0.0} MS  |  1% {s.Low1Fps:0}  |  P99 {s.P99Ms:0.0} MS";
        if (s.Stutters > 0) text += $"  |  {s.Stutters} SPK";
        int pad = ui.U(5), h = ui.U(14), w = ui.TW(text, 1) + pad * 2;
        var r = new Rectangle(ui.U(4), ui.H - h - ui.U(4), w, h);
        ui.Rect(r, new Color(12, 13, 16, 205));
        ui.Frame(r, LatencyColor(s.P99Ms) * 0.65f, 1);
        ui.Text(text, r.X + pad, r.Y + ui.U(3), LatencyColor(s.AvgMs), 1);
        if (now < savedUntil && savedNote.Length > 0)
            ui.Text(savedNote, r.Right + ui.U(6), r.Y + ui.U(3), Style.Accent, 1);
    }

    void DrawFull(GraphicsDevice gd, PerfStats stats, in PerfSnapshot s, string mode, Quality quality, float lod, float now)
    {
        var st = Settings.Current;
        string os = OperatingSystem.IsWindows() ? "WIN" : OperatingSystem.IsMacOS() ? "MAC" : "LIN";
        var pp = gd.PresentationParameters;
        string cap = st.FrameLimit > 0 ? $"CAP {st.FrameLimit}" : "UNCAP";
        string hdr = $"PERF · {os} · {pp.BackBufferWidth}X{pp.BackBufferHeight} · {quality.ToString().ToUpperInvariant()} · {(st.VSync ? "VSYNC" : "NOVSYNC")} · {cap}";
        string l1 = $"FPS   {s.AvgFps,5:0.0}   1% LOW {s.Low1Fps,5:0.0}   MIN {s.MinFps,5:0.0}";
        string l2 = $"LAT   {s.AvgMs,5:0.1}   P95 {s.P95Ms,5:0.1}   P99 {s.P99Ms,5:0.1}   MAX {s.MaxMs,5:0.1} MS";
        string l3 = $"TIME  UPD {s.UpdateMs:0.1}  DRW {s.DrawMs:0.1}  PRS {s.PresentMs:0.1}  LIM {s.LimitMs:0.1} MS";
        string l4 = $"GPU   CALLS {s.DrawCalls}   TRIS {s.PrimK:0.0}K   RT {s.Targets}" + (mode == "Battle" ? $"   LOD {lod * 100:0}%" : "");
        string l5 = $"MEM   {s.HeapMb:0} MB   ALLOC {s.AllocKb:0} KB/F ({s.AllocMbPerSec:0.1} MB/S)   GC {s.Gen0}/{s.Gen1}/{s.Gen2}";
        string foot = now < savedUntil && savedNote.Length > 0 ? savedNote
            : $"SPK {s.Stutters}  HITCH {s.Hitches}   |   F8 MODE · SHIFT+F8 SAVE";

        int pad = ui.U(7), lh = ui.U(12), graphH = ui.U(34);
        int textW = Math.Max(ui.TW(hdr, 1) + ui.U(54), Math.Max(ui.TW(l2, 1), Math.Max(ui.TW(l5, 1), ui.U(248))));
        int w = textW + pad * 2;
        int h = pad * 2 + lh * 7 + graphH + ui.U(8);
        int x = ui.U(6), y = ui.U(34);
        var panel = new Rectangle(x, y, w, h);

        ui.Rect(panel, new Color(11, 12, 16, 224));
        ui.Frame(panel, Style.PanelEdge, 1);
        ui.Rect(new Rectangle(x + 1, y + 1, w - 2, lh + ui.U(2)), new Color(24, 26, 34, 220));

        int ty = y + ui.U(3);
        ui.Text(hdr, x + pad, ty, Style.Text, 1);
        ui.TextR(s.Bottleneck, panel.Right - pad, ty, StatusColor(s.Bottleneck), 1);
        ty += lh + ui.U(3);
        ui.Text(l1, x + pad, ty, LatencyColor(s.AvgMs), 1); ty += lh;
        ui.Text(l2, x + pad, ty, LatencyColor(s.P99Ms), 1); ty += lh;
        ui.Text(l3, x + pad, ty, Style.Text, 1); ty += lh;
        ui.Text(l4, x + pad, ty, Style.Dim, 1); ty += lh;
        ui.Text(l5, x + pad, ty, s.Gen2Delta > 0 ? Style.Bad : Style.Dim, 1); ty += lh + ui.U(2);

        // Live frame-time sparkline (capped at 40 ms full-height, with 6.9 ms [144 Hz] and 16.7 ms [60 Hz] reference lines).
        var gr = new Rectangle(x + pad, ty, w - pad * 2, graphH);
        ui.Rect(gr, new Color(6, 7, 10, 230));
        ui.Frame(gr, Color.White * 0.14f, 1);
        const float maxScaleMs = 40f;
        int y60 = gr.Bottom - Math.Clamp((int)(16.67f / maxScaleMs * (gr.Height - 2)), 1, gr.Height - 2);
        int y144 = gr.Bottom - Math.Clamp((int)(6.94f / maxScaleMs * (gr.Height - 2)), 1, gr.Height - 2);
        ui.Rect(new Rectangle(gr.X + 1, y60, gr.Width - 2, 1), Style.Accent * 0.28f);
        ui.Rect(new Rectangle(gr.X + 1, y144, gr.Width - 2, 1), Style.Ok * 0.25f);

        int n = stats.Count;
        int bars = Math.Min(n, Math.Max(1, gr.Width - 2));
        int barW = Math.Max(1, (gr.Width - 2) / Math.Max(1, bars));
        int first = n - bars;
        for (int i = 0; i < bars; i++)
        {
            float ms = stats.HistoryMs(first + i);
            int bh = Math.Clamp((int)MathF.Ceiling(ms / maxScaleMs * (gr.Height - 2)), 1, gr.Height - 2);
            int bx = gr.Right - 1 - (bars - i) * barW;
            if (bx < gr.X + 1) continue;
            ui.Rect(new Rectangle(bx, gr.Bottom - 1 - bh, Math.Max(1, barW), bh), LatencyColor(ms));
        }

        ty = gr.Bottom + ui.U(3);
        ui.Text(foot, x + pad, ty, now < savedUntil ? Style.Accent : s.Stutters > 0 ? Style.Warn : Style.Dim, 1);
    }
}
