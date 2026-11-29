namespace SpellBrigadeElements;

using BepInEx.Configuration;
using SpellBrigadeElements.Core;

/// <summary>BepInEx/config/com.stefanws0.spellbrigadeelements.cfg</summary>
internal static class ModConfig
{
    public static ConfigEntry<bool> EarthEnabled = null!;
    public static ConfigEntry<bool> AlwaysUnlocked = null!;
    public static ConfigEntry<bool> OfferInShop = null!;
    public static ConfigEntry<string> StandInElement = null!;

    public static ConfigEntry<float> CrackDelay = null!;
    public static ConfigEntry<float> BurstRadius = null!;
    public static ConfigEntry<float> BurstDamage = null!;
    public static ConfigEntry<float> SecondBurstDelay = null!;
    public static ConfigEntry<float> SecondBurstDamage = null!;
    public static ConfigEntry<float> PerEnemyCooldown = null!;
    public static ConfigEntry<int> MaxPendingCracks = null!;

    public static ConfigEntry<float> ArmorPerStack = null!;
    public static ConfigEntry<float> StackSeconds = null!;
    public static ConfigEntry<int> MaxStacks = null!;
    public static ConfigEntry<int> MaxStacksDouble = null!;

    public static ConfigEntry<bool> AnimatedArt = null!;
    public static ConfigEntry<bool> UnityEffects = null!;
    public static ConfigEntry<bool> GameArt = null!;
    public static ConfigEntry<bool> LiveDust = null!;
    public static ConfigEntry<bool> CrackSpikes = null!;
    public static ConfigEntry<bool> Boulders = null!;
    public static ConfigEntry<bool> TestHotkeys = null!;
    public static ConfigEntry<bool> DumpSprites = null!;
    public static ConfigEntry<bool> SelfTest = null!;
    public static ConfigEntry<bool> VerboseLog = null!;

    public static void Init(ConfigFile cfg)
    {
        EarthEnabled = cfg.Bind("General", "Earth", true, "Add the Earth element (Aftershock + Stoneskin).");
        AlwaysUnlocked = cfg.Bind("General", "AlwaysUnlocked", true,
            "Earth can be offered without its unlock challenge. Phase 1 has no challenge yet, so leave this on for testing.");
        OfferInShop = cfg.Bind("General", "OfferInShop", true,
            "Offer Earth in the infusion shop next to the game's own elements (only on spells with no element or with Earth).");
        StandInElement = cfg.Bind("Placeholder", "StandInElement", "Fire",
            "Phase 1 has no Earth art yet. Damage numbers, icons and shop card colours borrow this game element's look " +
            "(Fire, Lightning, Acid, Ice or Dark).");

        CrackDelay = cfg.Bind("Earth", "CrackDelay", 1.0f,
            new ConfigDescription("Seconds from an Earth hit to its crack's burst.", new AcceptableValueRange<float>(0.1f, 5f)));
        BurstRadius = cfg.Bind("Earth", "BurstRadius", 2.0f,
            new ConfigDescription("Burst radius in world units.", new AcceptableValueRange<float>(0.5f, 10f)));
        BurstDamage = cfg.Bind("Earth", "BurstDamage", 0.6f,
            new ConfigDescription("Burst damage as a share of the hit that made the crack (0.6 = 60%).", new AcceptableValueRange<float>(0f, 5f)));
        SecondBurstDelay = cfg.Bind("Earth", "SecondBurstDelay", 0.5f,
            new ConfigDescription("Earth + Earth: seconds between the first and second burst.", new AcceptableValueRange<float>(0.1f, 3f)));
        SecondBurstDamage = cfg.Bind("Earth", "SecondBurstDamage", 0.75f,
            new ConfigDescription("Earth + Earth: second burst damage as a share of the first.", new AcceptableValueRange<float>(0f, 3f)));
        PerEnemyCooldown = cfg.Bind("Earth", "PerEnemyCooldown", 0.5f,
            new ConfigDescription("One new crack per enemy per this many seconds.", new AcceptableValueRange<float>(0f, 5f)));
        MaxPendingCracks = cfg.Bind("Earth", "MaxPendingCracks", 40,
            new ConfigDescription("Most cracks waiting to burst at once.", new AcceptableValueRange<int>(1, 200)));

        ArmorPerStack = cfg.Bind("Stoneskin", "ArmorPerStack", 2f,
            new ConfigDescription("Armor per Stoneskin stack.", new AcceptableValueRange<float>(0f, 50f)));
        StackSeconds = cfg.Bind("Stoneskin", "StackSeconds", 4f,
            new ConfigDescription("How long one stack lasts.", new AcceptableValueRange<float>(0.5f, 30f)));
        MaxStacks = cfg.Bind("Stoneskin", "MaxStacks", 5,
            new ConfigDescription("Stack cap with Earth.", new AcceptableValueRange<int>(0, 50)));
        MaxStacksDouble = cfg.Bind("Stoneskin", "MaxStacksDouble", 8,
            new ConfigDescription("Stack cap with Earth + Earth.", new AcceptableValueRange<int>(0, 50)));

        GameArt = cfg.Bind("Visuals", "GameArt", true, "Dress the Earth effects in the game's own crack, smoke and rock art (found at runtime).");
        UnityEffects = cfg.Bind("Visuals", "UnityEffects", true, "Use the Unity-built particle effects for the crack and burst when this build has them.");
        AnimatedArt = cfg.Bind("Visuals", "AnimatedArt", true, "Use the rendered crack and burst animations. Off = the simple flat decals.");
        CrackSpikes = cfg.Bind("Visuals", "CrackSpikes", true, "Rocks punch up at the ends of each Earth crack as it spreads (instead of spikes in the burst).");
        Boulders = cfg.Bind("Visuals", "Boulders", true, "2-4 boulders heave up inside the cracked area at each burst.");
        LiveDust = cfg.Bind("Visuals", "LiveDust", true, "Sand puffs and pebbles fly out of each burst.");
        SelfTest = cfg.Bind("Debug", "SelfTest", true, "10 s after start, load the Earth effects, spawn a crack and burst out of sight and log whether everything loaded.");
        DumpSprites = cfg.Bind("Debug", "DumpSprites", true, "Write the brown Earth sprite copies (and their Fire sources) as PNGs to BepInEx/SpellBrigadeElements-debug.");
        TestHotkeys = cfg.Bind("Debug", "TestHotkeys", true,
            "Ctrl+E infuses one of your spells with Earth (solo or host, in a mission). Ctrl+Shift+E logs the game's element table.");
        VerboseLog = cfg.Bind("Debug", "VerboseLog", true, "Log the first few cracks, bursts and armor changes.");
    }

    public static EarthTuning Tuning() => new()
    {
        CrackDelay = CrackDelay.Value,
        BurstRadius = BurstRadius.Value,
        BurstDamageFactor = BurstDamage.Value,
        SecondBurstDelay = SecondBurstDelay.Value,
        SecondBurstFactor = SecondBurstDamage.Value,
        PerEnemyCooldown = PerEnemyCooldown.Value,
        MaxPendingCracks = MaxPendingCracks.Value,
        ArmorPerStack = ArmorPerStack.Value,
        StackSeconds = StackSeconds.Value,
        MaxStacks = MaxStacks.Value,
        MaxStacksDouble = MaxStacksDouble.Value,
    };
}
