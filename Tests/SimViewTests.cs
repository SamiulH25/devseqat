namespace Ironfield;

/// Headless tests for `--sim` CLI parsing, scenario construction, and live cycling (`SimConfig` in `SimView.cs`).
public static partial class SelfTest
{
    static void SimViewConfigWorks()
    {
        // 1. Default config builds a full AutoPlayer WINGS battle with both sides deployed and AI divisions active.
        var def = SimConfig.Parse(Array.Empty<string>());
        Check(def.Preset == "WINGS" && def.Seed == 7, "default --sim uses WINGS preset seed 7");
        var (bDef, qDef) = def.BuildBattle();
        Check(bDef.Options.AutoPlayer && bDef.Options.PlayerWounded && bDef.Options.Leaderless,
            "--sim enables full AI-vs-AI AutoPlayer mode");
        Check(bDef.Units.Count(u => u.Team == 0 && u.Active) > 20 && bDef.Units.Count(u => u.Team == 1 && u.Active) > 20,
            "default --sim spawns both armies");
        for (int i = 0; i < 60; i++) bDef.Update(1f / 60f);
        Check(bDef.Time > 0.9f, "default --sim advances cleanly");

        // 2. Preset + seed + layout + faction + mode overrides parse accurately.
        var custom = SimConfig.Parse(new[] { "CAVALRY", "--seed", "19", "--layout", "Ridge", "--f0", "bandits", "--f1", "monsters", "--men", "60v40", "--mode", "behavior", "--norout" });
        Check(custom.Preset == "CAVALRY" && custom.Seed == 19 && custom.LayoutOverride == FieldLayout.Ridge, "preset/seed/layout parsed");
        Check(custom.Faction0 == -1 && custom.Faction1 == -2, "bandits/monsters factions parsed");
        Check(custom.Men0 == 60 && custom.Men1 == 40 && custom.NoRout && custom.InitialMode == SimColorMode.Behavior, "men/norout/mode parsed");
        var (bCust, qCust) = custom.BuildBattle();
        Check(bCust.Terrain.Layout == FieldLayout.Ridge, "layout override applied to battle terrain");
        Check(qCust.NoRout && qCust.Player.Faction == -1 && qCust.Enemy.Faction == -2, "quick config reflects overrides");

        // 3. Arena spec ("80v80" or custom troop lists) builds cleanly.
        var arena = SimConfig.Parse(new[] { "40xbrevon_lancers:80xbrevon_fyrd:seed=12:norout" });
        Check(arena.CustomSpec != null, "arena troop spec captured");
        var (bArena, _) = arena.BuildBattle();
        Check(bArena.Units.Count(u => u.Team == 0 && u.Active) >= 35 && bArena.Units.Count(u => u.Team == 1 && u.Active) >= 70,
            "custom troop list spawns requested forces");

        // 4. Live UI cycling wraps presets, layouts, and factions without error.
        int startPresetCount = SimConfig.PresetNames.Length;
        def.CyclePreset(1);
        Check(def.Preset == SimConfig.PresetNames[1], "preset cycles forward");
        def.CyclePreset(-1);
        Check(def.Preset == SimConfig.PresetNames[0], "preset cycles backward");
        def.CycleLayout(1);
        Check(def.LayoutOverride != null, "layout cycles off null");
        int nextF = def.CycleFaction(0, qDef.Player.Faction, 1);
        Check(def.Faction0 == nextF, "faction cycling updates team faction");
        Check(startPresetCount >= 8, "rich set of presets exposed");
    }
}
