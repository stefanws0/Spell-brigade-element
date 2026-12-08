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

    public static ConfigEntry<bool> AirEnabled = null!;
    public static ConfigEntry<bool> Combos = null!;
    public static ConfigEntry<string> AirStandInElement = null!;
    public static ConfigEntry<float> AirLiftSeconds = null!;
    public static ConfigEntry<float> AirLiftHeight = null!;
    public static ConfigEntry<float> AirDamageTakenBonus = null!;
    public static ConfigEntry<float> AirThudRadius = null!;
    public static ConfigEntry<float> AirThudDamage = null!;
    public static ConfigEntry<float> AirRelandImmunity = null!;
    public static ConfigEntry<float> AirJuggleExtraSeconds = null!;
    public static ConfigEntry<int> AirJugglesForSlam = null!;
    public static ConfigEntry<float> AirSlamRadius = null!;
    public static ConfigEntry<float> AirSlamDamage = null!;
    public static ConfigEntry<int> AirMaxAirborne = null!;
    public static ConfigEntry<float> AirLandingHitCooldown = null!;
    public static ConfigEntry<int> AirThudMaxTargets = null!;
    public static ConfigEntry<int> AirSlamMaxTargets = null!;
    public static ConfigEntry<float> AirThermalHeight = null!;
    public static ConfigEntry<float> AirRodStrikeDamage = null!;
    public static ConfigEntry<float> AirAcidRainSeconds = null!;
    public static ConfigEntry<float> AirHailThudFactor = null!;
    public static ConfigEntry<float> AirDropZoneThudFactor = null!;
    public static ConfigEntry<bool> AirSwirl = null!;
    public static ConfigEntry<bool> AirGameTornado = null!;
    public static ConfigEntry<float> AirTornadoScale = null!;

    public static ConfigEntry<float> CrackDelay = null!;
    public static ConfigEntry<float> BurstRadius = null!;
    public static ConfigEntry<float> BurstDamage = null!;
    public static ConfigEntry<float> SecondBurstDelay = null!;
    public static ConfigEntry<float> SecondBurstDamage = null!;
    public static ConfigEntry<float> PerEnemyCooldown = null!;
    public static ConfigEntry<float> BurstShield = null!;
    public static ConfigEntry<float> BurstHitCooldown = null!;
    public static ConfigEntry<int> MaxPendingCracks = null!;
    public static ConfigEntry<int> BurstMaxTargets = null!;
    public static ConfigEntry<int> BalanceVersion = null!;

    public static ConfigEntry<float> ShieldPerBurst = null!;
    public static ConfigEntry<float> MaxShield = null!;
    public static ConfigEntry<float> MaxShieldDouble = null!;
    public static ConfigEntry<float> ShieldHoldSeconds = null!;
    public static ConfigEntry<float> ShieldFadeSeconds = null!;
    public static ConfigEntry<bool> ShieldBar = null!;

    public static ConfigEntry<bool> AnimatedArt = null!;
    public static ConfigEntry<bool> UnityEffects = null!;
    public static ConfigEntry<bool> GameArt = null!;
    public static ConfigEntry<bool> LiveDust = null!;
    public static ConfigEntry<bool> CrackSpikes = null!;
    public static ConfigEntry<bool> Boulders = null!;
    public static ConfigEntry<bool> SpellLook = null!;
    public static ConfigEntry<bool> Sounds = null!;
    public static ConfigEntry<float> SoundVolume = null!;
    public static ConfigEntry<float> ScreenShake = null!;
    public static ConfigEntry<string> SoundCrack = null!;
    public static ConfigEntry<string> SoundBurst = null!;
    public static ConfigEntry<string> SoundLift = null!;
    public static ConfigEntry<string> SoundLand = null!;
    public static ConfigEntry<string> SoundSlam = null!;
    public static ConfigEntry<string> SoundShieldHit = null!;
    public static ConfigEntry<string> SoundShieldBreak = null!;
    public static ConfigEntry<bool> DumpSoundEvents = null!;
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

        AirEnabled = cfg.Bind("General", "Air", true, "Add the Air element (Updraft: hits throw enemies into the air).");
        Combos = cfg.Bind("General", "Combos", true,
            "Earth and Air combine with the game's elements (Earth + Fire = Magma, Air + Ice = Hailstone, ...) and with each other. " +
            "Off: an Earth or Air spell takes only more of the same, as before 0.6.0.");
        AirStandInElement = cfg.Bind("Placeholder", "AirStandInElement", "Lightning",
            "Air has no art yet. Its damage numbers, icons and shop card borrow this game element's look " +
            "(Fire, Lightning, Acid, Ice or Dark). Its UI colour is sage green either way.");
        AirLiftSeconds = cfg.Bind("Air", "LiftSeconds", 0.8f,
            new ConfigDescription("Seconds an Air hit keeps an enemy in the air.", new AcceptableValueRange<float>(0.1f, 5f)));
        AirLiftHeight = cfg.Bind("Air", "LiftHeight", 1.6f,
            new ConfigDescription("Peak height of a lift in world units.", new AcceptableValueRange<float>(0.1f, 10f)));
        AirDamageTakenBonus = cfg.Bind("Air", "DamageTakenBonus", 0.2f,
            new ConfigDescription("Extra damage airborne enemies take (0.2 = +20%). Bosses get it for the lift time instead of lifting.",
                new AcceptableValueRange<float>(0f, 3f)));
        AirThudRadius = cfg.Bind("Air", "ThudRadius", 1.8f,
            new ConfigDescription("Radius of the landing thud in world units.", new AcceptableValueRange<float>(0f, 10f)));
        AirThudDamage = cfg.Bind("Air", "ThudDamage", 0.35f,
            new ConfigDescription("Landing thud damage as a share of the hit that lifted the enemy.", new AcceptableValueRange<float>(0f, 5f)));
        AirRelandImmunity = cfg.Bind("Air", "LiftCooldown", 2f,
            new ConfigDescription("After landing, an enemy can't be lifted again for this many seconds (replaces RelandImmunity, which was 0.6).",
                new AcceptableValueRange<float>(0f, 10f)));
        AirJuggleExtraSeconds = cfg.Bind("Air", "JuggleExtraSeconds", 0.45f,
            new ConfigDescription("Air + Air: seconds each juggle adds to the airtime.", new AcceptableValueRange<float>(0f, 3f)));
        AirJugglesForSlam = cfg.Bind("Air", "JugglesForSlam", 3,
            new ConfigDescription("Air + Air: the hit in the air (counting the lift) that slams the enemy down.", new AcceptableValueRange<int>(2, 10)));
        AirSlamRadius = cfg.Bind("Air", "SlamRadius", 3.2f,
            new ConfigDescription("Air + Air: slam radius in world units.", new AcceptableValueRange<float>(0f, 10f)));
        AirSlamDamage = cfg.Bind("Air", "SlamDamage", 1.5f,
            new ConfigDescription("Air + Air: slam damage as a share of the hit that triggered it.", new AcceptableValueRange<float>(0f, 10f)));
        AirMaxAirborne = cfg.Bind("Air", "MaxAirborne", 60,
            new ConfigDescription("Most enemies in the air at once.", new AcceptableValueRange<int>(1, 300)));
        AirLandingHitCooldown = cfg.Bind("Air", "LandingHitCooldown", 0.5f,
            new ConfigDescription("An enemy takes at most one landing thud or slam per this many seconds, however many landings overlap it (0 = off).",
                new AcceptableValueRange<float>(0f, 5f)));
        AirThudMaxTargets = cfg.Bind("Air", "ThudMaxTargets", 6,
            new ConfigDescription("A landing thud hits at most this many enemies, nearest first (0 = no limit).", new AcceptableValueRange<int>(0, 100)));
        AirSlamMaxTargets = cfg.Bind("Air", "SlamMaxTargets", 8,
            new ConfigDescription("An Air + Air slam hits at most this many enemies, nearest first (0 = no limit).", new AcceptableValueRange<int>(0, 100)));
        AirThermalHeight = cfg.Bind("Air pairs", "ThermalHeight", 2f,
            new ConfigDescription("Thermal (Air + Fire): burning enemies fly this many times as high, and their landing spreads burn.",
                new AcceptableValueRange<float>(1f, 4f)));
        AirRodStrikeDamage = cfg.Bind("Air pairs", "LightningRodStrike", 0.6f,
            new ConfigDescription("Lightning Rod (Air + Lightning): hitting an enemy that's already in the air strikes it again with the game's lightning double strike, at this share of the hit (0 = off).",
                new AcceptableValueRange<float>(0f, 3f)));
        AirAcidRainSeconds = cfg.Bind("Air pairs", "AcidRainSeconds", 3f,
            new ConfigDescription("Acid Rain (Air + Acid): seconds the acid puddle stays where a lifted enemy lands (0 = none).",
                new AcceptableValueRange<float>(0f, 10f)));
        AirHailThudFactor = cfg.Bind("Air pairs", "HailstoneLanding", 1.5f,
            new ConfigDescription("Hailstone (Air + Ice): chilled enemies freeze mid-air a little longer and land this many times as hard, chilling around them.",
                new AcceptableValueRange<float>(1f, 5f)));
        AirDropZoneThudFactor = cfg.Bind("Air pairs", "DropZoneLanding", 2f,
            new ConfigDescription("Drop Zone (Air + Dark): corrupted enemies land this many times as hard on their old allies (corrupted enemies are never hit).",
                new AcceptableValueRange<float>(1f, 5f)));

        AirSwirl = cfg.Bind("Visuals", "AirWhirlwind", true, "A small whirlwind spins under every enemy Air lifts.");
        AirGameTornado = cfg.Bind("Visuals", "AirGameTornado", true,
            "The whirlwind is a small copy of the game's own map tornado (falls back to a drawn one if the game's isn't loaded).");
        AirTornadoScale = cfg.Bind("Visuals", "AirTornadoScale", 1f,
            new ConfigDescription("Size of the game-tornado whirlwind (1 = reaches the enemy at the top of the lift).", new AcceptableValueRange<float>(0.2f, 4f)));

        CrackDelay = cfg.Bind("Earth", "CrackDelay", 1.0f,
            new ConfigDescription("Seconds from an Earth hit to its crack's burst.", new AcceptableValueRange<float>(0.1f, 5f)));
        BurstRadius = cfg.Bind("Earth", "BurstRadius", 2.0f,
            new ConfigDescription("Burst radius in world units.", new AcceptableValueRange<float>(0.5f, 10f)));
        BurstDamage = cfg.Bind("Earth", "BurstDamage", 0.3f,
            new ConfigDescription("Burst damage as a share of the hit that made the crack (0.3 = 30%).", new AcceptableValueRange<float>(0f, 5f)));
        SecondBurstDelay = cfg.Bind("Earth", "SecondBurstDelay", 0.5f,
            new ConfigDescription("Earth + Earth: seconds between the first and second burst.", new AcceptableValueRange<float>(0.1f, 3f)));
        SecondBurstDamage = cfg.Bind("Earth", "SecondBurstDamage", 0.6f,
            new ConfigDescription("Earth + Earth: second burst damage as a share of the first.", new AcceptableValueRange<float>(0f, 3f)));
        PerEnemyCooldown = cfg.Bind("Earth", "PerEnemyCooldown", 0.5f,
            new ConfigDescription("One new crack per enemy per this many seconds.", new AcceptableValueRange<float>(0f, 5f)));
        BurstShield = cfg.Bind("Earth", "BurstShield", 1.5f,
            "Seconds an enemy hit by a burst can't get a new crack. Stops one Earth hit from snowballing into bursts everywhere.");
        BurstHitCooldown = cfg.Bind("Earth", "BurstHitCooldown", 0.45f,
            "An enemy takes at most one Earth burst per this many seconds, however many cracks overlap it (0 = no cap).");
        MaxPendingCracks = cfg.Bind("Earth", "MaxPendingCracks", 40,
            new ConfigDescription("Most cracks waiting to burst at once.", new AcceptableValueRange<int>(1, 200)));
        BurstMaxTargets = cfg.Bind("Earth", "BurstMaxTargets", 4,
            new ConfigDescription("A burst hits at most this many enemies, nearest first (0 = no limit).", new AcceptableValueRange<int>(0, 100)));
        BalanceVersion = cfg.Bind("Debug", "BalanceVersion", 0,
            "Internal: which balance migration ran on this file. Don't edit.");
        MigrateBalance();

        // 0.6.43: Stoneskin is a shield now (Stefan, 2 Dec). The old armor keys ([Stoneskin]) are no longer read.
        ShieldPerBurst = cfg.Bind("Stoneskin shield", "ShieldPerBurst", 40f,
            new ConfigDescription("Shield HP each Earth burst that hits something adds. The shield takes damage before your HP.",
                new AcceptableValueRange<float>(0f, 1000f)));
        MaxShield = cfg.Bind("Stoneskin shield", "MaxShield", 200f,
            new ConfigDescription("Most shield HP with Earth.", new AcceptableValueRange<float>(0f, 5000f)));
        MaxShieldDouble = cfg.Bind("Stoneskin shield", "MaxShieldDouble", 320f,
            new ConfigDescription("Most shield HP with Earth + Earth.", new AcceptableValueRange<float>(0f, 5000f)));
        ShieldHoldSeconds = cfg.Bind("Stoneskin shield", "HoldSeconds", 5f,
            new ConfigDescription("Seconds the shield holds after the last burst that added to it.", new AcceptableValueRange<float>(0.5f, 60f)));
        ShieldFadeSeconds = cfg.Bind("Stoneskin shield", "FadeSeconds", 1.5f,
            new ConfigDescription("Seconds the shield then takes to crumble away.", new AcceptableValueRange<float>(0f, 30f)));
        ShieldBar = cfg.Bind("Visuals", "StoneskinBar", true, "Show the Stoneskin shield as a brown bar to the right of your health bar.");

        GameArt = cfg.Bind("Visuals", "GameArt", true, "Dress the Earth effects in the game's own crack, smoke and rock art (found at runtime).");
        UnityEffects = cfg.Bind("Visuals", "UnityEffects", true, "Use the Unity-built particle effects for the crack and burst when this build has them.");
        AnimatedArt = cfg.Bind("Visuals", "AnimatedArt", true, "Use the rendered crack and burst animations. Off = the simple flat decals.");
        CrackSpikes = cfg.Bind("Visuals", "CrackSpikes", true, "Rocks punch up at the ends of each Earth crack as it spreads (instead of spikes in the burst).");
        Boulders = cfg.Bind("Visuals", "Boulders", true, "2-4 boulders heave up inside the cracked area at each burst.");
        SpellLook = cfg.Bind("Visuals", "SpellLook", true, "Earth-infused spells get their own brown look (a recoloured copy of the plain spell).");
        LiveDust = cfg.Bind("Visuals", "LiveDust", true, "Sand puffs and pebbles fly out of each burst.");
        const string how = " One of the game's own sounds: words from its event name, or a full event:/ path. Empty = silent.";
        Sounds = cfg.Bind("Sound", "Enabled", true, "Earth and Air effects make sound (borrowed from the game's own sounds).");
        ScreenShake = cfg.Bind("Feel", "ScreenShake", 1f,
            new ConfigDescription("Strength of the short camera shake on an Air slam (0 = off; the game's own screen-shake setting also applies).", new AcceptableValueRange<float>(0f, 3f)));
        SoundVolume = cfg.Bind("Sound", "Volume", 0.7f,
            new ConfigDescription("Volume of the Earth and Air sounds (1 = as loud as the game plays that sound).", new AcceptableValueRange<float>(0f, 1f)));
        SoundCrack = cfg.Bind("Sound", "EarthCrack", "event:/Enemies/Boss_Hydra/SFX_Hydra_Spike_Emerge", "The ground cracking under an enemy." + how);
        SoundBurst = cfg.Bind("Sound", "EarthBurst", "event:/Spells/Tremors/Impact/SFX_Spell_Tremor_Impact", "An Earth crack bursting." + how);
        SoundLift = cfg.Bind("Sound", "AirLift", "event:/Enemies/Boss_Toad/SFX_Toad_Dive_Swoosh", "Air lifting an enemy." + how);
        SoundLand = cfg.Bind("Sound", "AirLanding", "event:/Enemies/BounceEvent/SFX_BounceEvent_Impact", "A lifted enemy landing." + how);
        SoundSlam = cfg.Bind("Sound", "AirSlam", "event:/Enemies/Boss_Toad/SFX_Toad_Land_Impact", "An Air + Air slam." + how);
        SoundShieldHit = cfg.Bind("Sound", "StoneskinHit", "event:/Objectives/PetrifiedEnemies/SFX_Objective_PetrifiedEnemies_Impact", "The Stoneskin shield taking a hit." + how);
        SoundShieldBreak = cfg.Bind("Sound", "StoneskinBreak", "event:/Objectives/PetrifiedEnemies/SFX_Objective_PetrifiedEnemies_DeStroy", "The Stoneskin shield breaking." + how);
        DumpSoundEvents = cfg.Bind("Debug", "DumpSoundEvents", false, "Write the names of all the game's sound events to BepInEx/SpellBrigadeElements-debug/fmod-events.txt.");
        SelfTest = cfg.Bind("Debug", "SelfTest", true, "10 s after start, load the Earth effects, spawn a crack and burst out of sight and log whether everything loaded.");
        DumpSprites = cfg.Bind("Debug", "DumpSprites", true, "Write the brown Earth sprite copies (and their Fire sources) as PNGs to BepInEx/SpellBrigadeElements-debug.");
        TestHotkeys = cfg.Bind("Debug", "TestHotkeys", true,
            "Ctrl+E infuses one of your spells with Earth, Ctrl+Q with Air (solo or host, in a mission). Ctrl+Shift+E logs the game's element table.");
        VerboseLog = cfg.Bind("Debug", "VerboseLog", true, "Log the first few cracks, bursts and armor changes.");
    }

    /// <summary>0.5.0 balance pass (Stefan's pick, 2026-11-30): Earth bursts 0.6 -> 0.3 and the Earth + Earth second
    /// burst 0.75 -> 0.6. Only values still at the old default move; a value someone set by hand stays.</summary>
    private static void MigrateBalance()
    {
        if (BalanceVersion.Value >= 1) return;
        if (System.Math.Abs(BurstDamage.Value - 0.6f) < 0.0001f) BurstDamage.Value = 0.3f;
        if (System.Math.Abs(SecondBurstDamage.Value - 0.75f) < 0.0001f) SecondBurstDamage.Value = 0.6f;
        BalanceVersion.Value = 1;
    }

    public static AirTuning AirTuning() => new()
    {
        LiftSeconds = AirLiftSeconds.Value,
        LiftHeight = AirLiftHeight.Value,
        DamageTakenBonus = AirDamageTakenBonus.Value,
        ThudRadius = AirThudRadius.Value,
        ThudDamage = AirThudDamage.Value,
        RelandImmunity = AirRelandImmunity.Value,
        JuggleExtraSeconds = AirJuggleExtraSeconds.Value,
        JugglesForSlam = AirJugglesForSlam.Value,
        SlamRadius = AirSlamRadius.Value,
        SlamDamage = AirSlamDamage.Value,
        MaxAirborne = AirMaxAirborne.Value,
        LandingHitCooldown = AirLandingHitCooldown.Value,
        ThudMaxTargets = AirThudMaxTargets.Value,
        SlamMaxTargets = AirSlamMaxTargets.Value,
        ThermalHeight = AirThermalHeight.Value,
        RodStrikeDamage = AirRodStrikeDamage.Value,
        AcidRainSeconds = AirAcidRainSeconds.Value,
        HailThudFactor = AirHailThudFactor.Value,
        DropZoneThudFactor = AirDropZoneThudFactor.Value,
    };

    /// <summary>Earth or Air is on: the mod has something to patch.</summary>
    public static bool AnyEnabled => EarthEnabled.Value || AirEnabled.Value;

    public static EarthTuning Tuning() => new()
    {
        CrackDelay = CrackDelay.Value,
        BurstRadius = BurstRadius.Value,
        BurstDamageFactor = BurstDamage.Value,
        SecondBurstDelay = SecondBurstDelay.Value,
        SecondBurstFactor = SecondBurstDamage.Value,
        PerEnemyCooldown = PerEnemyCooldown.Value,
        BurstShield = BurstShield.Value,
        BurstHitCooldown = BurstHitCooldown.Value,
        MaxPendingCracks = MaxPendingCracks.Value,
        BurstMaxTargets = BurstMaxTargets.Value,
        ShieldPerBurst = ShieldPerBurst.Value,
        MaxShield = MaxShield.Value,
        MaxShieldDouble = MaxShieldDouble.Value,
        ShieldHoldSeconds = ShieldHoldSeconds.Value,
        ShieldFadeSeconds = ShieldFadeSeconds.Value,
    };
}
