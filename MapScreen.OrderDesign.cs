using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The realm screen: the look of your own order (Campaign/OwnOrder.Design.cs), with one of its masters standing beside.
sealed partial class MapScreen
{
    bool designing, typingOrder;
    readonly FoundedOrder draft = new();
    Texture2D? orderFigure;
    string figureKey = "";

    void OpenOrderDesign()
    {
        var own = C.S.OwnOrder!;
        (draft.Name, draft.Body, draft.Helm, draft.Shield, draft.Weapon, draft.Power, draft.Banner) = (own.Name.ToUpperInvariant(), own.Body, own.Helm, own.Shield, own.Weapon, own.Power, own.Banner);
        (designing, typingOrder, figureKey) = (true, false, "");
    }

    /// The banners an order may fly: the company's (null), yours, then every ready-made one.
    BannerDesign?[] OrderBanners() => new BannerDesign?[] { null, C.Captain.Design }.Concat(BannerPresets.All.Select(p => (BannerDesign?)p.Design)).ToArray();

    void OrderDesignUpdate()
    {
        if (!designing) return;
        if (panel != PanelKind.Realm || C.S.OwnOrder == null) { designing = false; return; }
        if (typingOrder)
            while (Ui.Typed.Count > 0)
            {
                char ch = Ui.Typed.Dequeue();
                if (ch == '\b') { if (draft.Name.Length > 0) draft.Name = draft.Name[..^1]; }
                else if (ch is '\r' or '\n' or (char)27) typingOrder = false;
                else if (draft.Name.Length < 34 && (char.IsLetterOrDigit(ch) || ch is ' ' or '\'' or '-')) draft.Name += char.ToUpperInvariant(ch);
            }
        // The figure is drawn here, outside the screen's own drawing: it needs the render targets to itself.
        string key = $"{draft.Body}|{draft.Helm}|{draft.Shield}|{draft.Weapon}";
        if (key != figureKey && shading != null && campKit != null)
        {
            figureKey = key;
            orderFigure?.Dispose();
            orderFigure = TroopSheet.Figure(gd, art, shading, campKit, Campaign.OwnKind(draft, "sworn_masters"), C.PlayerPalette);
        }
    }

    void OrderDesignPanel(Rectangle a)
    {
        int x = a.X + ui.U(12), y = a.Y + ui.U(14), lw = ui.U(110), vw = ui.U(330), bh = ui.U(22);
        ui.Text("THE LOOK OF YOUR ORDER", x, y, Kit.Gilt, 2);
        y += ui.U(34);
        ui.Text("NAME", x, y + ui.U(6), Style.Dim, 1);
        ui.TextFit(draft.Name + (typingOrder && time % 1 < 0.5f ? "_" : ""), x + lw, y + ui.U(6), vw - ui.U(70), typingOrder ? Style.Accent : Style.Text, 1);
        if (ui.Button(new Rectangle(x + lw + vw - ui.U(60), y, ui.U(60), bh), typingOrder ? "DONE" : "EDIT")) { typingOrder = !typingOrder; Ui.Typed.Clear(); }
        y += ui.U(30);

        void Row(string label, string shown, Action<int> step)
        {
            ui.Text(label, x, y + ui.U(6), Style.Dim, 1);
            if (ui.Button(new Rectangle(x + lw, y, bh, bh), "<")) step(-1);
            ui.TextFit(shown.ToUpperInvariant(), x + lw + bh + ui.U(8), y + ui.U(6), vw - 2 * bh - ui.U(16), Style.Text, 1);
            if (ui.Button(new Rectangle(x + lw + vw - bh, y, bh, bh), ">")) step(1);
            y += ui.U(28);
        }
        static T Next<T>(IReadOnlyList<T> list, T now, int by) => list[((Math.Max(0, list.ToList().IndexOf(now)) + by) % list.Count + list.Count) % list.Count];
        static string Worn(string id) => Gear.Find(id)?.Name ?? "As trained";
        Row("ARMOUR", Worn(draft.Body), by => draft.Body = Next(Campaign.OwnPieces("body"), draft.Body, by));
        Row("HELM", Worn(draft.Helm), by => draft.Helm = Next(Campaign.OwnPieces("helm"), draft.Helm, by));
        Row("SHIELD", Worn(draft.Shield), by => draft.Shield = Next(Campaign.OwnPieces("shield"), draft.Shield, by));
        Row("WEAPON", Worn(draft.Weapon), by => draft.Weapon = Next(Campaign.OwnWeapons.Prepend("").ToArray(), draft.Weapon, by));
        var power = Campaign.OwnPowers.FirstOrDefault(p => p.Id == draft.Power);
        Row("POWER", power.Name ?? "None", by => draft.Power = Next(Campaign.OwnPowers.Select(p => p.Id).Prepend("").ToArray(), draft.Power, by));
        ui.Text(power.Does?.ToUpperInvariant() ?? "", x + lw, y - ui.U(6), Style.Dim, 1);
        y += ui.U(10);
        var banners = OrderBanners();
        int at = Math.Max(0, Array.FindIndex(banners, b => b?.Key == draft.Banner?.Key));
        Row("BANNER", at == 0 ? "The company's" : at == 1 && C.Captain.Design != null ? "Your own" : BannerPresets.All[Math.Max(0, at - 2)].Name,
            by => draft.Banner = banners[((at + by) % banners.Length + banners.Length) % banners.Length]);

        int px = x + lw + vw + ui.U(30);
        if (orderFigure != null) ui.Sb.Draw(orderFigure, new Rectangle(px, a.Y + ui.U(30), ui.U(230), ui.U(230) * orderFigure.Height / orderFigure.Width), Color.White);
        ui.MiniBanner(new Rectangle(px + ui.U(250), a.Y + ui.U(40), ui.U(60), ui.U(110)), C.PlayerBanner() with { Design = draft.Banner ?? C.PlayerBanner().Design });

        if (ui.Button(new Rectangle(x, y + ui.U(10), ui.U(150), ui.U(26)), "SWEAR IT"))
        {
            note = C.DesignOrder(draft.Name, draft.Body, draft.Helm, draft.Shield, draft.Weapon, draft.Power, draft.Banner) ?? "";
            if (note == "") designing = typingOrder = false;
        }
        if (ui.Button(new Rectangle(x + ui.U(164), y + ui.U(10), ui.U(110), ui.U(26)), "CANCEL")) designing = typingOrder = false;
    }
}
