namespace Ironfield;

/// One thing you can say to a lord now: the words, what it is for, what it brings (shown on hover), why it is barred (""),
/// its odds (below 0: no check), and where it leads: another menu, or a topic to raise with an argument.
public sealed record Reply(string Id, string Words, string Tag, string Brings = "", string Why = "", float Odds = -1, string Menu = "", string Topic = "", string Arg = "");

/// Campaign: an audience (docs/pre-demo/AUDIENCE.md). What you might say to this lord today, as spoken lines in small menus, and
/// what came of it. The screen is MapScreen.Talk.cs; the rules are Talk.cs and Favours.cs.
public sealed partial class Campaign
{
    /// How each way of putting a request is tagged; your words for it are in Data/talk.json ("you_case_<arg>").
    static readonly Dictionary<string, string> Pleas = new()
    { [""] = "PLAIN", ["honour"] = "HONOUR", ["glory"] = "GLORY", ["faith"] = "FAITH", ["fear"] = "FEAR", ["gold"] = "100 CROWNS", ["promise"] = "A PROMISE" };
    static readonly string[] AskMenu = { "news", "walls", "hearts", "lords" }, GiveMenu = { "gift", "gift_horse", "insult" }, MoneyMenu = { "work", "loan" };

    /// Your words for a topic (Data/talk.json "you_<topic>"), as your homeland says them.
    string SayWords(Character ch, string topic)
    {
        var fits = TalkLines.All.Where(l => l.Topic == "you_" + topic).ToList();
        return fits[Math.Abs(Rng.Mix(ch.Id, Day, 5)) % fits.Count].Text.In(CaptainPeople)
            .Replace("{lord}", ch.Kind == "kin" ? ch.First != "" ? ch.First : ch.Name : ch.Female ? "my lady" : "my lord")
            .Replace("{Lord}", ch.Female ? "My lady" : "My lord").Replace("{sir}", ch.Female ? "my lady" : "sir");
    }

    /// How a topic's help text reads for this person.
    public string TopicText(Character ch, string topic)
    {
        string t = TopicOf(topic).Text;
        if (topic == "deal") t = $"{WantTask(ch).Task} within {PromiseDays} days: two favours and lasting regard.";
        if (topic == "parole") t = $"{(PartyOfChar(ch) is Party p ? LordRansom(p) / 2 : 0)} crowns now, and twenty days without a fight.";
        if (!ch.Female) return t;
        return string.Join(" ", t.Split(' ').Select(w => w switch { "He" => "She", "he" => "she", "his" => "her", "His" => "Her", "him" => "her", "him." => "her.", _ => w }));
    }

    Reply ReplyFor(Character ch, string topic) => new(topic, SayWords(ch, topic), TagOf(ch, topic), TopicText(ch, topic), CannotAsk(ch, topic) ?? "",
        Checked(topic) ? Odds(ch, topic) : -1, Checked(topic) ? "case:" + topic : "", topic);

    string TagOf(Character ch, string topic) => topic switch
    {
        "deal" => "PROMISE", "coffers" => $"{CofferCrowns} CROWNS", "repay" => $"{RepayCrowns} CROWNS", "gift" => "100 CROWNS", "gift_horse" => "A HORSE", "insult" => "INSULT",
        "repay_loan" => $"{S.Loans.FirstOrDefault(l => l.Lord == ch.Id)?.Amount ?? 0} CROWNS", "free" => "MERCY", "court" => $"COURT {ch.Courted}/3", "wants" => "ASK", "work" => "WORK",
        _ when FavourTopics.Contains(topic) => TopicOf(topic).Label, _ => TopicOf(topic).Label,
    };

    /// What you might say to him now. Menus: "" (the first), "ask", "favour", "money", "give", "case:topic" (how you put it).
    public List<Reply> Replies(Character ch, string menu = "")
    {
        var open = TopicsFor(ch).Select(t => t.Id).ToHashSet();
        var list = new List<Reply>();
        void Add(string topic) { if (open.Contains(topic)) list.Add(ReplyFor(ch, topic)); }
        void Sub(string id, string words, string tag, string[] topics, string brings = "")
        {
            var of = topics.Where(open.Contains).ToList();
            if (of.Count == 0) return;
            var whys = of.Select(t => CannotAsk(ch, t)).ToList();
            // A menu none of whose lines can be said shows why, unless the lines are worth reading for themselves.
            list.Add(new Reply(id, words, tag, brings, id != "favour" && whys.All(w => w != null) ? whys[0]! : "", Menu: id));
        }
        if (menu.StartsWith("case:"))
        {
            string topic = menu[5..];
            foreach (var (arg, tag) in Pleas)
            {
                if (arg == "gold" && (S.Gold < 100 || topic is "loan" or "parole") || arg == "promise" && (!ch.WantKnown || ch.Want == "" || ch.Promise != "" || PromisesMade >= 2)) continue;
                if (arg == "fear" && topic is ("loan" or "hand")) continue;
                list.Add(new Reply("case_" + arg, SayWords(ch, "case_" + arg), tag, arg == "promise" ? WantTask(ch).Task + "." : arg == "gold" ? "Spent whatever the answer." : "", CannotAsk(ch, topic) ?? "",
                    Odds(ch, topic, arg == "" ? Array.Empty<string>() : new[] { arg }), "", topic, arg));
            }
            return list;
        }
        switch (menu)
        {
            case "ask": foreach (var t in AskMenu) Add(t); return list;
            case "favour": foreach (var t in FavourTopics) Add(t); return list;
            case "money": foreach (var t in MoneyMenu) Add(t); return list;
            case "give": foreach (var t in GiveMenu) Add(t); return list;
        }
        foreach (var t in new[] { "free", "parole", "repay", "repay_loan", "demand", "wants", "deal", "coffers", "canvass" }) Add(t);
        Sub("favour", (ch.Favour > 0
            ? Words.Of("You owe me a favour.", "I believe you owe me a favour.", "You owe me.", "There is a favour owed me, my friend.", "You owe me a favour. Time to ride.", "You're in my debt, I think.", "You owe me a favour, as you know.")
            : Words.Of("I would ask a favour.", "I wish to request a favour.", "I need a favour.", "I would ask a kindness of you.", "I need a hand.", "I've a favour to put to you.", "I would ask a favour of you.")).In(CaptainPeople), ch.Favour > 0 ? $"OWED {ch.Favour}" : ch.Favour < 0 ? "IN DEBT" : OpinionOfYou(ch) >= TrustAt ? "ON TRUST" : "FAVOUR", FavourTopics,
            "Men, a vote, horses, a word with the king.");
        Sub("ask", Words.Of("Tell me how things stand.", "Please apprise me of the situation.", "What's happening.", "Tell me, how do matters stand?", "What's on the wind?", "How's the market, so to speak?", "Tell me how matters stand.").In(CaptainPeople), "ASK", AskMenu, "The war, weak walls, and who trusts whom.");
        Sub("money", Words.Of("I came about money.", "I have a financial matter to raise.", "Money.", "Might we speak of money?", "I came about silver.", "Let's talk money.", "I come on a matter of money.").In(CaptainPeople), "WORK", MoneyMenu, "Work for crowns and a favour, or a loan.");
        foreach (var t in new[] { "peace", "defect", "court", "hand" }) Add(t);
        Sub("give", Words.Of("One more thing, before I go.", "A final matter, before I depart.", "One more thing.", "One thing more, before I take my leave.", "One thing before I mount.", "One last item before I go.", "One thing more, before I go.").In(CaptainPeople), "GIVE", GiveMenu, "A gift, or an insult.");
        return list;
    }

    /// What a reply brought: his words, and the changes as short lines (good, bad or plain).
    public sealed record Answer(bool Ok, string Line, string Result, List<(string Text, int Sign)> Changes);

    /// Say it. Everything that changed between you is listed for the screen.
    public Answer Speak(Character ch, Reply r)
    {
        float op = OpinionOfYou(ch), gold = S.Gold; int fav = ch.Favour, men = Player.Men, horses = Player.Horses, jobs = S.Contracts.Count;
        bool promised = ch.Promise != "", pledged = ch.Pledge >= 0, knew = ch.WantKnown;
        var (ok, line) = Say(ch, r.Topic, r.Arg == "" ? Array.Empty<string>() : new[] { r.Arg });
        var list = new List<(string, int)>();
        int d = (int)MathF.Round(OpinionOfYou(ch) - op);
        if (d != 0) list.Add(($"REGARD {d:+0;-0}", d));
        if (ch.Favour > fav) list.Add((ch.Favour <= 0 ? "DEBT PAID" : ch.Favour - fav > 1 ? $"{ch.Favour - fav} FAVOURS OWED YOU" : "A FAVOUR OWED YOU", 1));
        if (ch.Favour < fav) list.Add((ch.Favour < 0 ? "YOU OWE A FAVOUR" : "A FAVOUR SPENT", ch.Favour < 0 ? -1 : 0));
        if ((int)(S.Gold - gold) != 0) list.Add(($"{S.Gold - gold:+0;-0} CROWNS", S.Gold > gold ? 1 : -1));
        if (Player.Men != men) list.Add(($"{Player.Men - men:+0;-0} MEN", 1));
        if (Player.Horses != horses) list.Add(($"{Player.Horses - horses:+0;-0} HORSES", Player.Horses > horses ? 1 : 0));
        if (S.Contracts.Count > jobs) list.Add(("A NEW QUEST", 1));
        if (!promised && ch.Promise != "") list.Add(($"PROMISED: {PromiseDays} DAYS", 0));
        if (!pledged && ch.Pledge >= 0) list.Add(("A VOTE PLEDGED", 1));
        if (!knew && ch.WantKnown) list.Add(("YOU KNOW THE WANT", 1));
        if (TalkMark != null) list.Add(($"MARKED: {TalkMark.Value.What.ToUpperInvariant()}", 1));
        return new Answer(ok, line == "" ? ok ? "Very well." : "No." : line, r.Odds < 0 ? "" : ok ? "PERSUADED" : "REFUSED", list);
    }

    /// The scene a first meeting (or one after ten days) opens with, if his mood has one (Data/dialogue/parley.json, "lord").
    public DialogueRun? CourtScene(Character ch)
    {
        if (ch.Kind != "lord" || PartyOfChar(ch) is { Captive: true } || InHall(ch) == null || OpinionOfYou(ch) <= -40 || Day - ch.Asked.GetValueOrDefault("court_scene", -99) < 10) return null;
        var run = StartDialogue(ch, "lord");
        if (run != null) ch.Asked["court_scene"] = Day;
        return run;
    }
}
