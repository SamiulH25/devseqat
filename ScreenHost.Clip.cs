using Microsoft.Xna.Framework;

namespace Ironfield;

/// ScreenHost: what a clip script may stage (Clip.cs): the state a scene starts from, never what happens in it.
sealed partial class ScreenHost
{
    internal BattleScreen Battle => battle;
    internal MapScreen Map => map;
    internal void ClipBoot() { mode = Mode.Title; title.BeginIntro(true); }

    internal void ClipStage(string what)
    {
        var c = map.ClipCampaign;
        var a = what.Split(' ');
        void Meet(Party? p) { if (p == null) throw new Exception("nobody to meet"); c.S.Event = null; c.Beat = null; p.Pos = c.Player.Pos + new Vector2(2, 0); c.Encounter = p; map.Stage("encounter"); }
        switch (a[0])
        {
            case "fight": battle.ClipFight(a.Length > 1); break;
            case "join": battle.ClipJoin(a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 1.5f); break;
            case "close": battle.ClipClose(); break;
            case "champion": // the captain late in a career: that troop's harness, a strong arm
            {
                var p = battle.Battle.Player; var t = p.Type.Clone(); var like = Troops.Get(a[1]);
                t.Look = like.Look; t.Armor = MathF.Max(t.Armor, like.Armor); t.MaxHp *= 1.6f; t.Damage *= 2f;
                p.Type = t; p.Hp = t.MaxHp; break;
            }
            case "dress": // a tester save made fit to be seen
                c.Player.Name = string.Join(' ', a.Skip(1)); c.S.Log.Clear();
                if (c.Me is { Name: "You" or "" } me) me.Name = "Edric Hale";
                c.Captain.Renown = 900; break;
            case "recruits": { var st = c.Player.Companies[0].Main!; st.Troop = a[1]; st.Men = 60; foreach (var o in c.Player.Companies[0].Stacks.Where(o => o != st).ToList()) c.Player.Companies[0].Stacks.Remove(o); break; }
            case "men": c.Encounter = null; if (c.RaiseEvent(a[1]) == null) throw new Exception("no such event now"); map.Stage("event"); break;
            case "enter": { var s = map.ClipPlace(a[1])!; c.Captain.Contract = s.Faction; c.Player.Pos = s.Pos; c.Player.Moving = false; map.Stage("street", s); break; }
            case "film": PlayFilm(); break;
            case "clear": c.Encounter = null; c.S.Event = null; c.EventOutcome = null; c.Beat = null; c.Report = null; c.Arrived = null; map.Stage("close"); break;
            case "hour": c.S.Hours = Math.Floor(c.S.Hours / 24) * 24 + double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); break;
            case "event": c.Encounter = null; c.EventOutcome = null; c.S.Event = new PendingEvent { Id = a[1], Settlement = c.S.Settlements.First(s => s.Kind == SettlementKind.Town).Id, Lord = c.S.Characters.First(k => k.Kind == "lord" && !k.Dead).Id }; map.Stage("event"); break;
            case "meet":
                Meet(a[1] switch
                {
                    "lord" => c.S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && c.Hostile(p, c.Player)).OrderByDescending(p => p.Men).FirstOrDefault(),
                    "troll" => c.Rares.FirstOrDefault(),
                    "dead" => c.RaiseHost(new Grave { Pos = c.Player.Pos + new Vector2(6, 4), Dead = 150, Hours = c.S.Hours }),
                    "holdout" => c.Holdouts.OrderByDescending(h => h.Men).FirstOrDefault(),
                    _ => c.ShotBand(a[1]) ?? c.S.Parties.Where(p => p.Kind == PartyKind.Bandit && !p.Down).OrderByDescending(p => p.Men).FirstOrDefault(),
                });
                break;
            case "near": { var s = map.ClipPlace(a[1])!; c.Player.Pos = s.Pos + new Vector2(float.Parse(a[2]), float.Parse(a[3])); c.Player.Goal = c.Player.Pos; c.Player.Moving = false; map.Stage("close"); break; }
            case "friend": { var s = map.ClipPlace(a[1])!; c.Captain.Contract = s.Faction; break; }
            case "siege": { var s = c.Besieging ?? map.ClipPlace("castle!")!; c.Player.Pos = s.Pos + new Vector2(4, 0); c.Encounter = null; if (c.Besieging == null) { if (!c.CanBesiege(s, out var why)) throw new Exception(why); c.Besiege(s); } s.SiegeSince -= 13; map.Stage("siege", s); break; }
            case "assault": StartCampaignBattle(c.PrepareAssault(c.Besieging!)); break;
            case "fullxp": foreach (var st in c.Player.Companies.Select(k => k.Main!)) st.Xp = st.PoolCap; break;
            case "aura": c.Captain.AuraTier = int.Parse(a[1]); break;
            default: throw new Exception("do what? " + what);
        }
    }
}
