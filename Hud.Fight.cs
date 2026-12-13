using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Hud, the fight view (docs/archive/PLAYTEST.md PT4, "As rebuilt"): you are the captain, with a reticle and no cursor. Bottom left
/// your vitals as bare bars; bottom right the groups that listen to you (1-3 the foot's left, centre and right as they stand,
/// 4 bows, 5 horse, 6 mages, 0 all; BattleListen.cs); a thin
/// balance bar and the battle's speed at the top (the command view has them at the bottom); the order ring while its key is
/// held. No cards, no map, no buttons: those are the command view's.
sealed partial class Hud
{
    /// The groups that listen in the fight view, keys 1-6: the foot by wing (left, centre, right), then bows, horse, mages.
    public static readonly string[] ArmNames = { "LEFT", "CENTRE", "RIGHT", "BOWS", "HORSE", "MAGES" };
    static readonly string[] ArmIcons = { "shield", "shield", "shield", "arrow", "horse", "star" };
    public const int Groups = 6, FootGroups = 3;

    /// The arm a company answers with: 0 foot (spears too), 1 bows and other shot, 2 horse, 3 mages.
    public static int ArmOf(Squad s) => Battle.CasterCompany(s) ? 3 : s.Cavalry ? 2
        : s.Units.Count > 0 && s.Units[0].Type.Class == UnitClass.Archer ? 1 : 0;

    /// The group each live company you lead listens in: foot by the wing it stands on now (Battle.FootWings), the rest by arm.
    public static Dictionary<Squad, int> GroupsOf(Battle b)
    {
        var live = b.Commanded.Where(s => s.Alive > 0 && s.Works == null).ToList();
        var groups = b.FootWings(live.Where(s => ArmOf(s) == 0));
        foreach (var s in live) if (ArmOf(s) != 0) groups[s] = ArmOf(s) + FootGroups - 1;
        return groups;
    }

    /// This frame's groups (set in LayoutFight).
    Dictionary<Squad, int> groupOf = new();
    int GroupOf(Squad s) => groupOf.TryGetValue(s, out var g) ? g : -1;

    readonly List<(Rectangle R, Squad S, int Slot)> armChips = new();

    void LayoutFight()
    {
        var p = B.Player;
        int vitalsH = U(13) + U(19) + U(15); // Header + HP + Stamina
        if (p.Type.HasShield && p.ShieldMaxHp > 0f) vitalsH += U(15);
        if (p.Mounted) vitalsH += U(15);
        if (B.AuraTier > 0) vitalsH += U(15);
        vitalsH = Math.Max(U(50), vitalsH);
        int ph = U(7) + vitalsH + U(6) + U(27) + U(7);
        int pw = U(B.AuraTier > 0 && B.HasRelic ? 404 : 374);
        int vSlide = (int)((1f - VitalsVis) * (ph + U(26)));
        player = new Rectangle(U(12), H - ph - U(10) + vSlide, pw, ph);
        groupOf = GroupsOf(B);
        var mine = Mine.Where(s => s.Alive > 0 && s.Works == null).ToList();
        int shown = Math.Min(9, mine.Count);
        int cw = U(shown >= 9 ? 74 : shown > 4 ? 82 : 92), ch = U(38), x = W - U(12);
        // A twin company's numeral must show (ARCHERS III), so the cards grow to hold the longest name where there is room for it.
        if (shown > 0)
        {
            int need = mine.Take(shown).Max(s => TW(shortNameOf(s), 1)) + U(19), room = (W - U(12) - (player.Right + U(14))) / shown - U(4);
            cw = Math.Min(Math.Max(cw, need), Math.Max(cw, room));
        }
        int oSlide = (int)((1f - OrdersVis) * (ch + U(48)));
        for (int i = shown - 1; i >= 0; i--)
        {
            x -= cw;
            armChips.Add((new Rectangle(x, H - ch - U(12) + oSlide, cw, ch), mine[i], i));
            x -= U(4);
        }
    }

    void ShadowL(string s, float x, float y, Color c, int scale)
    {
        int o = Math.Max(1, U(1));
        Text(s, x + o, y + o, Color.Black * 0.8f, scale);
        Text(s, x, y, c, scale);
    }
    void ShadowR(string s, float rx, float y, Color c, int scale) => ShadowL(s, rx - TW(s, scale), y, c, scale);

    /// Who an order goes to, in a word or two: the arms picked whole, else a count.
    public string ListenWord()
    {
        if (Selected.Count == 0) return "ALL COMPANIES";
        int live = Selected.Count(s => s.Alive > 0);
        return live == 1 ? shortNameOf(Selected.First(s => s.Alive > 0)) : $"{live} COMPANIES";
    }

    /// Top centre: friendly and enemy heraldic shields flanking live headcounts and a forged-brass-framed tug bar (Pillar 1 P1.2).
    void FightTop()
    {
        if (B.Options.Duel || TopVis < 0.02f) return;
        var (f, mine, foes) = Tally();
        int bw = U(210), x = (W - bw) / 2, y = U(15) - (int)((1f - TopVis) * U(52));
        int sw = U(22), sh = U(26);
        int lw = TW($"{mine}", 1) + sw + U(16), rw = TW($"{foes}", 1) + sw + U(16);
        var cap = new Rectangle(x - lw, y - U(8), bw + lw + rw, U(26));
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int cb = Math.Max(4, U(6));
        chrome.Draw9(sb, cap, UiChrome.PlateFill, 10, cb, Color.White * 0.88f);
        chrome.Draw9(sb, cap, UiChrome.PlateFrame, 10, cb, Kit.Gilt * 0.85f);

        kit.Shield(new Rectangle(cap.X + U(5), cap.Y + (cap.Height - sh) / 2, sw, sh), SideArms(0));
        kit.Shield(new Rectangle(cap.Right - sw - U(5), cap.Y + (cap.Height - sh) / 2, sw, sh), SideArms(1));
        ShadowR($"{mine}", x - U(7), y + U(1), Kit.Parchment, 1);
        ShadowL($"{foes}", x + bw + U(7), y + U(1), Kit.Parchment, 1);

        var barFrame = new Rectangle(x - U(2), y, bw + U(4), U(10));
        Rect(barFrame, Color.Black * 0.72f);
        kit.TugBar(new Rectangle(x, y + U(2), bw, U(6)), f, SideArms(0).Ui, Foe);
        Frame(barFrame, Kit.Gilt * 0.75f, U(1));

        if (Deploying || (!Paused && Speed == 1 && !FieldCommand)) return;
        string word = Paused ? "PAUSED" : Speed != 1 ? $"X{Speed:0.##}" : "COMMAND MODE";
        int sx = W / 2 - (7 * U(5) + U(6) + TW(word, 1)) / 2, sy = cap.Bottom + U(3);
        var shade = new Rectangle(sx - U(5), sy - U(1), 7 * U(5) + U(16) + TW(word, 1), U(18));
        Rect(shade, new Color(12, 14, 18) * 0.72f);
        Frame(shade, Kit.GiltDark * 0.6f, U(1));
        for (int i = 0; i < 7; i++)
        {
            int h = U(3 + (int)(1.8f * i));
            Rect(new Rectangle(sx + i * U(5), sy + U(14) - h, U(3), h), i <= SpeedIdx ? (Paused ? Dim : Gold) : Color.White * 0.18f);
        }
        ShadowL(word, sx + 7 * U(5) + U(6), sy + U(4), Paused ? Gold : Speed != 1 ? Warn : Gold, 1);
    }

    static string WeaponIconOf(UnitType t) => Look.GripOf(t.Look.Weapon) switch
    {
        Grip.Bow or Grip.Crossbow => "arrow",
        Grip.Lance or Grip.Pole => "spear",
        _ => t.HasShield ? "shield" : "sword",
    };

    static string ShortKey(string k) => k switch
    {
        "BACKSPACE" => "BKSP", "SPACE" => "SPC", "LSHIFT" => "SHF", "LCTRL" => "CTL", "LALT" => "ALT",
        _ => k.Length > 4 ? k[..4] : k,
    };

    /// Bottom left: forged-brass Captain Unit Frame — portrait medallion with heraldry, clear vitals stack with dedicated
    /// readouts, active status strip above, and a bottom loadout + ability tray.
    void Vitals()
    {
        if (VitalsVis < 0.02f) return;
        var p = B.Player;
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int cb = Math.Max(4, U(6));
        bool alive = p.Active;
        bool lowHp = alive && p.Hp < p.Type.MaxHp * 0.28f;
        bool hurt = alive && B.Time - p.HurtAt < 1.6f;
        float lowPulse = lowHp ? 0.5f + 0.5f * MathF.Sin(B.Time * 8f) : 0f;

        Color frameCol = !alive ? Bad * 0.72f
            : lowHp ? Color.Lerp(Kit.Gilt * 0.88f, Bad, 0.35f + lowPulse * 0.65f)
            : B.AuraBlade ? Color.Lerp(Kit.Gilt, Style.Aura, 0.55f)
            : Kit.Gilt * 0.9f;
        chrome.Draw9(sb, player, UiChrome.PlateFill, 10, cb, Color.White * 0.95f);
        chrome.Draw9(sb, player, UiChrome.PlateFrame, 10, cb, frameCol);

        int px = Math.Max(1, U(1));
        int pad = U(8);
        int trayH = U(27);
        int topH = player.Height - pad * 2 - trayH - U(6);

        // 1. Left identity medallion: hanging heraldic banner in a recessed iron-and-gilt well.
        int portW = U(50);
        var port = new Rectangle(player.X + pad, player.Y + pad, portW, topH);
        var arms = SideArms(0);
        kit.VGrad(port, new Color(24, 25, 32), Kit.IronDark, 2);
        int bwBan = port.Width - U(16);
        int bhBan = port.Height - U(12);
        kit.Banner(port.Center.X, port.Y + U(5), bwBan, bhBan, arms, alive ? B.Time * 1.8f : 0f);
        if (!alive) Rect(port, Color.Black * 0.62f);
        else if (hurt) Rect(port, Bad * (0.34f * Math.Clamp(1f - (B.Time - p.HurtAt) / 1.6f, 0f, 1f)));
        Frame(port, !alive ? Bad * 0.8f : B.AuraBlade ? Style.Aura : lowHp ? Color.Lerp(Kit.GiltDark, Bad, lowPulse) : Kit.Gilt * 0.78f, px);

        // 2. Right vitals stack: header + HP + Stamina + (Mount) + (Aura).
        int vx = port.Right + U(9);
        int vw = player.Right - pad - vx;
        int y = player.Y + pad;

        if (!alive)
        {
            ShadowL(B.Options.PlayerWounded ? "CAPTAIN WOUNDED" : "CAPTAIN FALLEN", vx, y + U(2), Bad, 2);
            ShadowL("YOUR WORD STILL REACHES THE LINE", vx, y + U(22), Dim, 1);
            ShadowL($"[{Ctl.First(Act.CommandView)}] COMMAND VIEW", vx, y + U(34), Gold * 0.9f, 1);
            string kt = $"{B.PlayerKills}";
            ShadowR(kt, player.Right - pad, y + U(4), Kit.Parchment, 1);
            kit.Icon("skull", player.Right - pad - TW(kt, 1) - U(10), y + U(4), Dim, 1);
            return;
        }

        // Header row: identity + situational state on left, kill tally on right.
        bool lanceReady = Battle.CanCouch(p) && !p.Couched && p.Speed >= 5.0f && p.Cooldown <= 0;
        bool lanceRecover = Battle.CanCouch(p) && !p.Couched && p.Cooldown > 0.05f;
        string stateTag = p.Couched ? "COUCHED"
            : B.AuraBlade ? "VALOUR BLADE"
            : lowHp ? "LOW HEALTH" // said in words and by the glyph, so it does not rest on red alone
            : hurt ? "UNDER BLOWS"
            : p.Mounted ? (lanceReady ? "GALLOP" : "MOUNTED")
            : "ON FOOT";
        Color stateCol = p.Couched || lanceReady ? Gold
            : B.AuraBlade ? Style.Aura
            : lowHp || hurt ? Bad
            : Dim;

        ShadowL("CAPTAIN", vx, y, Gold, 1);
        int tagX = vx + TW("CAPTAIN", 1) + U(9);
        Rect(new Rectangle(tagX - U(5), y + U(1), px, U(7)), Kit.GiltDark * 0.75f);
        ShadowL(stateTag, tagX, y, stateCol, 1);

        string killsTxt = $"{B.PlayerKills}";
        ShadowR(killsTxt, player.Right - pad, y, Kit.Parchment, 1);
        kit.Icon("skull", player.Right - pad - TW(killsTxt, 1) - U(13), y, Dim, 1);
        y += U(13);

        // Bar geometry: icon | bar | dedicated right readout column (no overlap with fills).
        string hpText = $"{MathF.Max(0, p.Hp):0}/{p.Type.MaxHp:0}";
        int readW = Math.Max(U(46), TWE(hpText) + U(4)); // the health is essential writing: it grows with the size you asked for
        int bx = vx + U(18);
        int bw = vw - U(18) - readW - U(4);

        // Primary HP bar
        int hpH = U(13);
        var hpRect = new Rectangle(bx, y, bw, hpH);
        Color heartCol = lowHp ? Color.Lerp(Bad, Color.White, lowPulse * 0.45f) : Bad;
        kit.Icon(lowHp ? "warn" : "heart", vx, y + (hpH - U(12)) / 2, heartCol, 2);
        Bar(hpRect, p.Hp / MathF.Max(1f, p.Type.MaxHp), Bad, 0x101);
        var hurtBy = Taken(p, true);
        if (hurtBy.Sum > 0) // the bite just taken, marked on the bar and counted beside the plate
        {
            HealthBar(hpRect, p, hurtBy.Sum, B.Time - hurtBy.At, Bad);
            ShadowL($"-{hurtBy.Sum:0}", player.Right + U(10), hpRect.Y - U(4), Bad, 3);
        }
        for (int q = 1; q <= 3; q++)
            Rect(new Rectangle(hpRect.X + bw * q / 4, hpRect.Y + U(2), px, hpH - U(4)), Color.Black * 0.36f);
        var hpCol = lowHp ? Color.Lerp(Kit.Parchment, Bad, lowPulse * 0.6f) : Kit.Parchment;
        int off = Math.Max(1, U(1)), hy = (int)MathF.Round(TextMid(y, hpH)); // the figures, centred on the bar
        TextER(hpText, player.Right - pad + off, hy + off, Color.Black * 0.8f);
        TextER(hpText, player.Right - pad, hy, hpCol);
        y += hpH + U(5);

        void SubRow(string icon, float frac, Color c, int key, string readout, Color readCol, float? tickAt = null)
        {
            int h = U(9);
            kit.Icon(icon, vx, y + (h - U(12)) / 2, c, 2);
            var br = new Rectangle(bx, y, bw, h);
            Bar(br, frac, c, key);
            if (tickAt is float t)
                Rect(new Rectangle(br.X + (int)(br.Width * t), br.Y + px, px, Math.Max(1, br.Height - px * 2)), Gold * 0.55f);
            ShadowR(readout, player.Right - pad, y, readCol, 1);
            y += h + U(6);
        }

        // Stamina (with 30-stamina Rally threshold tick)
        string stamTxt = B.Fevered ? "FEVER" : $"{p.Stamina:0}";
        Color stamCol = B.Fevered ? Bad : p.Stamina < 30 ? Warn : Style.Text * 0.85f;
        SubRow("boot", p.Stamina / 100f, B.Fevered ? Bad : Ok, 0x102, stamTxt, stamCol, 0.30f);

        // Shield durability (conditional: shown while carrying a shield in combat)
        if (p.Type.HasShield && p.ShieldMaxHp > 0f)
        {
            float sFrac = p.ShieldBroken ? 0f : p.ShieldHp / p.ShieldMaxHp;
            Color sCol = p.ShieldBroken ? Bad : sFrac < 0.30f ? Warn : new Color(176, 190, 208);
            string sTxt = p.ShieldBroken ? "BROKEN" : $"{MathF.Ceiling(p.ShieldHp):0}";
            SubRow("shield", sFrac, sCol, 0x106, sTxt, sCol);
        }

        // Mount HP (conditional)
        if (p.Mounted)
        {
            float mFrac = p.HorseHp / MathF.Max(1f, p.Horse!.Hp);
            string mTxt = p.Couched ? "COUCH" : $"{MathF.Max(0, p.HorseHp):0}";
            Color mCol = mFrac < 0.3f ? Bad : p.Couched ? Gold : HorseBright;
            SubRow("horse", mFrac, mFrac < 0.3f ? Bad : HorseBright, 0x104, mTxt, mCol);
        }

        // Aura (conditional)
        if (B.AuraTier > 0)
        {
            Color aCol = B.Quenched ? Bad : B.Spent ? Dim : Style.Aura;
            string aTxt = B.AuraBlade ? "BLADE" : B.Quenched ? "QUENCH" : B.Spent ? "SPENT" : $"TIER {B.AuraTier}";
            SubRow("star", B.Aura / Battle.AuraMax, aCol, 0x103, aTxt, aCol);
        }

        // 3. Divider + Bottom Loadout & Active Abilities Tray
        int divY = player.Bottom - pad - trayH - U(5);
        Rect(new Rectangle(player.X + pad, divY, player.Width - pad * 2, px), Kit.GiltDark * 0.72f);
        int trayY = divY + U(5);
        int rx = player.Right - pad;

        void AbilitySlot(int w, string key, string icon, string label, bool ready, bool active, Color accent, float cdFrac = 0f, string? subOverride = null)
        {
            rx -= w;
            var r = new Rectangle(rx, trayY, w, trayH);
            Color bg = active ? Kit.Mul(accent, 0.36f) : ready ? new Color(22, 23, 28) * 0.94f : new Color(14, 15, 18) * 0.88f;
            Rect(r, bg);
            if (cdFrac > 0f)
                Rect(new Rectangle(r.X + px, r.Y + px, (int)((r.Width - px * 2) * Math.Clamp(cdFrac, 0f, 1f)), r.Height - px * 2), Kit.Mul(accent, 0.24f));
            Frame(r, active ? accent : ready ? accent * 0.75f : Color.White * 0.16f, px);

            string sk = ShortKey(key);
            int kw = Math.Max(U(14), TW(sk, 1) + U(6));
            int kh = U(12);
            var kb = new Rectangle(r.X + U(3), r.Y + U(2), kw, kh);
            Rect(kb, active || ready ? accent : Color.Black * 0.68f);
            TextC(sk, kb.Center.X, kb.Y + (kh - U(7)) / 2, active || ready ? Kit.IronDark : Dim, 1);

            kit.Icon(icon, r.Right - U(11), r.Y + U(4), active || ready ? accent : Dim * 0.7f, 1);
            string bottomTxt = subOverride ?? label;
            ShadowL(Fit(bottomTxt, r.Width - U(6)), r.X + U(3), r.Bottom - U(11), active ? Color.White : ready ? Kit.Parchment * 0.94f : Dim, 1);
            rx -= U(4);
        }

        // Relic slot (when carried)
        if (B.HasRelic)
        {
            bool relReady = B.CannotRaise(p) == null;
            var holy = new Color(255, 224, 140);
            AbilitySlot(U(52), Ctl.Name(Act.Relic), "cross", relReady ? "RELIC" : "USED", relReady, false, holy);
        }

        // Aura Blade slot (when aura unlocked)
        if (B.AuraTier > 0)
        {
            bool aReady = !B.Quenched && !B.Spent;
            AbilitySlot(U(54), Ctl.First(Act.AuraBlade), "star", B.AuraBlade ? "LIT" : B.Quenched ? "QUENCH" : "BLADE", aReady, B.AuraBlade, Style.Aura);
        }

        // Rally slot (always present: shows cooldown fill & stamina gate)
        bool rallyCd = B.RallyCooldown > 0.05f;
        bool rallyReady = !rallyCd && p.Stamina >= 30f;
        float rallyProg = rallyCd ? 1f - Math.Clamp(B.RallyCooldown / MathF.Max(1f, B.Options.RallyCooldown), 0f, 1f) : 0f;
        string rallySub = rallyCd ? $"{B.RallyCooldown:0}S" : p.Stamina < 30f ? "STAM" : "RALLY";
        AbilitySlot(U(54), Ctl.First(Act.Rally), "flag", "RALLY", rallyReady, false, Gold, rallyProg, rallySub);

        // Weapon & Loadout slot (fills left side of tray)
        int weapW = rx - (player.X + pad);
        var wr = new Rectangle(player.X + pad, trayY, weapW, trayH);
        bool highlight = p.Couched || lanceReady;
        Rect(wr, highlight ? Kit.Mul(Gold, 0.24f) : new Color(18, 19, 24) * 0.92f);
        Frame(wr, highlight ? Gold : Kit.GiltDark * 0.78f, px);

        kit.Icon(WeaponIconOf(p.Type), wr.X + U(5), wr.Y + (wr.Height - U(7)) / 2, highlight ? Gold : Kit.Parchment, 1);
        int wtx = wr.X + U(16);
        string primName = p.Couched ? $"COUCHED [{ShortKey(Ctl.First(Act.Couch))}]"
            : lanceRecover ? $"RECOVER {p.Cooldown:0.0}S"
            : lanceReady ? $"{B.PlayerWeapon.ToUpperInvariant()} [{ShortKey(Ctl.First(Act.Couch))}]"
            : B.PlayerWeapon.ToUpperInvariant().Replace(" AND ", " & ");
        string ammoStr = p.Type.Ammo > 0 ? $" {p.Ammo}" : "";

        if (B.HasSecondWeapon && weapW >= U(128))
        {
            bool secBlocked = p.Mounted && B.SecondaryType is { HasShield: false, Ammo: 0 };
            string secAmmo = B.SecondaryAmmo > 0 ? $" {B.SecondaryAmmo}" : "";
            string secTxt = $"[{ShortKey(Ctl.First(Act.SwapWeapon))}] {B.SecondaryWeapon.ToUpperInvariant().Replace(" AND ", " & ")}{secAmmo}";
            int maxSecW = Math.Min(U(116), weapW / 2 + U(4));
            string secFit = Fit(secTxt, maxSecW);
            int secW = TW(secFit, 1) + U(10);
            var sr = new Rectangle(wr.Right - secW - U(3), wr.Y + U(4), secW, wr.Height - U(8));
            Rect(sr, Color.Black * 0.52f);
            Frame(sr, secBlocked ? Dim * 0.35f : Kit.GiltDark * 0.6f, px);
            ShadowR(secFit, sr.Right - U(5), sr.Y + (sr.Height - U(7)) / 2, secBlocked ? Dim * 0.72f : Style.Text * 0.88f, 1);

            int primMaxW = sr.X - wtx - U(4);
            ShadowL(Fit(primName + ammoStr, Math.Max(U(36), primMaxW)), wtx, wr.Y + (wr.Height - U(7)) / 2, highlight ? Gold : Kit.Parchment, 1);
        }
        else
        {
            ShadowL(Fit(primName + ammoStr, Math.Max(U(36), wr.Right - wtx - U(4))), wtx, wr.Y + (wr.Height - U(7)) / 2, highlight ? Gold : Kit.Parchment, 1);
        }

        // 4. Floating Status & Condition Strip directly above the plate (only drawn when active).
        DrawPlayerStatuses();
    }

    /// Compact status/condition pills floating cleanly above the player unit frame when any buff or debuff is active.
    void DrawPlayerStatuses()
    {
        var p = B.Player;
        if (!p.Active) return;
        int x = player.X, y = player.Y - U(18), maxRight = player.Right + U(40);
        void Pill(string icon, string text, Color col, bool debuff = false)
        {
            int pw = U(16) + TW(text, 1) + U(6);
            if (x + pw > maxRight) return;
            var r = new Rectangle(x, y, pw, U(14));
            Rect(r, debuff ? Kit.Mul(col, 0.28f) * 0.92f : new Color(14, 16, 22) * 0.88f);
            Frame(r, col * 0.85f, Math.Max(1, U(1)));
            kit.Icon(icon, r.X + U(4), r.Y + U(3), col, 1);
            ShadowL(text, r.X + U(14), r.Y + U(4), debuff ? Color.White : col, 1);
            x += pw + U(4);
        }

        if (B.Mad) Pill("fire", "THE FLAME", Bad, debuff: true);
        if (p.ShieldBroken) Pill("shield", "SHIELD BROKEN", Bad, debuff: true);
        if (p.GuardBroken) Pill("shield", "GUARD BROKEN", Bad, debuff: true);
        if (p.Poison > 0.1f) Pill("skull", $"POISON {p.Poison:0}", new Color(130, 215, 90), debuff: true);
        if (B.Time < p.WebbedUntil) Pill("chain", "SNARED", Warn, debuff: true);
        if (B.Fevered) Pill("fire", "FEVER", Bad, debuff: true);
        if (B.AuraBlade) Pill("star", "VALOUR BLADE", Style.Aura);
        if (B.Riposting) Pill("sword", "RIPOSTE", Gold);
        if (p.Couched) Pill("spear", "COUCHED", Gold);
    }

    /// Key hints show at the start of a fight and then get out of the way (F1 lists them all). The Control Hints setting turns
    /// the passive ones off (this strip, the camera keys, the F1 tag); alerts, prompts and what you have picked stay.
    const float HintsFor = 20;

    /// The swing (P2) under the reticle: a riposte window open, a chain of blows under way, the Black Flame on you.
    void SwingWords()
    {
        var p = B.Player;
        if (!p.Active) return;
        if (B.Mad) TextC("THE FLAME HAS YOU", W / 2f, H / 2f + U(36), Bad, 2);
        else if (B.Riposting && HudMode != FightHudMode.Minimal) TextC("RIPOSTE!", W / 2f, H / 2f + U(36), Gold, 2);
        else if (HudMode == FightHudMode.Full && B.Chain >= 1 && p.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover) TextC($"COMBO X{B.Chain + 1}", W / 2f, H / 2f + U(42), Gold, 1);
    }

    /// Bottom right: your arms. A number key picks who listens (gold); with none picked all of them do. Each chip shows the
    /// arm's picture, its men, its strength and what it was last told.
    void ArmChips()
    {
        if (armChips.Count == 0 || Deploying || OrdersVis < 0.02f) return;
        bool all = Selected.Count == 0;
        var cloth = SideArms(0).Ui;
        foreach (var (r, s, _) in armChips)
        {
            bool picked = !all && Selected.Contains(s), on = all || picked;
            var coHd = CompanyArms(s);
            Rect(r, picked ? Kit.Mul(Gold, 0.3f) * 0.85f : Color.Black * (on ? 0.6f : 0.4f)); // the chosen company glows gold
            Frame(r, picked ? Gold : Color.White * (all ? 0.3f : 0.1f), U(picked ? 3 : 1));
            if (picked) Rect(new Rectangle(r.X + U(6), r.Y - U(5), r.Width - U(12), U(3)), Gold);
            string keyText = BindLabelOf(s);
            int kw = Math.Max(U(12), TW(keyText, 1) + U(5));
            var kb = new Rectangle(r.X + U(3), r.Y + U(3), kw, U(12));
            Rect(kb, picked ? Gold : Color.Black * 0.6f);
            TextC(keyText, kb.Center.X, kb.Y + U(3), picked ? Kit.IronDark : on ? Color.White : Dim, 1);
            kit.Icon(RoleIconOf(s), kb.Right + U(3), r.Y + U(3), on ? coHd.Ui : Kit.Mul(coHd.Ui, 0.6f), 2);
            TextR($"{s.Alive}", r.Right - U(4), r.Y + U(3), on ? Color.White : Style.Text * 0.75f);
            var (oi, oc) = OrderMark(s);
            kit.Icon(oi, r.X + U(4), r.Y + U(20), on ? oc : Dim, 1);
            Text(FitLabel(shortNameOf(s), r.Width - U(19)), r.X + U(15), r.Y + U(21), on ? Style.Text : Style.Text * 0.6f, 1);
            kit.Gauge(new Rectangle(r.X + U(3), r.Bottom - U(7), r.Width - U(6), U(4)), Math.Clamp(s.Alive / (float)Math.Max(1, s.StartCount), 0f, 1f), on ? coHd.Ui : Dim);
        }
        string who = all ? "ORDERS GO TO ALL" : "ORDERS GO TO " + ListenWord() + "  (PRESS 0 FOR ALL)";
        int wh = Math.Max(U(13), (int)(TextUi * 11f) + U(6)); // essential writing, at the size you asked for
        int ww = TWE(who) + U(12), wx = Math.Min(armChips[0].R.Right, W - U(10)) - ww, wy = armChips[0].R.Y - wh - U(6);
        var wp = new Rectangle(wx, wy, ww, wh);
        Rect(wp, new Color(12, 14, 20) * 0.74f);
        Frame(wp, (all ? Color.White * 0.18f : Gold * 0.55f), U(1));
        TextER(who, wp.Right - U(6), (int)MathF.Round(TextMid(wy, wh)), all ? Style.Text * 0.85f : Gold);
    }

    /// The order you just gave, over the arms, fading: you hear the horn and read the word.
    void OrderToast()
    {
        if (string.IsNullOrEmpty(CombatPrompt)) return;
        float age = Ironfield.Ui.Now - CombatPromptAt;
        if (age is < 0 or > 2.6f) return;
        float a = Math.Clamp((2.6f - age) / 0.6f, 0, 1);
        int y = (armChips.Count > 0 ? armChips[0].R.Y : H - U(20)) - U(44);
        string s = Fit(CombatPrompt, U(460), 2);
        int tw = TW(s, 2), o = Math.Max(1, U(1)), x = W - U(14) - tw;
        Rect(new Rectangle(x - U(8), y - U(3), tw + U(16), U(20)), new Color(10, 12, 18) * (0.62f * a));
        Text(s, x + o, y + o, Color.Black * (0.85f * a), 2);
        Text(s, x, y, Color.Lerp(Color.Transparent, Gold, a), 2);
    }

    /// Contextual world interaction prompts near bottom-center (Pillar 3 P3.3):
    /// loose horse mount prompt with horse HP bar, siege engine prompt, couch lance, dismount, and look-orders.
    void DrawInteractPrompt()
    {
        var p = B.Player;
        if (!p.Active || WheelOpen) return;

        string? key = null, label = null;
        float? horseHpFrac = null;

        if (B.Manned is { } me)
        {
            key = Ctl.Name(Act.Interact);
            string ready = me.Reload > 0 ? $"WINDING {100 - me.Reload / me.Def.Reload * 100:0}%" : "READY";
            label = $"LEAVE   [{Ctl.Name(Act.Attack)}] LOOSE   {me.Def.Name.ToUpperInvariant()} {ready}";
        }
        else if (!p.Mounted)
        {
            LooseHorse? bestHorse = null;
            float bestD2 = 2.8f * 2.8f;
            foreach (var lh in B.LooseHorses)
            {
                float d2 = Vector2.DistanceSquared(lh.Pos, p.Pos);
                if (d2 < bestD2) { bestD2 = d2; bestHorse = lh; }
            }
            if (bestHorse != null)
            {
                key = Ctl.Name(Act.Interact);
                label = bestHorse.Team == p.Team ? "MOUNT HORSE" : "SEIZE HORSE";
                horseHpFrac = Math.Clamp(bestHorse.Hp / MathF.Max(1f, bestHorse.Mount.Hp), 0f, 1f);
            }
            else if (B.EngineNear(p) is { } near)
            {
                key = Ctl.Name(Act.Interact);
                label = $"MAN {near.Def.Name.ToUpperInvariant()}";
            }
        }
        else if (Battle.CanCouch(p) && !p.Couched && p.Speed >= 5.0f && p.Cooldown <= 0)
        {
            key = Ctl.Name(Act.Couch);
            label = "COUCH LANCE";
        }

        if (HoldPlace >= 0.25f) { key = null; label = "LET GO: HOLD THAT GROUND"; horseHpFrac = null; }
        else if (label == null && LookFoe is { Alive: > 0 } lf) { key = Ctl.Name(Act.Charge); label = $"ENGAGE {lf.Name.ToUpperInvariant()}"; }

        if (label == null) return;

        int keyW = key != null ? Math.Max(U(18), TW(key, 1) + U(10)) : 0;
        int labelW = TW(label, 1);
        int innerW = keyW + (key != null ? U(8) : 0) + labelW;
        int pw = Math.Max(U(148), innerW + U(24));
        int ph = horseHpFrac.HasValue ? U(36) : U(24);
        int px = (W - pw) / 2, py = H - U(156) - ph;
        var card = new Rectangle(px, py, pw, ph);
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int cb = Math.Max(4, U(6));
        chrome.Draw9(sb, card, UiChrome.PlateFill, 10, cb, Color.White * 0.94f);
        chrome.Draw9(sb, card, UiChrome.PlateFrame, 10, cb, Kit.Gilt * 0.88f);

        int tx = px + (pw - innerW) / 2;
        int ty = py + (horseHpFrac.HasValue ? U(5) : U(5));
        if (key != null)
        {
            var kb = new Rectangle(tx, ty, keyW, U(14));
            Rect(kb, Kit.Gilt);
            Frame(kb, Kit.IronDark, U(1));
            TextC(key, kb.Center.X, kb.Y + U(4), Kit.IronDark, 1);
            tx += keyW + U(8);
        }
        ShadowL(label, tx, ty + U(4), Kit.Parchment, 1);

        if (horseHpFrac is float hf)
        {
            int ix = px + U(10), gy = py + U(23);
            Color hpCol = hf > 0.3f ? HorseBright : Bad;
            kit.Icon("horse", ix, gy - U(1), hpCol, 1);
            int gx = ix + U(13), gw = pw - U(24) - U(13);
            Bar(new Rectangle(gx, gy, gw, U(6)), hf, hpCol, 0x105);
        }
    }

    /// Mid-right forged-brass skill-up toasts emitted live during combat (Pillar 3 P3.4).
    void DrawSkillToasts()
    {
        if (B.SkillToasts.Count == 0 || HudMode == FightHudMode.Minimal) return;
        const float life = 3.5f;
        int shown = 0;
        int baseY = U(46);
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int cb = Math.Max(4, U(6));
        for (int i = B.SkillToasts.Count - 1; i >= 0 && shown < 3; i--)
        {
            var toast = B.SkillToasts[i];
            float age = B.Time - toast.Time;
            if (age < 0f || age > life) continue;
            float slideIn = Ease.Out(Math.Clamp(age / 0.25f, 0f, 1f));
            float alpha = Math.Clamp((life - age) / 0.6f, 0f, 1f) * slideIn;
            string title = $"{toast.Skill.ToUpperInvariant()} {toast.NewLevel}";
            string sub = "SKILL INCREASED";
            int tw = Math.Max(U(186), Math.Max(TW(title, 2), TW(sub, 1)) + U(46));
            int th = U(38);
            int slideOff = (int)((1f - slideIn) * U(42));
            int x = W - U(14) - tw + slideOff;
            int y = baseY + shown * (th + U(6));
            var r = new Rectangle(x, y, tw, th);
            chrome.Draw9(sb, r, UiChrome.PlateFill, 10, cb, Color.White * (0.95f * alpha));
            chrome.Draw9(sb, r, UiChrome.PlateFrame, 10, cb, Kit.Gilt * (0.96f * alpha));
            kit.Icon("star", r.X + U(9), r.Y + U(11), Gold * alpha, 3);
            ShadowL(title, r.X + U(34), r.Y + U(7), Gold * alpha, 2);
            ShadowL(sub, r.X + U(34), r.Y + U(24), Kit.Parchment * (0.88f * alpha), 1);
            shown++;
        }
    }

    string HintLine() => $"{Ctl.Name(Act.CommandView)} OVERHEAD   {Ctl.Name(Act.FieldCommand)} COMMAND MODE   {Ctl.Name(Act.OrderWheel)} ORDER RING   {Ctl.Name(Act.Help)} KEYS";

    /// The key strip's plate at the top right while the hints show, else empty (the barks keep clear of it).
    Rectangle HintStrip()
    {
        if (Settings.Current.HideControlHints || B.Time > HintsFor) return Rectangle.Empty;
        int w = TW(HintLine(), 1);
        return new Rectangle(W - U(16) - w, U(5), w + U(12), U(16));
    }

    void FightHints()
    {
        var strip = HintStrip();
        if (strip.IsEmpty) return;
        Rect(strip, Color.Black * 0.5f); // a plate: the sky is pale
        Text(HintLine(), strip.X + U(6), U(10), Color.White, 1);
    }

    /// The order ring (hold its key in the fight view; time slows): eight pictures round the reticle, the one the mouse
    /// leans toward in gold with its name in the middle. Let go to give it.
    void Wheel()
    {
        Rect(new Rectangle(0, 0, W, H), Color.Black * 0.3f);
        var c = WheelPos();
        var order = WheelOrder;
        for (int i = 0; i < order.Length; i++)
        {
            float a = -MathHelper.PiOver2 + i * MathHelper.TwoPi / order.Length;
            bool on = i == WheelSector;
            var at = c + new Vector2(MathF.Cos(a) * 1.25f, MathF.Sin(a)) * U(on ? 118 : 110);
            var info = Info[order[i]];
            int tw = Math.Max(U(on ? 66 : 58), TW(info.Short, 1) + U(on ? 14 : 10)), ts = U(on ? 50 : 44); // wide enough for its word
            var r = new Rectangle((int)at.X - tw / 2, (int)at.Y - ts / 2, tw, ts);
            Rect(new Rectangle(r.X + U(2), r.Y + U(3), r.Width, r.Height), Color.Black * 0.45f);
            kit.VGrad(r, on ? new Color(104, 84, 36) : new Color(38, 40, 46), on ? new Color(54, 44, 20) : Kit.IronDark, 1);
            Frame(r, on ? Gold : Color.White * 0.22f, U(on ? 2 : 1));
            kit.Icon(info.Icon, r.Center.X - U(10), r.Y + (on ? U(8) : U(5)), on ? Gold : Style.Text, 3);
            TextC(info.Short, r.Center.X, r.Bottom - U(12), on ? Gold : Color.White, 1);
            if (info.Key is Act k && Ctl.Name(k) is { Length: <= 2 } kn && !(k == Act.Spacing && Ctl.Share(k, Act.CameraView)))
            {
                if (on) { var kb = new Rectangle(r.Right - TW(kn, 1) - U(6), r.Y + U(2), TW(kn, 1) + U(4), U(10)); Rect(kb, Gold); TextR(kn, r.Right - U(4), r.Y + U(3), Kit.IronDark, 1); }
                else TextR(kn, r.Right - U(3), r.Y + U(3), Style.Text * 0.85f, 1);
            }
        }
        var mid = new Rectangle((int)c.X - U(74), (int)c.Y - U(30), U(148), U(44));
        Rect(mid, Color.Black * 0.6f);
        if (WheelSector >= 0 && WheelSector < order.Length)
        {
            var info = Info[order[WheelSector]];
            bool atFoe = order[WheelSector] is Cmd.Charge or Cmd.Engage && LookFoe != null;
            string title = atFoe ? $"{(order[WheelSector] == Cmd.Charge ? "CHARGE" : "ENGAGE")} {LookFoe!.Name.ToUpperInvariant()}" : info.Name;
            Shadowed(title, c.X, c.Y - U(24), atFoe ? Foe : Gold, title.Length > 14 ? 1 : 2, 1);
        }
        else Shadowed("ORDERS", c.X, c.Y - U(24), Color.White, 2, 1);
        Shadowed("TO " + ListenWord(), c.X, c.Y - U(2), Style.Text, 1, 1);
    }

    // ---------- the captain's ring ----------

    /// What the captain's ring holds: the things only he does, kept off the keyboard (each keeps its own key as a shortcut).
    public enum CapCmd { Swap, Relic, Mount, Couch }
    /// Round the ring from the top, clockwise.
    public static readonly CapCmd[] CaptainRing = { CapCmd.Swap, CapCmd.Relic, CapCmd.Mount, CapCmd.Couch };

    /// One slot of the captain's ring as it stands now: its word, picture, a line under it, whether it can be done, and its key.
    (string Name, string Icon, string Sub, bool Ready, Act Key) CapSlot(CapCmd c)
    {
        var p = B.Player;
        switch (c)
        {
            case CapCmd.Swap:
                return ("SWAP", "sword", B.HasSecondWeapon ? "WEAPON" : "ONLY ONE", B.HasSecondWeapon, Act.SwapWeapon);
            case CapCmd.Relic:
                return ("RELIC", "cross", !B.HasRelic ? "NONE" : B.CannotRaise(p) == null ? "RAISE IT" : "RAISED", B.HasRelic && B.CannotRaise(p) == null, Act.Relic);
            case CapCmd.Mount:
                return (p.Mounted ? "DISMOUNT" : "MOUNT", "horse", p.Mounted ? "SLOW FIRST" : "HORSE NEAR", p.Mounted ? MathF.Abs(p.Speed) <= 1.5f : true, Act.Interact);
            default:
                return (p.Couched ? "LANCE UP" : "COUCH", "spear", Battle.CanCouch(p) ? "AT GALLOP" : "NEED LANCE", Battle.CanCouch(p) && (p.Couched || p.Speed >= 5.0f), Act.Couch);
        }
    }

    /// The captain's ring (hold its key in the fight view; time slows): their weapons, the relic and his horse round the
    /// reticle, greyed when he cannot do them now. Let go over one to do it.
    void CaptainWheel()
    {
        Rect(new Rectangle(0, 0, W, H), Color.Black * 0.3f);
        var c = WheelPos();
        var ring = CaptainRing;
        for (int i = 0; i < ring.Length; i++)
        {
            var (name, icon, sub, ready, _) = CapSlot(ring[i]);
            float a = -MathHelper.PiOver2 + i * MathHelper.TwoPi / ring.Length;
            bool on = i == WheelSector;
            var at = c + new Vector2(MathF.Cos(a) * 1.3f, MathF.Sin(a)) * U(on ? 122 : 114);
            int tw = Math.Max(U(on ? 82 : 74), Math.Max(TW(name, 1), TW(sub, 1)) + U(on ? 12 : 10)), ts = U(on ? 58 : 52); // wide enough for both its lines
            var r = new Rectangle((int)at.X - tw / 2, (int)at.Y - ts / 2, tw, ts);
            var lit = ready ? (on ? Gold : Style.Aura) : Dim * 0.55f;
            Rect(new Rectangle(r.X + U(2), r.Y + U(3), r.Width, r.Height), Color.Black * (ready ? 0.45f : 0.25f));
            kit.VGrad(r, on && ready ? new Color(104, 84, 36) : ready ? new Color(40, 42, 48) : new Color(22, 24, 28) * 0.82f, on && ready ? new Color(54, 44, 20) : ready ? Kit.IronDark : new Color(14, 15, 18) * 0.82f, 1);
            Frame(r, on ? (ready ? Gold : Dim * 0.6f) : Color.White * (ready ? 0.26f : 0.1f), U(on ? 2 : 1));
            kit.Icon(icon, r.Center.X - U(10), r.Y + U(5), lit, 3);
            TextC(Fit(name, r.Width - U(6)), r.Center.X, r.Bottom - U(22), ready ? (on ? Gold : Color.White) : Dim * 0.62f, 1);
            TextC(Fit(sub, r.Width - U(6)), r.Center.X, r.Bottom - U(12), ready ? Style.Text * 0.8f : Dim * 0.5f, 1);
        }
        var mid = new Rectangle((int)c.X - U(74), (int)c.Y - U(30), U(148), U(44));
        Rect(mid, Color.Black * 0.6f);
        if (WheelSector >= 0 && WheelSector < ring.Length)
        {
            var (name, _, sub, ready, key) = CapSlot(ring[WheelSector]);
            Shadowed(Fit(name, U(144), 2), c.X, c.Y - U(24), ready ? Gold : Dim, 2, 1);
            Shadowed(ready ? $"KEY {Ctl.Name(key)}" : sub, c.X, c.Y - U(2), Style.Text, 1, 1);
        }
        else
        {
            Shadowed("CAPTAIN", c.X, c.Y - U(24), Color.White, 2, 1);
            Shadowed("LEAN TO ONE, LET GO", c.X, c.Y - U(2), Style.Text, 1, 1);
        }
    }
}
