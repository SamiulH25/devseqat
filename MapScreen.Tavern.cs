using Microsoft.Xna.Framework;

namespace Ironfield;

/// The tavern: on the left the common room painted, what can be done there as tiles and who sits in the corner; on the
/// right the rumours and hidden leads.
sealed partial class MapScreen
{
    int newsScroll;

    /// The common room fills the panel, whoever is looking for work sitting in it; what you can buy stands under it, and
    /// the talk of the place as notes along the foot.
    void TavernTab(Settlement s, Rectangle body)
    {
        bool dice = C.ActiveDice != null && C.ActiveDice.SettlementId == s.Id;
        var notes = new Rectangle(body.X, body.Bottom - ui.U(176), body.Width, ui.U(176));
        var deeds = new Rectangle(body.X, notes.Y - ui.U(88), body.Width, ui.U(72));
        var room = new Rectangle(body.X, body.Y, dice ? body.Width - ui.U(376) : body.Width, deeds.Y - ui.U(16) - body.Y);
        TaproomPicture(s, room);
        if (dice) DrawTavernDicePanel(s, new Rectangle(room.Right + ui.U(16), body.Y, ui.U(360), room.Height));
        else Wanderer(s, room);
        TaproomDeeds(s, deeds);
        TaproomNotes(s, notes);
    }

    EventArt? taproomArt;
    Microsoft.Xna.Framework.Graphics.Texture2D? taproomTex;
    int taproomFor = -1;

    /// The common room painted, its fire moving, the inn's name over it.
    void TaproomPicture(Settlement s, Rectangle r)
    {
        if (taproomArt == null || taproomFor != s.Id)
        {
            taproomFor = s.Id;
            taproomArt = new EventArt("taproom" + s.Id, "taproom", EventSky.Night, C.Winter, Style.Sides[Style.PaletteOf(s.Faction)]);
            taproomTex ??= new Microsoft.Xna.Framework.Graphics.Texture2D(ui.Sb.GraphicsDevice, EventArt.W, EventArt.H);
            taproomTex.SetData(taproomArt.Px);
        }
        Overflow.Box(r);
        int band = Math.Clamp(EventArt.W * r.Height / Math.Max(1, r.Width), 20, EventArt.H), top = EventArt.H - band;
        float k = r.Width / (float)EventArt.W;
        ui.Sb.Draw(taproomTex!, r, new Rectangle(0, top, EventArt.W, band), Color.White);
        taproomArt.Animate(Environment.TickCount64 / 1000f, (x, y, w, h, c) =>
        {
            if (y >= top) ui.Rect(new Rectangle(r.X + (int)(x * k), r.Y + (int)((y - top) * k), Math.Max(1, (int)(w * k)), Math.Max(1, (int)(h * k))), c);
        });
        ui.VGrad(new Rectangle(r.X, r.Y, r.Width, ui.U(32)), Color.Black * 0.75f, Color.Black * 0f, 2);
        ui.TextFit(C.TavernName(s).ToUpperInvariant(), r.X + ui.U(12), r.Y + ui.U(8), r.Width - ui.U(200), Kit.Gilt, 2);
        int right = r.Right - ui.U(12);
        foreach (var (on, text) in new[] { (C.HasBuff("feasted"), $"FEASTED {C.BuffDays("feasted"):0.0}D"), (C.IsTavernWarm(s), $"WARM {C.TavernWarmHours(s):0}H") })
        {
            if (!on) continue;
            right -= ui.TW(text, 1) + ui.U(12);
            ui.Chip(right, r.Y + ui.U(8), text, Style.Ok);
            right -= ui.U(8);
        }
        ui.Frame(r, Kit.GiltDark, ui.U(2));
    }

    /// The one at the corner table, if anyone is looking for work.
    void Wanderer(Settlement s, Rectangle room)
    {
        if (C.WandererAt(s) is not Character w) return;
        var card = new Rectangle(room.X + ui.U(12), room.Bottom - ui.U(84), ui.U(400), ui.U(72));
        ui.Rect(card, Color.Black * 0.75f);
        ui.Frame(card, Kit.GiltDark, ui.U(1));
        var face = new Rectangle(card.X + ui.U(8), card.Y + ui.U(8), ui.U(48), ui.U(56));
        ui.Face(PortraitPainter.Of(C, w), face);
        int x = face.Right + ui.U(12), width = card.Right - ui.U(136) - x;
        ui.TextFit(w.Name.ToUpperInvariant(), x, card.Y + ui.U(20), width, Kit.Gilt, 1);
        ui.TextFit(w.Role.ToUpperInvariant(), x, card.Y + ui.U(40), width, Style.Text, 1);
        if (ui.Hover(face)) ui.Tooltip(face.Center.X, card.Y, w.Name.ToUpperInvariant(), RoleTextOf(w.Role).ToUpperInvariant(), w.Traits.Count > 0 ? string.Join(", ", w.Traits).ToUpperInvariant() : "FREE SWORD");
        int price = C.WandererPrice(w);
        var hire = new Rectangle(card.Right - ui.U(128), card.Y + ui.U(24), ui.U(120), ui.U(40));
        CoinTag(hire.Center.X, card.Y + ui.U(4), price, C.S.Gold >= price);
        if (ui.Gilded(hire, "HIRE", "", C.S.Gold >= price)) note = C.HireWanderer(s) ?? "HE JOINS YOUR HOUSEHOLD";
    }

    /// What you can buy here, a card each: its picture, its name and price. What it does is on hover.
    void TaproomDeeds(Settlement s, Rectangle r)
    {
        bool warm = C.IsTavernWarm(s), feasted = C.HasBuff("feasted"), canTip = C.CanTipInnkeeper(s);
        var lord = C.HallFolk(s).FirstOrDefault(c => c.Kind == "lord" && !c.Dead);
        string? whisper = s.Kind == SettlementKind.Town ? C.CannotBuyWhisper(s) : "TOWNS ONLY";
        var deeds = new (string Icon, string Name, int Price, bool Can, string Tip, Action Do)[]
        {
            ("mug", warm ? "ROOM WARM" : "BUY A ROUND", warm ? 0 : C.BuyRoundPrice, !warm && C.S.Gold >= C.BuyRoundPrice, "COHESION, BETTER HAGGLING, A RUMOUR.", () => note = C.BuyRound(s) ?? "THE ROOM WARMS TO YOU"),
            ("coin", "TIP KEEPER", canTip ? Campaign.TipInnkeeperPrice : 0, canTip && C.S.Gold >= Campaign.TipInnkeeperPrice, canTip ? "A HIDDEN STASH OR BOUNTY." : "NO NEW WHISPERS YET.", () =>
            {
                var (err, lead) = C.TipInnkeeper(s);
                note = err ?? (lead != null ? $"LEAD: {lead.Title.ToUpperInvariant()}" : "DONE");
            }),
            ("goblet", feasted ? "FEASTED" : "HOLD A FEAST", feasted ? 0 : C.FeastPrice, !feasted && C.S.Gold >= C.FeastPrice, "STRONGER IN BATTLE FOR 3 DAYS.", () => note = C.Feast(s) ?? "THE COMPANY FEASTS"),
            ("eye", "COURT SECRET", Campaign.WhisperCost, whisper == null, whisper ?? "A LORD'S SECRET, FOR LEVERAGE.", () => note = C.BuyWhisper(s) ?? "A SECRET IS YOURS"),
            ("crown", "DICE", 40, C.S.Gold >= 40, "CROWNS AND BONES, FOR A SMALL STAKE.", () => note = C.StartDiceGame(s, "regular", 40) ?? ""),
            ("crown", lord != null ? "DICE: LORD" : "DICE: HIGH", 120, C.S.Gold >= 120, lord != null ? $"PLAY {lord.Name.ToUpperInvariant()}." : "PLAY A MERCHANT.", () => note = C.StartDiceGame(s, lord != null ? "lord" : "merchant", 120, lord) ?? ""),
        };
        int w = (r.Width - ui.U(8) * (deeds.Length - 1)) / deeds.Length;
        for (int i = 0; i < deeds.Length; i++)
        {
            var d = deeds[i];
            var card = new Rectangle(r.X + i * (w + ui.U(8)), r.Y, w, r.Height);
            bool hover = d.Can && ui.Hover(card);
            ui.VGrad(card, Color.White * (hover ? 0.12f : 0.05f), Color.White * 0.015f, 1);
            ui.Frame(card, hover ? Kit.Gilt : Color.White * 0.08f, ui.U(1));
            if (d.Icon == "goblet") Goblet(card.Center.X - ui.U(8), card.Y + ui.U(8));
            else ui.Icon(d.Icon, card.Center.X - ui.U(12), card.Y + ui.U(8), d.Can ? Kit.Gilt : Style.Dim, 3);
            ui.TextFitC(d.Name, card.Center.X, card.Y + ui.U(36), w - ui.U(8), d.Can ? Style.Text : Style.Dim, 1);
            if (d.Price > 0) CoinTag(card.Center.X, card.Y + ui.U(52), d.Price, C.S.Gold >= d.Price);
            if (ui.Hover(card)) ui.Tooltip(card.Center.X, card.Y, d.Name, d.Tip);
            if (d.Can && ui.Clicked(card)) d.Do();
        }
    }

    /// The talk of the room: a note a lead or a rumour, the whole of it on hover and one button to act on it.
    void TaproomNotes(Settlement s, Rectangle r)
    {
        var notes = new List<(string Kind, Color Edge, string Title, string Words, string? Button, int Reward, bool Can, Action? Do)>();
        foreach (var lead in C.LeadsAt(s))
        {
            bool bounty = lead.Kind == "bounty", full = C.S.Contracts.Count >= 3;
            notes.Add((bounty ? "BOUNTY" : "STASH", bounty ? Style.Warn : Style.Ok, lead.Title, lead.Detail, bounty ? full ? "3 JOBS HELD" : "TAKE" : "RIDE THERE", bounty ? (int)lead.Reward : 0, !bounty || !full, () =>
            {
                if (bounty) note = C.AcceptLeadBounty(s, lead) ?? "BOUNTY TAKEN";
                else Ride(lead.Pos, () => C.MoveTo(lead.Pos));
            }));
        }
        if (C.TavernLegendLine(s) is { Length: > 0 } bard) notes.Add(("BARD", Kit.Gilt, "THE BARD SINGS", bard, null, 0, false, null));
        foreach (var talk in C.Rumours(s))
        {
            Color edge = talk.Kind switch { "threat" => Style.Bad, "intel" => Kit.Gilt, "site" => Style.Ok, _ => Kit.GiltDark };
            bool away = talk.At != s.Pos;
            notes.Add((talk.Kind.ToUpperInvariant(), edge, talk.Text, talk.Impact != "" ? $"{talk.Text} ({talk.Impact})" : talk.Text,
                away ? talk.TargetId >= 0 ? "TRACK" : "RIDE THERE" : null, 0, away, () => Ride(talk.At, () => C.Follow(talk))));
        }
        const int Shown = 4;
        ui.Text("HEARD TONIGHT", r.X, r.Y, Kit.Gilt, 1);
        newsScroll = Scroll(r, newsScroll, notes.Count);
        int w = (r.Width - ui.U(8) * (Shown - 1)) / Shown;
        for (int i = 0; i < Shown && i + newsScroll < notes.Count; i++)
        {
            var n = notes[i + newsScroll];
            var card = new Rectangle(r.X + i * (w + ui.U(8)), r.Y + ui.U(16), w, r.Height - ui.U(16));
            ui.VGrad(card, Kit.Parchment, Kit.Mul(Kit.Parchment, 0.82f), 2); // a note pinned up: the writing is on the thing
            ui.Disc(new Vector2(card.Center.X, card.Y + ui.U(8)), ui.U(4), n.Edge);
            ui.Ink(n.Kind, card.Center.X, card.Y + ui.U(16), Kit.Mul(n.Edge, 0.55f), 1, true);
            var lines = ui.Wrap(n.Title.ToUpperInvariant(), w - ui.U(16));
            for (int l = 0; l < Math.Min(5, lines.Count); l++)
                ui.Ink(l == 4 && lines.Count > 5 ? ui.Fit(lines[l] + " " + lines[5], w - ui.U(16)) : lines[l], card.Center.X, card.Y + ui.U(36 + 12 * l), Kit.Ink, 1, true);
            if (n.Reward > 0) CoinTag(card.Center.X, card.Bottom - ui.U(56), n.Reward, true);
            if (ui.Hover(new Rectangle(card.X, card.Y, w, card.Height - ui.U(40)))) ui.Tooltip(card.Center.X, card.Y, n.Kind, ui.Wrap(n.Words.ToUpperInvariant(), ui.U(280)).ToArray());
            if (n.Button != null && ui.Button(new Rectangle(card.X + ui.U(8), card.Bottom - ui.U(36), w - ui.U(16), ui.U(28)), n.Button, n.Can)) n.Do!();
        }
    }

    /// Leave the tavern for a place heard of.
    void Ride(Vector2 to, Action go)
    {
        go();
        spotMark = to; questMark = null;
        panel = PanelKind.None;
        at = null;
    }

    static string ShortBearing(string b) => b.ToLowerInvariant() switch
    {
        "north" => "N", "north-east" => "NE", "east" => "E", "south-east" => "SE",
        "south" => "S", "south-west" => "SW", "west" => "W", "north-west" => "NW",
        _ => b.ToUpperInvariant(),
    };

    /// A gilt goblet, drawn for the feast row (the icon set has none).
    void Goblet(int x, int y)
    {
        var gold = new Color(255, 214, 120);
        for (int pass = 0; pass < 2; pass++)
        {
            var c = pass == 0 ? Color.Black * 0.8f : gold;
            int o = pass == 0 ? ui.U(1) : 0;
            ui.Rect(new Rectangle(x + o, y + o, ui.U(14), ui.U(2)), c);
            ui.Rect(new Rectangle(x + ui.U(1) + o, y + ui.U(2) + o, ui.U(12), ui.U(5)), c);
            ui.Rect(new Rectangle(x + ui.U(3) + o, y + ui.U(7) + o, ui.U(8), ui.U(2)), c);
            ui.Rect(new Rectangle(x + ui.U(6) + o, y + ui.U(9) + o, ui.U(2), ui.U(8)), c);
            ui.Rect(new Rectangle(x + ui.U(3) + o, y + ui.U(17) + o, ui.U(8), ui.U(3)), c);
        }
        ui.Rect(new Rectangle(x + ui.U(2), y + ui.U(2), ui.U(10), ui.U(2)), new Color(150, 40, 50));
        ui.Rect(new Rectangle(x + ui.U(2), y + ui.U(4), ui.U(2), ui.U(3)), Color.White * 0.6f);
    }
}
