using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the family tree (docs/FAMILY.md). Portraits a generation a row, lines from parents to children; your own house or
/// any lord's, each named by what they are to the one the tree was opened from.
partial class MapScreen
{
    /// Whose family is drawn (null: the captain's).
    Character? treeOf;
    PanelKind treeFrom = PanelKind.Characters;

    void OpenFamily(Character? of)
    {
        treeOf = of; treeFrom = panel; panel = PanelKind.Family; note = "";
    }

    /// The house's people and those joined to them, with each one's generation (0 the eldest).
    List<(Character Who, int Gen)> TreeFolk(Character root)
    {
        var folk = new Dictionary<int, Character> { [root.Id] = root };
        void Take(int id) { if (C.CharacterById(id) is { Kind: not "retired" } k) folk.TryAdd(k.Id, k); }
        if (root.House >= 0) foreach (var k in C.S.Characters.Where(k => k.House == root.House && k.Kind != "retired")) folk.TryAdd(k.Id, k);
        foreach (var k in folk.Values.ToList()) { Take(k.Spouse); Take(k.Father); Take(k.Mother); Take(k.Fostered); }
        var gen = folk.Keys.ToDictionary(id => id, _ => 0);
        for (bool moved = true; moved;)
        {
            moved = false;
            void Lift(int id, int to) { if (gen.TryGetValue(id, out int g) && g < to && to < 8) { gen[id] = to; moved = true; } }
            foreach (var k in folk.Values)
            {
                foreach (int p in new[] { k.Father, k.Mother }) if (gen.TryGetValue(p, out int pg)) Lift(k.Id, pg + 1);
                if (gen.TryGetValue(k.Spouse, out int sg)) Lift(k.Id, sg);
                if (gen.TryGetValue(k.Fostered, out int fg)) Lift(k.Id, fg);
            }
        }
        return folk.Values.Select(k => (k, gen[k.Id])).ToList();
    }

    /// Where a member is and what they think of you, for the tooltip.
    string[] TreeTip(Character k)
    {
        if (k.Dead) return new[] { "DEAD" };
        var lines = new List<string> { $"AGE {k.Age}" };
        if (k.Id == C.S.CaptainChar) return lines.ToArray();
        lines.Add(k.Kind switch
        {
            "companion" => "WITH YOU",
            "lord" => "LEADS A HOST",
            "gone" => "LEFT YOU",
            _ => C.HouseOf(k) is House h && C.S.Settlements.FirstOrDefault(s => s.Id == (h.Home >= 0 ? h.Home : h.Seat)) is Settlement at ? "AT " + at.Name.ToUpperInvariant() : "AT HOME",
        });
        lines.Add(Regard(C.OpinionOfYou(k)));
        return lines.ToArray();
    }

    void FamilyPanel()
    {
        var r = Modal(1000, 600, "FAMILY TREE");
        var root = treeOf ?? C.Me;
        var house = C.HouseOf(root);
        ui.TextC((house?.Name ?? "NO HOUSE").ToUpperInvariant(), r.Center.X, r.Y + ui.U(12), Kit.Gilt, 3);
        var rows = TreeFolk(root).GroupBy(f => f.Gen).OrderBy(g => g.Key).Select(g => g.Select(f => f.Who).ToList()).TakeLast(4).ToList();
        int rowH = ui.U(136), face = ui.U(64), top = r.Y + ui.U(52) + Math.Max(0, (r.Height - ui.U(52) - rows.Count * rowH) / 2); // the tree sits mid-page
        var at = new Dictionary<int, Point>(); // the middle of each portrait
        var cards = new List<(Character Who, Rectangle Face, int Width)>();
        for (int row = 0; row < rows.Count; row++)
        {
            // Children stand under their parents; a husband or wife stands beside their match.
            float Under(Character k) => new[] { k.Father, k.Mother }.Where(at.ContainsKey).Select(p => (float)at[p].X).DefaultIfEmpty(float.MaxValue).Average();
            var order = new List<Character>();
            foreach (var k in rows[row].OrderBy(Under).ThenByDescending(k => k.Age))
            {
                if (order.Contains(k)) continue;
                var mate = rows[row].FirstOrDefault(m => m.Id == k.Spouse && !order.Contains(m));
                order.Add(k);
                if (mate != null) order.Add(mate);
            }
            int step = Math.Min(ui.U(120), (r.Width - ui.U(32)) / Math.Max(1, order.Count));
            int x = r.Center.X - step * order.Count / 2, y = top + row * rowH;
            foreach (var k in order)
            {
                int size = Math.Min(face, step - ui.U(8));
                var f = new Rectangle(x + (step - size) / 2, y, size, size);
                at[k.Id] = f.Center;
                cards.Add((k, f, step));
                x += step;
            }
        }

        // Lines first: a bar between husband and wife, then a drop to the bar their children hang from.
        var line = Kit.Gilt * 0.45f;
        int thick = ui.U(2);
        foreach (var (k, f, _) in cards)
        {
            if (k.Spouse >= 0 && at.TryGetValue(k.Spouse, out var m) && m.X > f.Center.X && m.Y == f.Center.Y)
                ui.Rect(new Rectangle(f.Right, f.Center.Y, Math.Max(0, m.X - f.Width / 2 - f.Right), thick), line);
            var parents = new[] { k.Father, k.Mother }.Where(at.ContainsKey).Select(p => at[p]).ToList();
            if (parents.Count == 0) continue;
            int px = (int)parents.Average(p => p.X), py = parents[0].Y, bar = f.Y - ui.U(16);
            ui.Rect(new Rectangle(px, py, thick, bar - py), line);
            ui.Rect(new Rectangle(Math.Min(px, f.Center.X), bar, Math.Abs(px - f.Center.X) + thick, thick), line);
            ui.Rect(new Rectangle(f.Center.X, bar, thick, f.Y - bar), line);
        }

        (Rectangle At, string Title, string[] Lines)? tip = null;
        foreach (var (k, f, width) in cards)
        {
            bool me = k.Id == C.S.CaptainChar, chosen = k.Id == root.Id;
            ui.Rect(new Rectangle(f.X - thick, f.Y - thick, f.Width + thick * 2, f.Height + thick * 2), chosen ? Kit.Gilt : Kit.IronDark);
            ui.FaceHead(PortraitPainter.Of(C, k), f, k.Dead ? new Color(90, 90, 96) : null);
            string name = me ? k.Name : k.First != "" ? k.First : k.Name.Split(' ')[0];
            string word = chosen ? (me ? "CAPTAIN" : C.StyleOf(k)) : C.KinWord(k, root);
            var label = new Rectangle(f.Center.X - width / 2, f.Bottom + ui.U(4), width, ui.U(28));
            ui.Rect(new Rectangle(f.X - ui.U(8), label.Y, f.Width + ui.U(16), label.Height), Kit.IronDark * 0.9f); // lines pass behind the names
            foreach (var (text, dy, tint) in new[] { (name.ToUpperInvariant(), 0, chosen ? Kit.Gilt : k.Dead ? Style.Dim : Style.Text), (word.ToUpperInvariant(), 14, Style.Dim) })
            {
                var s = ui.Fit(text, width - ui.U(4));
                ui.TextC(s, f.Center.X, label.Y + ui.U(2 + dy), tint, 1);
            }
            if (ui.Hover(f)) tip = (f, k.Name.ToUpperInvariant(), TreeTip(k));
        }
        if (tip is var (tb, tt, tl)) ui.Tooltip(tb.Center.X, tb.Y - ui.U(4), tt, tl);
        Note(r);
    }
}
