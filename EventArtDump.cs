using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// `--scenes out.png [filter] [winter|night]`: headless, the picture of every event on one PNG at 2x, to look the art over.
public static class EventArtDump
{
    public static void Run(string path, string filter = "", string when = "")
    {
        var shots = new List<(string Id, EventArt Art)>();
        foreach (var f in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Data", "events"), "*.json").OrderBy(f => f))
        {
            var root = JsonNode.Parse(File.ReadAllText(f), documentOptions: new() { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
            foreach (var e in (root as JsonArray ?? root["events"]!.AsArray()))
            {
                string id = (string)e!["id"]!, scene = (string?)e["scene"] ?? "";
                if (filter != "" && !filter.Split(',').Any(q => id.Contains(q) || scene == q)) continue;
                var sky = EventArt.SkyFor(id, scene, when == "night");
                shots.Add((id, new EventArt(id, scene, sky, when == "winter", Style.Sides[0])));
            }
        }
        const int cols = 3, gap = 3;
        int rows = (shots.Count + cols - 1) / cols, w = cols * (EventArt.W + gap) + gap, h = rows * (EventArt.H + gap) + gap;
        var px = new Color[w * h];
        Array.Fill(px, new Color(220, 210, 190));
        for (int n = 0; n < shots.Count; n++)
        {
            var art = shots[n].Art;
            var frame = (Color[])art.Px.Clone();
            art.Animate(3.7f, (x, y, rw, rh, c) =>
            {
                float a = c.A / 255f; // premultiplied, as the screen blends it
                for (int j = y; j < y + rh; j++)
                    for (int i = x; i < Math.Min(EventArt.W, x + rw); i++)
                    {
                        var d = frame[j * EventArt.W + i];
                        frame[j * EventArt.W + i] = new Color((int)(c.R + d.R * (1 - a)), (int)(c.G + d.G * (1 - a)), (int)(c.B + d.B * (1 - a)));
                    }
            });
            int ox = gap + n % cols * (EventArt.W + gap), oy = gap + n / cols * (EventArt.H + gap);
            for (int y = 0; y < EventArt.H; y++) Array.Copy(frame, y * EventArt.W, px, (oy + y) * w + ox, EventArt.W);
        }
        var big = new Color[w * h * 4];
        for (int y = 0; y < h * 2; y++) for (int x = 0; x < w * 2; x++) big[y * w * 2 + x] = px[y / 2 * w + x / 2];
        File.WriteAllBytes(path, Png.Encode(big, w * 2, h * 2));
        Console.WriteLine($"{shots.Count} scenes -> {path}: {string.Join(" ", shots.Select(s => s.Id))}");
    }
}
