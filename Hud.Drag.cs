using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Hud: a company card dragged to another place in the line, or onto a company to merge with it.
sealed partial class Hud
{
    /// The company card being dragged in deployment, if any.
    public Squad? Dragging;

    /// The card being dragged follows the cursor, naming what letting go would do.
    void DragGhost()
    {
        if (Dragging == null) return;
        var drop = RosterDropAt(Mouse, Dragging);
        string action = "";
        Color accent = Gold, actionCol = Gold;
        if (drop.MergeTarget is Squad mt)
        {
            int gain = B.MergeGain(Dragging, mt, Deploying);
            if (gain > 0)
            {
                var (_, into) = Battle.MergePair(Dragging, mt);
                action = $"MERGE +{gain}  ({into.Alive + gain}/{Battle.MaxDivisionSize(into)})";
                accent = Ok; actionCol = Ok;
            }
            else
            {
                action = "DIVISION FULL";
                accent = Warn; actionCol = Warn;
            }
        }
        else if (Deploying && drop.InsertIndex >= 0)
        {
            int slot = Math.Clamp(drop.InsertIndex + 1, 1, Math.Max(1, cards.Count));
            action = $"MOVE TO SLOT #{slot}";
            accent = Gold; actionCol = Gold;
        }

        // Lifted division card following the exact grab point with a soft shadow.
        int gw = U(236), gh = U(32);
        int gx = Math.Clamp(Mouse.X - DragGrabOffset.X, U(4), W - gw - U(4));
        int gy = Math.Clamp(Mouse.Y - DragGrabOffset.Y, U(4), H - gh - U(24));
        var cardRect = new Rectangle(gx, gy, gw, gh);
        Rect(new Rectangle(gx + U(4), gy + U(5), gw, gh), Color.Black * 0.55f);
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int b = Math.Max(4, U(6));
        chrome.Draw9(sb, cardRect, UiChrome.PlateFill, 10, b, new Color(255, 244, 215) * 0.98f);
        chrome.Draw9(sb, cardRect, UiChrome.PlateFrame, 10, b, accent);

        int slotIdx = Math.Max(0, Mine.IndexOf(Dragging));
        var nb = new Rectangle(cardRect.X + U(8), cardRect.Y + U(7), U(20), U(16));
        Rect(nb, new Color(132, 98, 34));
        Frame(nb, Gold, U(1));
        TextC(kit.Fit(BindLabelOf(Dragging, slotIdx), nb.Width - U(2)), nb.Center.X, nb.Y + U(4), Color.White, 1);

        var coHd = CompanyArms(Dragging);
        kit.Icon(RoleIconOf(Dragging), nb.Right + U(5), cardRect.Y + U(8), coHd.Ui, 2);
        string cnt = $"{Dragging.Alive}/{Battle.MaxDivisionSize(Dragging)}";
        Text(cnt, nb.Right + U(22), cardRect.Y + U(9), Color.White, 1);
        int nx = nb.Right + U(28) + TW(cnt, 1);
        Text(kit.Fit(Dragging.Name.ToUpperInvariant(), cardRect.Right - U(10) - nx), nx, cardRect.Y + U(9), Kit.Parchment, 1);

        if (action.Length > 0)
        {
            var pill = new Rectangle(cardRect.X, cardRect.Bottom + U(3), Math.Max(TW(action, 1) + U(14), U(110)), U(16));
            Panel(pill, accent);
            Text(action, pill.X + U(7), pill.Y + U(4), actionCol, 1);
        }
    }
}
