using System.Text.Json.Serialization;

namespace Ironfield;

internal static partial class Lab
{
    sealed record RealmHealth(string Name, int Provinces, int Seats, double Treasury, int FieldMen, int DownLords);
    sealed record Census(int Day, double Prosperity, double Unrest, int BurntVillages, int Caravans, int Bandits,
        int Monsters, int ActiveWars, int Sieges, int LowSupplySeats, double? MarketBasket, RealmHealth[] Realms);
    sealed record Warning(int Day, string Issue, string Realm);

    // Daily observations, not an event log. A siege or war entirely between samples is not counted.
    sealed class WorldHealth
    {
        public List<Census> History { get; init; } = new();
        public List<Warning> Warnings { get; init; } = new();
        [JsonInclude] public int WarsStarted { get; private set; }
        [JsonInclude] public int WarsEnded { get; private set; }
        [JsonInclude] public int SiegesStarted { get; private set; }
        [JsonInclude] public int SiegesEnded { get; private set; }
        [JsonInclude] public int SiegeCaptures { get; private set; }
        [JsonInclude] public int SeatChanges { get; private set; }
        [JsonInclude] public int VillagesBurned { get; private set; }
        [JsonInclude] public double PeakShare { get; private set; }
        public double? SiegeCaptureRate => SiegesEnded == 0 ? null : (double)SiegeCaptures / SiegesEnded;
        public double? MeanEndedWarDays => WarsEnded == 0 ? null : warDays / WarsEnded;
        public double? MeanEndedSiegeDays => SiegesEnded == 0 ? null : siegeDays / SiegesEnded;

        readonly Dictionary<(int, int), float> wars = new();
        readonly List<(int, int)> endedWars = new();
        readonly Dictionary<int, float> sieges = new();
        readonly HashSet<(string, int)> warned = new();
        readonly int[] owners;
        readonly float[] lastRaid;
        readonly int[] provinces;
        readonly int[] seatsByFaction;
        [JsonInclude] double warDays, siegeDays;

        [JsonConstructor]
        public WorldHealth() { owners = []; lastRaid = []; provinces = []; seatsByFaction = []; }

        public WorldHealth(Campaign c)
        {
            owners = c.S.Settlements.Select(t => t.Faction).ToArray();
            lastRaid = c.S.Settlements.Select(t => t.BurntUntil).ToArray();
            provinces = new int[c.S.Factions.Count];
            seatsByFaction = new int[c.S.Factions.Count];
            Sample(c, true);
        }

        public void Sample(Campaign c, bool record)
        {
            var s = c.S;
            bool initial = History.Count == 0;
            void Warn(string issue, int f = -1)
            {
                if (warned.Add((issue, f))) Warnings.Add(new(c.Day, issue, f < 0 ? "" : s.Factions[f].Name));
            }
            for (int wi = 0; wi < s.Wars.Count; wi++)
            {
                var w = s.Wars[wi];
                if (!w.Active) continue;
                var key = (Math.Min(w.A, w.B), Math.Max(w.A, w.B));
                if (wars.TryAdd(key, w.Since) && !initial) WarsStarted++;
            }
            endedWars.Clear();
            foreach (var key in wars.Keys)
                if (!c.FactionsAtWar(key.Item1, key.Item2)) endedWars.Add(key);
            for (int wi = 0; wi < endedWars.Count; wi++)
            {
                var key = endedWars[wi];
                warDays += (s.Hours - wars[key]) / 24;
                WarsEnded++;
                wars.Remove(key);
            }
            int low = 0, burnt = 0;
            Array.Clear(seatsByFaction);
            double sumProsperity = 0, sumUnrest = 0;
            double basketSum = 0; int basketCount = 0;
            var settlements = s.Settlements;
            for (int index = 0; index < settlements.Count; index++)
            {
                var t = settlements[index];
                if (record) { sumProsperity += t.Prosperity; sumUnrest += t.Unrest; }
                if (t.Kind == SettlementKind.Village)
                {
                    if (t.BurntUntil > s.Hours) burnt++;
                    if (t.BurntUntil > lastRaid[index]) VillagesBurned++;
                    lastRaid[index] = t.BurntUntil;
                    continue;
                }
                if (t.Faction >= 0 && t.Faction < seatsByFaction.Length) seatsByFaction[t.Faction]++;
                if (t.Supplies < 5) low++;
                bool changed = t.Faction != owners[index];
                if (changed) SeatChanges++;
                owners[index] = t.Faction;
                if ((!t.Besieged || changed) && sieges.Remove(t.Id, out float since))
                {
                    SiegesEnded++;
                    if (changed) SiegeCaptures++;
                    siegeDays += (s.Hours - since) / 24;
                }
                if (t.Besieged && sieges.TryAdd(t.Id, t.SiegeSince) && !initial) SiegesStarted++;
                if (record && t.Kind == SettlementKind.Town && !c.Refuses(t))
                {
                    double quote = 0;
                    foreach (var g in Campaign.GoodsKinds) quote += c.GoodsBuyPrice(g, t);
                    basketSum += quote; basketCount++;
                }
            }
            Array.Clear(provinces);
            var provList = s.Provinces;
            for (int pi = 0; pi < provList.Count; pi++)
            {
                int pf = provList[pi].Faction;
                if ((uint)pf < (uint)provinces.Length) provinces[pf]++;
            }
            double invProvs = 1.0 / provList.Count;
            for (int f = 0; f < provinces.Length; f++)
            {
                double share = provinces[f] * invProvs;
                PeakShare = Math.Max(PeakShare, share);
                if (share > 0.4) Warn("territory above 40%", f);
                if (seatsByFaction[f] == 0) Warn("realm fallen", f);
                else if (s.Factions[f].Treasury <= 0) Warn("empty treasury", f);
            }
            if (c.Day > 120 && SeatChanges == 0) Warn("no seat changed in 120 days");
            if (!record) return;
            int caravans = 0, bandits = 0, monsters = 0;
            int[] down = new int[provinces.Length], men = new int[provinces.Length];
            var parties = s.Parties;
            for (int pi = 0; pi < parties.Count; pi++)
            {
                var party = parties[pi];
                if (party.Kind == PartyKind.Lord && (uint)party.Faction < (uint)provinces.Length)
                {
                    if (party.Down) down[party.Faction]++; else men[party.Faction] += party.Men;
                }
                if (party.Down) continue;
                if (party.Kind == PartyKind.Caravan) caravans++;
                else if (party.Kind == PartyKind.Bandit) bandits++;
                else if (party.Kind == PartyKind.Monster) monsters++;
            }
            if (caravans == 0 && c.Day > 7) Warn("no active caravans");
            var realms = new RealmHealth[s.Factions.Count];
            for (int f = 0; f < s.Factions.Count; f++)
                realms[f] = new RealmHealth(s.Factions[f].Name, f < provinces.Length ? provinces[f] : 0,
                    f < seatsByFaction.Length ? seatsByFaction[f] : 0, s.Factions[f].Treasury,
                    f < men.Length ? men[f] : 0, f < down.Length ? down[f] : 0);
            // Quotes only: opening or refreshing market stock would mutate the passive simulation.
            double? basket = basketCount == 0 ? null : basketSum / basketCount;
            if (low > 0) Warn("seat below five days of supplies");
            History.Add(new(c.Day, sumProsperity / settlements.Count, sumUnrest / settlements.Count,
                burnt, caravans, bandits, monsters, wars.Count, sieges.Count, low, basket, realms));
        }
    }
}
