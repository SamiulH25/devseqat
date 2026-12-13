if (args.Contains("--bake-sprites"))
{
    Ironfield.SpriteBake.Run(args.SkipWhile(a => a != "--bake-sprites").Skip(1).ToArray());
    return;
}
if (args.Contains("--cursors"))
{
    Ironfield.Cursors.Dump(args.SkipWhile(a => a != "--cursors").Skip(1).FirstOrDefault() ?? "cursors.png");
    return;
}
if (args.Contains("--scenes"))
{
    var rest = args.SkipWhile(a => a != "--scenes").Skip(1).ToArray();
    Ironfield.EventArtDump.Run(rest.FirstOrDefault() ?? "scenes.png", rest.ElementAtOrDefault(1) ?? "", rest.ElementAtOrDefault(2) ?? "");
    return;
}
if (args.Contains("--banners"))
{
    Ironfield.BannerDump.Run(args.SkipWhile(a => a != "--banners").Skip(1).FirstOrDefault() ?? "banners.png");
    return;
}
if (args.Contains("--sprites"))
{
    var rest = args.SkipWhile(a => a != "--sprites").Skip(1).ToArray();
    Ironfield.SpriteDump.Run(rest.FirstOrDefault() ?? "sprites.png", rest.Skip(1).ToArray());
    return;
}
if (args.Contains("--export-world"))
{
    var rest = args.SkipWhile(a => a != "--export-world").Skip(1).ToArray();
    Ironfield.WorldExport.Run(rest.FirstOrDefault() ?? "world.json", rest.Length > 1 && int.TryParse(rest[1], out int ws) ? ws : 7);
    return;
}
if (args.Contains("--portraits"))
{
    var rest = args.SkipWhile(a => a != "--portraits").Skip(1).ToArray();
    Ironfield.SpriteDump.Portraits(rest.FirstOrDefault() ?? "portraits.png", rest.Length > 1 && int.TryParse(rest[1], out int ps) ? ps : 7);
    return;
}
if (args.Contains("--sounds"))
{
    var rest = args.SkipWhile(a => a != "--sounds").Skip(1).ToArray();
    Ironfield.SoundDump.Run(rest.FirstOrDefault() ?? "sounds", rest.ElementAtOrDefault(1));
    return;
}
if (args.Contains("--play"))
{
    Ironfield.Playtest.Run(args.SkipWhile(a => a != "--play").Skip(1).ToArray()); // the agent playtest harness (docs/PLAYTEST_HARNESS.md)
    return;
}
if (args.Contains("--tester-saves"))
{
    Ironfield.TesterSaves.Run(args.SkipWhile(a => a != "--tester-saves").Skip(1).FirstOrDefault());
    return;
}
if (args.Contains("--write-controls"))
{
    Ironfield.Controls.WriteDefaults(Ironfield.Controls.FileName);
    Console.WriteLine("wrote " + Ironfield.Controls.FileName);
    return;
}
if (args.Contains("--troop-balance"))
{
    var rest = args.SkipWhile(a => a != "--troop-balance").Skip(1).ToArray();
    string scope = rest.Length > 0 ? rest[0] : "nobles";
    int seeds = rest.Length > 1 && int.TryParse(rest[1], out int s) ? s : 2;
    Ironfield.BalanceReport.TroopBalance(scope, seeds);
    return;
}
if (args.Contains("--lab"))
{
    Environment.ExitCode = Ironfield.Lab.Run(args[(Array.IndexOf(args, "--lab") + 1)..]);
    return;
}
if (args.Contains("--balance"))
{
    int n = args.SkipWhile(a => a != "--balance").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.BalanceReport.Run(n > 0 ? n : 4);
    return;
}
if (args.Contains("--pacing"))
{
    int n = args.SkipWhile(a => a != "--pacing").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.BalanceReport.Pacing(n > 0 ? n : 4);
    return;
}
if (args.Contains("--realms"))
{
    int n = args.SkipWhile(a => a != "--realms").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.BalanceReport.Realms(n > 0 ? n : 8);
    return;
}
if (args.Contains("--events"))
{
    int n = args.SkipWhile(a => a != "--events").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.BalanceReport.EventReport(n > 0 ? n : 4);
    return;
}
if (args.Contains("--arcana"))
{
    int n = args.SkipWhile(a => a != "--arcana").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.BalanceReport.Arcana(n > 0 ? n : 4);
    return;
}
if (args.Contains("--agree"))
{
    var nums = args.SkipWhile(a => a != "--agree").Skip(1).Select(a => float.TryParse(a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : -1).TakeWhile(v => v >= 0).ToList();
    Ironfield.BalanceReport.Agree(nums.Count > 0 ? (int)nums[0] : 4, nums.Count > 1 ? nums[1] : 0.5f);
    return;
}
if (args.Contains("--kit"))
{
    Ironfield.BalanceReport.Kit();
    return;
}
if (args.Contains("--tiers"))
{
    var rest = args.SkipWhile(a => a != "--tiers").Skip(1).ToList();
    int n = rest.Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault(v => v > 0);
    Ironfield.BalanceReport.Tiers(n > 0 ? n : 3, rest.FirstOrDefault(a => !int.TryParse(a, out _)) ?? "");
    return;
}
if (args.Contains("--fields"))
{
    var rest = args.SkipWhile(a => a != "--fields").Skip(1).ToArray();
    int n = rest.Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault(v => v > 0);
    Ironfield.FieldDump.Run(rest.Length > 0 ? rest[0] : "fields", rest.Skip(1).FirstOrDefault(a => !int.TryParse(a, out _)), n > 0 ? n : 8);
    return;
}
if (args.Contains("--grounds"))
{
    int n = args.SkipWhile(a => a != "--grounds").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.BalanceReport.Grounds(n > 0 ? n : 8);
    return;
}
if (args.Contains("--bench-3d"))
{
    int n = args.SkipWhile(a => a != "--bench-3d").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.Puppet3D.Bench(n > 0 ? n : 1500);
    return;
}
if (args.Contains("--campaign-bench"))
{
    int n = args.SkipWhile(a => a != "--campaign-bench").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.Bench.Campaign(n > 0 ? n : 30);
    return;
}
if (args.Contains("--relief"))
{
    var rest = args.SkipWhile(a => a != "--relief").Skip(1).ToArray();
    int Num(int i, int def) => rest.Length > i && int.TryParse(rest[i], out var v) ? v : def;
    Ironfield.ReliefDump.Run(rest.Length > 0 ? rest[0] : "relief.png", Num(1, Ironfield.WorldMap.CurrentLayout), Num(2, 1600));
    return;
}
if (args.Contains("--world-bench"))
{
    int n = args.SkipWhile(a => a != "--world-bench").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.Bench.World(n > 0 ? n : 11);
    return;
}
if (args.Contains("--bench"))
{
    int n = args.SkipWhile(a => a != "--bench").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.Bench.Run(n > 0 ? n : 750);
    return;
}
if (args.Contains("--bench-contact"))
{
    int n = args.SkipWhile(a => a != "--bench-contact").Skip(1).Select(a => int.TryParse(a, out var v) ? v : 0).FirstOrDefault();
    Ironfield.Bench.Contact(n > 0 ? n : 1500);
    return;
}
if (args.Contains("--trace"))
{
    var a = args.SkipWhile(x => x != "--trace").Skip(1).ToArray();
    int Num(int i, int d) => a.Length > i && int.TryParse(a[i], out var v) ? v : d;
    Ironfield.BattleTrace.Run(a.Length > 0 ? a[0] : "trace", Num(1, 21), Num(2, 260), Num(3, 120), a.Length > 4 && Enum.TryParse<Ironfield.FieldLayout>(a[4], out var f) ? f : Ironfield.FieldLayout.Open);
    return;
}
if (args.Contains("--sim"))
{
    Ironfield.CrashLog.Install();
    using var sim = new Ironfield.SimView(args.SkipWhile(x => x != "--sim").Skip(1).ToArray());
    sim.Run();
    return;
}
if (args.Contains("--replay"))
{
    Ironfield.Replay.Run(args.SkipWhile(a => a != "--replay").Skip(1).FirstOrDefault() ?? Path.Combine(Ironfield.Replay.Folder, "last-battle.json"));
    return;
}
if (args.Contains("--selftest-shard") || args.Contains("--selftest")) Ironfield.Campaign.TestLayout = Ironfield.WorldMap.DesignLayout;
if (args.Contains("--selftest-shard"))
{
    Ironfield.SelfTest.RunShard(args.SkipWhile(a => a != "--selftest-shard").Skip(1).First()); // one core's share of --selftest
    return;
}
if (args.Contains("--selftest"))
{
    // --selftest Name runs one test by its method name (for debugging); no name runs them all, spread over the cores.
    var only = args.SkipWhile(a => a != "--selftest").Skip(1).FirstOrDefault();
    if (only != null) Ironfield.SelfTest.RunOne(only); else Ironfield.SelfTest.RunParallel();
    return;
}

Ironfield.CrashLog.Install();
// --village [birth]: straight into the raid on your home village with a ready-made captain (docs/SETPIECES.md).
if (args.Contains("--village"))
    Ironfield.ScreenHost.SetPieceAsked = ("village", args.SkipWhile(a => a != "--village").Skip(1).FirstOrDefault() ?? "yeoman");
Ironfield.Clip.SizeWindow();
using var game = new Ironfield.ScreenHost();
game.Run();
