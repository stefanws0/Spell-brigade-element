namespace SpellBrigadeElements;

using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using SpellBrigadeElements.Game;

/// <summary>BepInEx entry point: config, logging and the per-frame runner. Patches are installed on the first frame.</summary>
[BepInPlugin(Guid, Name, Version)]
[BepInDependency("com.stefanws0.spellbrigadetestkit", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    public const string Guid = "com.stefanws0.spellbrigadeelements";
    public const string Name = "SpellBrigadeElements";
    public const string Version = "0.6.14";

    public static Harmony Harmony { get; private set; } = null!;

    public override void Load()
    {
        ModLog.Init(Log);
        Harmony = new Harmony(Guid);
        ModLog.Step("Load: config");
        ModConfig.Init(Config);
        ModLog.Step("Load: registering ElementsRunner");
        AddComponent<ElementsRunner>();
        KitSelfTest.Register();
        ModLog.Step("Load: done");
        ModLog.Info($"{Name} {Version} loaded. Earth: {(ModConfig.EarthEnabled.Value ? "on" : "off")}, Air: {(ModConfig.AirEnabled.Value ? "on" : "off")}, " +
                    $"always unlocked: {(ModConfig.AlwaysUnlocked.Value ? "yes" : "no")}.");
    }
}
