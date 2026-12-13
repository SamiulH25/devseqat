using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// MapScreen: the war table's map, inked from the campaign's own geography: coast and waves, lakes and rivers, woods, hills,
/// ridges and marsh as little drawings, and the roads dashed across it.
partial class MapScreen
{
    Texture2D? warMap;
    (object Map, int W, int H, float U, float V, float Du, float Dv) warMapKey;

    /// The piece of the world at minimap coordinates (u, v, du, dv), drawn w x h art pixels.
    Texture2D WarMap(int w, int h, float u, float v, float du, float dv)
    {
        var key = ((object)C.Map, w, h, u, v, du, dv);
        if (warMap != null && warMapKey.Equals(key)) return warMap;
        var map = C.Map;
        float range = terrain.MinimapRange;
        Vector2 World_(float x, float y) => World.MinimapToWorld(new Vector2(u + x / w * du, v + y / h * dv), range);
        Vector2 Px(Vector2 p)
        {
            var m = World.WorldToMinimap(p, range);
            return new Vector2((m.X - u) / du * w, (m.Y - v) / dv * h);
        }
        float perPx = du * 2 * range / w; // world units to one art pixel
        var px = new Color[w * h];
        var sea = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) sea[y * w + x] = map.Landness(World_(x + 0.5f, y + 0.5f)) < 0.5f;
        bool Sea(int x, int y) => sea[Math.Clamp(y, 0, h - 1) * w + Math.Clamp(x, 0, w - 1)];
        bool Near(int x, int y, int r, bool want) => Sea(x - r, y) == want || Sea(x + r, y) == want || Sea(x, y - r) == want || Sea(x, y + r) == want;

        var ink = new Color(72, 50, 32);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float blot = Terrain.Noise(x * 0.035f, y * 0.035f, 7), grain = ((x * 73 + y * 151) & 15) / 15f;
                Color c;
                if (!sea[y * w + x]) c = Color.Lerp(new Color(188, 160, 114), new Color(226, 206, 160), Math.Clamp(blot + grain * 0.12f, 0, 1));
                else
                {
                    c = Color.Lerp(new Color(96, 112, 108), new Color(118, 132, 124), Math.Clamp(blot + grain * 0.12f, 0, 1));
                    if (Near(x, y, 4, false) && !Near(x, y, 2, false)) c = Color.Lerp(c, new Color(186, 190, 170), 0.55f); // the surf line
                    else if (x % 17 < 5 && (y + (x / 17 % 2) * 4) % 9 == (x % 17 is 0 or 4 ? 1 : 0)) c = Color.Lerp(c, new Color(190, 196, 178), 0.35f); // waves
                }
                if (Near(x, y, 1, !sea[y * w + x])) c = ink;
                px[y * w + x] = c;
            }

        void Dot(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < w && y < h && !sea[y * w + x]) px[y * w + x] = c; }
        void Stroke(Vector2 a, Vector2 b, Color c, int thick, ref float run, int dash = 0)
        {
            if (MathF.Max(a.X, b.X) < -4 || MathF.Min(a.X, b.X) > w + 4 || MathF.Max(a.Y, b.Y) < -4 || MathF.Min(a.Y, b.Y) > h + 4) return;
            int n = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b)));
            float step = Vector2.Distance(a, b) / n;
            for (int i = 0; i <= n; i++, run += step)
            {
                if (dash > 0 && (int)run % (dash * 2) >= dash) continue;
                var p = Vector2.Lerp(a, b, i / (float)n);
                for (int k = 0; k < thick * thick; k++) Dot((int)p.X + k % thick, (int)p.Y + k / thick, c);
            }
        }

        var water = new Color(78, 108, 122);
        foreach (var river in map.Rivers)
        {
            float run = 0;
            for (int i = 1; i < river.Path.Length; i++) Stroke(Px(river.Path[i - 1]), Px(river.Path[i]), water, 2, ref run);
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (map.InLake(World_(x + 0.5f, y + 0.5f))) Dot(x, y, water);

        // The drawings: a jittered grid, each cell taking what grows or rises there.
        void Stamp(int x, int y, string[] rows, Color dark, Color light)
        {
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++)
                    if (rows[j][i] != '.') Dot(x - rows[j].Length / 2 + i, y - rows.Length / 2 + j, rows[j][i] == 'X' ? dark : light);
        }
        string[] tree = { "..X..", ".XoX.", "XoooX", ".XXX.", "..X.." }, pine = { "..X..", ".XoX.", ".XoX.", "XoooX", "..X.." },
            hill = { "...XXX...", ".XXoooXX.", "X.......X" }, peak = { ".....X.....", "....XoX....", "...XooXX...", "..XoooXXX..", ".XoooooXXX.", "XoooooooXXX" },
            tuft = { "X.X.X", ".XXX.", "ooooo" }, dune = { "..XXX..", "XX...XX" };
        const int cell = 9;
        for (int gy = 0; gy * cell < h; gy++)
            for (int gx = 0; gx * cell < w; gx++)
            {
                int n = (gx * 374761 + gy * 668265) & 0x7fffff, x = gx * cell + n % 5 + (gy % 2) * 4, y = gy * cell + (n >> 6) % 5;
                if (x >= w || y >= h || Sea(x, y) || Near(x, y, 4, true)) continue;
                var at = World_(x, y);
                if (map.InLake(at, perPx * 4) || map.NearRoad(at, perPx * 4) || map.RiverDist(at) < perPx * 5) continue;
                if (map.Ridges.Count > 0 && map.RidgeDist(at) < map.Ridges[0].Width * 0.7f) { Stamp(x, y, peak, ink, new Color(160, 138, 108)); continue; }
                switch (map.ProvinceAt(at).Kind)
                {
                    case "Forest": Stamp(x, y, (n & 1) == 0 ? tree : pine, new Color(62, 70, 40), new Color(112, 120, 66)); break;
                    case "Hills" when n % 3 != 0: Stamp(x, y, hill, new Color(116, 86, 54), new Color(196, 166, 118)); break;
                    case "Marsh" when n % 2 == 0: Stamp(x, y, tuft, new Color(84, 90, 58), water); break;
                    case "Steppe" or "Badlands" when n % 4 == 0: Stamp(x, y, dune, new Color(146, 112, 70), ink); break;
                    case "Meadow" when n % 11 == 0: Stamp(x, y, tree, new Color(78, 86, 46), new Color(134, 140, 80)); break;
                    case "Farmland" when n % 7 == 0: Stamp(x, y, new[] { "o.o.o", ".....", "o.o.o" }, ink, new Color(160, 126, 76)); break;
                }
            }

        foreach (var road in map.RoadLines)
        {
            float run = 0;
            var c = road.Village ? new Color(150, 112, 74) : new Color(136, 62, 40);
            for (int i = 1; i < road.Points.Length; i++) Stroke(Px(road.Points[i - 1]), Px(road.Points[i]), c, 1, ref run, road.Village ? 2 : 4);
        }

        warMap?.Dispose();
        warMap = new Texture2D(gd, w, h);
        warMap.SetData(px);
        warMapKey = key;
        return warMap;
    }

    /// A town or castle on the war map: a little walled keep.
    void TownMark(Point p)
    {
        string[] rows = { "X.X.X", "XXXXX", ".XoX.", "XXoXX" };
        int s = ui.U(2);
        for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < rows[j].Length; i++)
                if (rows[j][i] != '.') ui.Rect(new Rectangle(p.X - 5 * s / 2 + i * s, p.Y - 2 * s + j * s, s, s), rows[j][i] == 'X' ? Kit.InkDeep : Kit.Parchment);
    }
}
