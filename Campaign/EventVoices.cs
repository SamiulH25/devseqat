namespace Ironfield;

/// Who speaks in an event and as which people (docs/pre-demo/EVENTS.md): the other party, and you.
public sealed partial class Campaign
{
    /// `EventDef.Voice`: a role of the cast, someone of the place, one of your rank and file, or a story person.
    public static readonly string[] VoiceRoles = { "man", "other", "companion", "lord", "local", "own" };

    /// Your replies are in the voice of the land you were born in.
    public string CaptainPeople => Captain.Homeland >= 0 && Captain.Homeland < S.Factions.Count ? S.Factions[Captain.Homeland].Culture : Me.Culture;

    /// The people the event's speaker speaks like. A named man keeps the people he was born to, whatever troop he is now.
    public string SpeakerPeople(EventDef e, PendingEvent pe)
    {
        string Local()
        {
            var s = pe.Settlement >= 0 ? SettlementById(pe.Settlement) : S.Settlements.MinBy(x => Microsoft.Xna.Framework.Vector2.DistanceSquared(x.Pos, Player.Pos));
            return s?.Culture ?? CaptainPeople;
        }
        string Of(int companion) => CharacterById(companion) is Character ch ? CultureOfCharacter(ch) : Local();
        string Man(int id) => LivingMan(id) is { People.Length: > 0 } m ? m.People : Own();
        string Own() => Player.Companies.OrderByDescending(k => k.Id == pe.Company).ThenByDescending(k => k.Men).FirstOrDefault()?.Culture is { Length: > 0 } c && c != "common" ? c : CaptainPeople;
        return e.Voice switch
        {
            "man" => Man(pe.Soldier),
            "other" => Man(pe.Other),
            "companion" => Of(pe.Companion),
            "lord" => Of(pe.Lord),
            "own" => Own(),
            _ => Story.People.TryGetValue(e.Voice, out var p) && p.Culture != "" ? p.Culture : Local(),
        };
    }

    /// The label over the speaker's words ("Your carter", "The reeve"), and the words that open the page, in quotes if spoken.
    public string SpeakerName(EventDef e, PendingEvent pe) => Fill(e.Who, pe);
    public string Opening(EventDef e, PendingEvent pe) => Quoted(e, Fill(e.Text.In(SpeakerPeople(e, pe)), pe));
    static string Quoted(EventDef e, string line) => e.Voice == "" || line == "" ? line : $"\"{line}\"";
}
