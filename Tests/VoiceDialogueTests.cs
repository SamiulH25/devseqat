using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests for the Acoustic Instrument Speech engine, new instruments.bank voices,
/// battle bark loading, and multi-turn diplomacy/parley scenes.
public static partial class SelfTest
{
    static void VoiceBankAndSpeech()
    {
        var bank = AudioBank.Shared;
        string[] expected = { "bassoon", "english_horn", "cello_solo", "trombone_muted", "clarinet", "voice_ooh", "steppe_reed" };
        foreach (var id in expected)
            Check(bank.HasVoice(id), $"instruments.bank has new voice '{id}'");

        string[] cultures = { "northern", "azure", "crimson", "southern", "steppe", "league", "order" };
        foreach (var c in cultures)
        {
            var prof = VoiceProfile.ForRegion(c);
            var pcm1 = VoiceSpeech.Render(prof, "Shields tight! Hold the ridge, captain?", VoiceMood.Command, 10);
            var pcm2 = VoiceSpeech.Render(prof, "Shields tight! Hold the ridge, captain?", VoiceMood.Command, 10);
            var (peak, rms, finite) = Level(pcm1);
            Check(finite && pcm1.Length > 2000 && peak > 0.05f && peak <= 1.0f && rms > 0.01f, $"speech renders cleanly for {c}");
            Check(pcm1.Length == pcm2.Length && pcm1[500] == pcm2[500], $"speech render is deterministic for {c}");
        }
    }

    /// Every line of the films is said whole before its shot ends, and Alden's rage does not sound like his grief: louder, quicker, harsher.
    static void FilmVoiced()
    {
        foreach (var line in AldenLines.Opening.Concat(AldenLines.FirstFight))
        {
            var pcm = VoiceSpeech.Render(VoiceProfile.Alden, line);
            var (peak, rms, finite) = Level(pcm);
            float secs = pcm.Length / (float)VoiceSpeech.DefaultRate;
            Check(finite && peak is > 0.05f and <= 1f && rms > 0.01f, $"audible (peak {peak:0.00}, rms {rms:0.000}): {line.Text}");
            Check(secs + 0.5f <= line.Seconds, $"said in {secs:0.0} s of {line.Seconds:0.0}: {line.Text}");
        }
        const string same = "ALL MORNING THEY KILLED US.";
        float[] Spoken(VoiceMood m) => VoiceSpeech.Render(VoiceProfile.Alden, new FilmLine(0, same, m, m));
        float[] rage = Spoken(VoiceMood.Rage), grief = Spoken(VoiceMood.Grief);
        Check(rage.SequenceEqual(Spoken(VoiceMood.Rage)), "spoken the same each time");
        Check(rage.Length < grief.Length * 0.8f && Level(rage).Rms > Level(grief).Rms * 1.6f, $"rage is quicker and louder than grief ({rage.Length} against {grief.Length}, {Level(rage).Rms:0.00} against {Level(grief).Rms:0.00})");
        Check(Spoken(VoiceMood.Warm).Length < grief.Length * 0.8f, "a story enjoyed is quicker than grief");
        float gap = VoiceSpeech.Sentences("ONE. TWO! THREE").Count;
        Check(gap == 3, "sentences are told apart");
    }

    /// A person has one voice for life: nothing said, felt or earned changes the instrument.
    static void VoicesForLife()
    {
        var bank = AudioBank.Shared;
        var casts = VoiceProfile.Casts;
        var ids = casts.SelectMany(c => new[] { c.Value.Noble.Id, c.Value.Man.Id, c.Value.Woman.Id }.Distinct()).ToList();
        Check(ids.All(bank.HasVoice), "every cast instrument is in the bank");
        Check(ids.Distinct().Count() == ids.Count, "no two peoples share an instrument");
        Check(ids.Append(VoiceProfile.AldenInstrument).Where(i => i.StartsWith("say_")).All(i => bank.HasVoice(i + "_hot")), "every recorded voice can be played angry");
        Check(!ids.Contains(VoiceProfile.AldenInstrument) && bank.HasVoice(VoiceProfile.AldenInstrument), "Alden's instrument is his alone");

        // A man of the ranks, made sergeant, then companion, is the same man, and promotion to another people's troop does not change him.
        var m = new Soldier { Id = 77, Nature = "Grim", People = "northern_fjord", Troop = "brevon_fyrd" };
        var ranks = VoiceProfile.ForSoldier(77, "northern_fjord", "Grim");
        Check(VoiceProfile.ForCharacter(new Character { Id = 9, Kind = "companion", Culture = "azure", Manner = "Merry", Calling = "Lance", Ranks = m }) == ranks, "a companion keeps the voice he had in the ranks");
        Company Co(bool sergeant) => new("brevon_fyrd", 12, "infantry", 1, "Test", Named: new[] { new NamedSpec(77, "brevon_fyrd", "Wat", Nature: "Grim", Battles: sergeant ? 20 : 0, People: "northern_fjord") });
        foreach (bool sgt in new[] { false, true })
        {
            var b = new Battle(5, new ArmySpec("mine", 0, new List<Company> { Co(sgt) }), new ArmySpec("theirs", 0, new List<Company> { new("goblin", 8, "infantry", 2) }), new BattleOptions());
            var wat = b.Units.First(u => u.SoldierId == 77);
            Check(VoiceProfile.ForUnit(wat, b.Options) == ranks, $"and the same voice in battle (sergeant: {sgt})");
            Check(b.Units.Where(u => u.Type.Wild && !u.IsLeader).All(u => VoiceProfile.ForUnit(u, b.Options) == null), "creatures speak on no instrument");
        }
        // A lord keeps his through a change of office, realm and age; a lady speaks higher on her people's noble instrument.
        var lord = new Character { Id = 31, Kind = "kin", Culture = "crimson", Faction = 1, Age = 20, Traits = { "Pious" } };
        var young = VoiceProfile.ForCharacter(lord);
        lord.Kind = "lord"; lord.Faction = 3; lord.Age = 63;
        Check(VoiceProfile.ForCharacter(lord) == young && young.Instrument == casts["crimson"].Noble.Id, "a lord's voice is his for life");
        lord.Female = true;
        var lady = VoiceProfile.ForCharacter(lord);
        Check(lady.Instrument == young.Instrument && lady.Root >= young.Root + 7, "a lady speaks higher on the same instrument");

        foreach (var (people, cast) in casts)
            foreach (bool noble in new[] { true, false })
                foreach (bool woman in new[] { true, false })
                    foreach (var mood in Enum.GetValues<VoiceMood>())
                    {
                        var pcm = VoiceSpeech.Render(VoiceProfile.ForRegion(people, noble, woman), "Stand with me, or stand aside!", mood);
                        var (peak, rms, finite) = Level(pcm);
                        Check(finite && peak is > 0.05f and <= 1f && rms is > 0.02f and < 0.5f, $"{people} noble {noble} woman {woman} {mood}: peak {peak:0.00}, rms {rms:0.000}");
                    }
        Check(VoiceSpeech.Opening("One two three. Four five six seven. Eight.", 5) == "One two three.", "a long line ends at a sentence");
        Check(VoiceSpeech.Opening("One two three, four five six seven eight nine.", 5) == "One two three.", "or at a comma");
    }

    static void BattleBarksAndParley()
    {
        Check(BattleBarks.All.Count >= 70, "barks.json loaded expanded battle vocal stims");
        string[] topics =
        {
            "order_hold", "order_charge", "order_reckless", "order_follow", "order_advance", "order_fallback",
            "order_move", "order_form_here", "order_fire", "order_hold_fire", "order_cast_hold", "order_cast_free",
            "order_relieve", "order_merge", "order_split", "order_rebound_echo",
            "form_wall", "form_square", "form_wedge", "form_loose", "form_line",
            "brace_call", "brace_hit", "rally_answer", "flank_warn", "waver_hold",
            "arrows_out", "volley_call", "clash_cry", "victory_cheer", "foe_brace", "foe_charge",
            "foe_grudge_taunt",
        };
        foreach (var t in topics)
            Check(BattleBarks.Pick(t, "Steady", 7).Length > 0, $"barks.json topic '{t}' resolves");

        // Origin-styled vocal stims: each people speaks in its own voice, and subcultures map cleanly
        string[] origins = { "azure", "crimson", "northern", "southern", "steppe", "league", "order", "bandit" };
        var braceByOrigin = origins.Select(c => BattleBarks.Pick("brace_call", "", 3, c)).ToList();
        Check(braceByOrigin.Distinct().Count() == origins.Length, "every troop origin has its own distinct brace call");
        var holdByOrigin = origins.Select(c => BattleBarks.Pick("order_hold", "", 3, c)).ToList();
        Check(holdByOrigin.Distinct().Count() == origins.Length, "every troop origin has its own distinct hold rebound");
        Check(BattleBarks.Pick("brace_call", "", 3, "northern_fjord") == BattleBarks.Pick("brace_call", "", 3, "northern"), "subculture maps to parent origin voice");
        Check(BattleBarks.Pick("order_hold", "", 3, "common") == BattleBarks.Pick("order_hold", "", 3, ""), "common falls back to generic lines");

        // Rebound commands (primary + second-company relay echo) and brace calls are read-only and replay-safe
        var b = new Battle(11,
            new ArmySpec("mine", 0, new List<Company> { new("manor_foot", 16, "infantry", 1), new("brevon_fyrd", 16, "infantry", 2) }),
            new ArmySpec("theirs", 0, new List<Company> { new("march_scouts", 10, "cavalry", 3) }),
            new BattleOptions());
        for (int i = 0; i < 400; i++) b.Update(1 / 60f); // advance past t=6s
        int before = b.Spoken.Count;
        var mine = b.SquadsOf(0).ToList();
        b.SpeakSquadOrder(mine, "form_wall");
        Check(b.Spoken.Count == before, "rebound command waits briefly after the horn");
        for (int i = 0; i < 20; i++) b.Update(1 / 60f); // +0.33s: primary rebound fires
        Check(b.Spoken.Count == before + 1 && b.Spoken[^1].Key, "primary company rebounds the command");
        for (int i = 0; i < 30; i++) b.Update(1 / 60f); // +0.50s: second-company relay echo fires
        Check(b.Spoken.Count == before + 2 && !b.Spoken[^1].Key, "second company echoes the command down the line");
        int beforeBrace = b.Spoken.Count;
        b.SpeakBrace(mine[0]);
        Check(b.Spoken.Count == beforeBrace + 1 && b.Spoken[^1].Key, "call to brace fires cleanly");
        b.SpeakBrace(mine[0]);
        Check(b.Spoken.Count == beforeBrace + 1, "call to brace respects cooldown");

        Check(DialogueLibrary.All.Count >= 3, "parley.json loaded multi-turn scenes");
        var camp = Campaign.New(seed: 19, layout: 5);
        var lord = camp.S.Characters.First(c => c.Kind == "lord" && !c.Dead);
        var run = camp.StartDialogue(lord, "lord");
        Check(run != null && run.Current != null && run.Current.Choices.Count >= 2, "lord multi-turn dialogue starts cleanly");
        float beforeOp = camp.OpinionOfYou(lord);
        string act = camp.ChooseDialogue(run!, run!.Current!.Choices[0]);
        Check(act == "" && run.NodeId != run.Scene.Entry, "choosing a stance advances to the next node");
        Check(camp.OpinionOfYou(lord) >= beforeOp, "honourable stance improves or holds lord opinion");

        // A band paid off lets you pass; a hold is left alone until you ride at it.
        camp.S.MercyUntil = 0;
        var band = camp.S.Parties.First(p => p.Kind == PartyKind.Bandit && !p.Down && !p.Lair);
        band.Pos = camp.Player.Pos; band.Cooldown = camp.Player.Cooldown = 0;
        camp.Clash(camp.Player, band);
        Check(camp.Encounter == band, "a band in your path stops you");
        camp.Part();
        camp.Clash(camp.Player, band);
        Check(camp.Encounter == null, "a band that let you pass does not stop you again");
        var hold = camp.S.Parties.First(p => p.Lair && !p.Down && camp.Hostile(camp.Player, p));
        hold.Pos = camp.Player.Pos; hold.Cooldown = 0;
        camp.Clash(camp.Player, hold);
        Check(camp.Encounter == null, "marching over a hold starts no fight");
        camp.Chase(hold);
        camp.Clash(camp.Player, hold);
        Check(camp.Encounter == hold, "riding at a hold does");

        // Fog of war: the land round you is known, the far side of the map is not, and strangers out there are not shown.
        camp.Encounter = null; camp.Player.ChaseId = -1; camp.S.Contracts.Clear();
        var far = new Vector2(camp.Player.Pos.X > 0 ? -1 : 1, camp.Player.Pos.Y > 0 ? -1 : 1) * camp.Map.ExtentUsed * 0.9f;
        Check(camp.IsExplored(camp.Player.Pos) && !camp.IsExplored(far), "only the land round you is explored at first");
        band.Pos = far;
        Check(!camp.Shown(band), "a band far off is not shown");
        var home = camp.Player.Pos;
        camp.Player.Pos = far; camp.Scout(); camp.Player.Pos = home;
        Check(camp.IsExplored(far) && !camp.Shown(band), "land once seen stays known, but who is there does not");
    }
}
