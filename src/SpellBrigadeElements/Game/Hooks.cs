namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SpellBrigadeElements.Core;
using UnityEngine;

/// <summary>
/// Every Harmony patch of the mod, installed once on the first frame, each one on its own behind
/// <see cref="NativeCode.CanPatch"/> (a refused or failed patch only turns that piece off and is logged):
///  * <c>ElementEffectExecutor.Execute</c>: Earth hits make cracks, Air hits lift enemies (instead of a vanilla status effect).
///  * <c>Hitbox.Hit</c>: airborne enemies take extra damage.
///  * <c>PlayerStats.GetInfusedElement</c>: None + Earth = Earth, Earth + Earth = Earth + Earth.
///  * Damage popups and element icons: Earth borrows the stand-in element's look (no Earth art yet).
///  * Infusion shop: offers Earth on spells with no element or with Earth, hides vanilla elements on Earth spells
///    (Earth has no pairs yet), and fills in the Earth card's text.
/// </summary>
internal static class Hooks
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly Dictionary<string, bool> Installed = new();
    private static bool _done;
    private static int _logged;

    public static bool Has(string key) => Installed.TryGetValue(key, out var ok) && ok;

    public static void InstallAll()
    {
        if (_done) return;
        _done = true;
        if (!ModConfig.AnyEnabled)
        {
            ModLog.Info("Earth and Air are off in the config; nothing patched.");
            return;
        }

        Patch("effects", typeof(ElementEffectExecutor), nameof(ElementEffectExecutor.Execute),
            new[] { typeof(float), typeof(DamageInfo), typeof(HealthContainer) }, prefix: nameof(ExecutePrefix), finalizer: nameof(ExecuteFinalizer));
        Patch("air-bonus", typeof(Hitbox), nameof(Hitbox.Hit),
            new[] { typeof(DamageInfo) }, prefix: nameof(HitPrefix), postfix: nameof(HitPostfix), finalizer: nameof(HitFinalizer));
        Patch("combine", typeof(PlayerStats), nameof(PlayerStats.GetInfusedElement),
            new[] { typeof(ElementType), typeof(ElementType) }, prefix: nameof(GetInfusedElementPrefix));
        Patch("popup-pools", typeof(DamagePopupFactory), nameof(DamagePopupFactory.CreatePoolsForElement),
            new[] { typeof(ElementType) }, prefix: nameof(CreatePoolsPrefix));
        Patch("popup-dispose", typeof(DamagePopupFactory), nameof(DamagePopupFactory.DisposePoolsForElement),
            new[] { typeof(ElementType) }, prefix: nameof(DisposePoolsPrefix));
        // Rounds 41/46/48: after a live Turret is infused Dark and then Air, its pooled projectiles return to the pool
        // with a TrailAndParticleResetter whose trail or particle list holds a dead reference, and Reset() throws a
        // NullReferenceException for every shot (Player.log stack: ProjectileController.ResetProjectile). The guard
        // drops dead entries and resets what is left, so the pool keeps working.
        // Stoneskin's shield takes damage first. Runs on the wizard's own PC (co-op too); First so the Test Kit's god
        // mode, which skips this method, can't hide it from the self-test.
        Patch("stoneskin-shield", typeof(PlayerHealthContainer), nameof(PlayerHealthContainer.RemoveHealthOnOwner),
            new[] { typeof(float), typeof(DamageInfo) }, prefix: nameof(ShieldPrefix), priority: Priority.First);
        Patch("projectile-reset", typeof(TrailAndParticleResetter), nameof(TrailAndParticleResetter.Reset),
            Type.EmptyTypes, prefix: nameof(ResetterPrefix));
        // Round 57: Summon and Fist with Earth/Air threw ArgumentOutOfRangeException in the game's random-element roll
        // (19x, from CreateSpellDamageInfo), so those hits were lost. A new element simply keeps its own element.
        Patch("random-element", typeof(RandomElementDeterminer), nameof(RandomElementDeterminer.Determine),
            new[] { typeof(SpellType) }, finalizer: nameof(DetermineFinalizer));
        Patch("popup", typeof(DamagePopupFactory), nameof(DamagePopupFactory.CreateEnemyDamagePopup),
            new[] { typeof(ElementType), typeof(bool) }, prefix: nameof(PopupPrefix), postfix: nameof(PopupPostfix));
        // The pools are keyed by the stand-in element (Earth + Dark -> Dark), so the "which elements are active" set
        // must be too. Otherwise each pool update saw Dark as unused and Earth + Dark as missing, disposed the Dark
        // pools (destroying popups still on screen) and rebuilt them: NullReferenceExceptions in the popup pool.
        Patch("popup-active", typeof(DamagePopupFactory), "GetActiveElements", Type.EmptyTypes,
            postfix: nameof(ActiveElementsPostfix));
        Patch("icon", typeof(ElementIconsResource), nameof(ElementIconsResource.GetIconForElement),
            new[] { typeof(ElementType) }, prefix: nameof(ThemePrefix), postfix: nameof(BrownSpritePostfix));
        // UI lookups that switch on ElementType and throw (or return empty) for unknown elements.
        // Spell icons: the Fire icon is returned and tinted brown on its Image by the frame painter (EarthSprites).
        Patch("spell-icon", typeof(SpellIconContainer), nameof(SpellIconContainer.GetIcon),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("frame", typeof(SpellFrameVisualizer), nameof(SpellFrameVisualizer.Visualize),
            new[] { typeof(ElementType), typeof(Sprite), typeof(int) }, prefix: nameof(FramePrefix), postfix: nameof(FramePostfix));
        Patch("frame-2", typeof(SpellFrameVisualizer), nameof(SpellFrameVisualizer.Visualize),
            new[] { typeof(ElementType), typeof(Sprite) }, prefix: nameof(FramePrefix), postfix: nameof(FramePostfix));
        Patch("stats-frame", typeof(SpellStatsEntry), nameof(SpellStatsEntry.SetFrame),
            new[] { typeof(Sprite), typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("stat-loc", typeof(SpellStatDetailsPanel), nameof(SpellStatDetailsPanel.GetLocalizationEntryFor),
            new[] { typeof(ElementType) }, prefix: nameof(StatLocPrefix));
        Patch("color", typeof(ThemeResource), nameof(ThemeResource.GetElementColor),
            new[] { typeof(ElementType) }, prefix: nameof(ThemePrefix), postfix: nameof(ColorPostfix));
        Patch("hex", typeof(ThemeResource), nameof(ThemeResource.GetElementHexadecimal),
            new[] { typeof(ElementType) }, prefix: nameof(ThemePrefix), postfix: nameof(HexPostfix));
        // Spells pick their prefab per element; an unknown element throws and the spell never spawns.
        // New-element spells use a recoloured copy of the plain (uninfused) prefab; their damage still carries the element.
        Patch("prefab", typeof(SpellPrefabContainer), nameof(SpellPrefabContainer.GetPrefab),
            new[] { typeof(ElementType) }, prefix: nameof(PlainPrefix), postfix: nameof(PrefabPostfix));
        Patch("line-prefab", typeof(ElectricityDistributor), nameof(ElectricityDistributor.GetLinePrefab),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("strike-fx", typeof(LightningStrikeVisualizer), nameof(LightningStrikeVisualizer.PlayEffect),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("lightning-fx", typeof(LightningEffectHandler), nameof(LightningEffectHandler.PlayHitEffect),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("corruption-fx", typeof(CorruptionVisualizer), nameof(CorruptionVisualizer.PlayHitEffect),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefixElementType));
        // Damage on a corrupting hit asks for the element's corruption factor; the game throws NotImplementedException
        // ("No corruptionFactor available for 114") for any element it doesn't know, so Air + Dark (Drop Zone) and
        // Earth + Dark (Dark Quake) hits on enemies failed. A pair uses its game element's factor (Dark).
        Patch("corruption-factor", typeof(HealthContainer), nameof(HealthContainer.GetCorruptionFactorForElement),
            new[] { typeof(ElementType), typeof(DamageInfo) }, prefix: nameof(StandInPrefixElementType));
        Patch("corruption-behaviour", typeof(HealthContainer), nameof(HealthContainer.GetCorruptionElementBehaviourForElement),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefixElementType));
        Patch("popup-config", typeof(DamagePopupConfiguration), nameof(DamagePopupConfiguration.Get),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("infusion-sound", typeof(StoreCardSoundPlayer), nameof(StoreCardSoundPlayer.PlayInfusionChosenSound),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("tornado-sound", typeof(TornadoSoundPlayer), nameof(TornadoSoundPlayer.SetElementParameter),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefixElementType));
        Patch("tooltip", typeof(StoreCardTooltipsPanel), nameof(StoreCardTooltipsPanel.AddElementTooltip),
            new[] { typeof(ElementType) }, prefix: nameof(SkipForNewPrefix));
        Patch("unlocked", typeof(InfusionInventoryGenerator), nameof(InfusionInventoryGenerator.IsUnlocked),
            new[] { typeof(ElementType) }, prefix: nameof(IsUnlockedPrefix));
        Patch("shop", typeof(InfusionInventoryGenerator), nameof(InfusionInventoryGenerator.GetAllPossibleInfusionItems),
            new[] { typeof(SpellType) }, postfix: nameof(PossibleItemsPostfix));
        Patch("card", typeof(SpellInfusionCard), nameof(SpellInfusionCard.Setup),
            new[] { typeof(StoreItem), typeof(int), typeof(IProvideSpellInformation) }, prefix: nameof(CardSetupPrefix), postfix: nameof(CardSetupPostfix));
        Patch("card-name", typeof(SpellInfusionCard), "GetLocalizedElementName",
            new[] { typeof(ElementType) }, prefix: nameof(ElementNamePrefix));
        // The game's shop analytics can't read Earth/Air cards (or a shop the mod trimmed); if it throws, the pick
        // itself fails. Swallow analytics errors so the chosen card always goes through.
        Patch("store-analytics", typeof(StoreManager), "LogStoreEvent",
            new[] { typeof(Il2CppSystem.Collections.Generic.List<StoreItem>), typeof(StoreItem) }, finalizer: nameof(AnalyticsFinalizer));

        // The escape menu's spell details: element name and "X + Y" line for Earth/Air and their pairs.
        Patch("pause-element", typeof(SpellStatDetailsPanel), nameof(SpellStatDetailsPanel.SetElement),
            new[] { typeof(ElementType) }, postfix: nameof(PauseElementPostfix));
        Patch("pause-combined", typeof(SpellStatDetailsPanel), nameof(SpellStatDetailsPanel.TranslateCombinedElements),
            Type.EmptyTypes, postfix: nameof(PauseCombinedPostfix));
        // Any text the game looks up by element number ("ELEMENT_114", ...) that has no translation: our own name.
        Patch("missing-text", typeof(UnityEngine.Localization.Settings.LocalizedStringDatabase), "ProcessUntranslatedText",
            new[] { typeof(string), typeof(long), typeof(UnityEngine.Localization.Tables.TableReference),
                typeof(UnityEngine.Localization.Tables.StringTable), typeof(UnityEngine.Localization.Locale) },
            postfix: nameof(MissingTextPostfix));

        var on = new List<string>();
        var off = new List<string>();
        foreach (var kv in Installed) (kv.Value ? on : off).Add(kv.Key);
        ModLog.Info($"Patches: {on.Count} on ({string.Join(", ", on)})" + (off.Count > 0 ? $", {off.Count} off ({string.Join(", ", off)})." : "."));
        if (!Has("effects")) ModLog.Warn("Earth and Air hits do nothing special in this game version (the damage hook is off).");
        if (!Has("air-bonus")) ModLog.Warn("Airborne enemies won't take extra damage in this game version (the hit hook is off).");
    }

    private static void Patch(string key, Type type, string name, Type[] args, string? prefix = null, string? postfix = null,
        string? finalizer = null, int priority = -1)
    {
        Installed[key] = false;
        var label = $"{type.Name}.{name}";
        try
        {
            var method = type.GetMethod(name, Any, null, args, null);
            if (method == null)
            {
                ModLog.Warn($"Patch '{key}': {label} not found in this game version.");
                return;
            }

            if (!NativeCode.CanPatch(method, label, out var why))
            {
                ModLog.Warn($"Patch '{key}': not patching {label}: {why}.");
                return;
            }

            ModLog.Step($"Patch '{key}': {label} ({why})");
            Plugin.Harmony.Patch(method,
                prefix: prefix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Hooks), prefix), priority),
                postfix: postfix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Hooks), postfix)),
                finalizer: finalizer == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Hooks), finalizer)));
            ModLog.Step($"Patch '{key}': ok");
            Installed[key] = true;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Patch '{key}': {label} failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // ---- damage ----

    // __state = the pair element while the hit runs as its game element (Earth + Fire runs as Fire), else None.
    private static bool ExecutePrefix(ElementEffectExecutor __instance, float damage, DamageInfo damageInfo, HealthContainer targetHealthContainer,
        out ElementType __state)
    {
        __state = ElementType.None;
        try
        {
            if (damageInfo == null) return true;
            var element = damageInfo.Element;
            if (!Elements.IsNew(element)) return true;
            KitSelfTest.CountHit(element);

            // Earth's and Air's own effects first, while the hit still carries the pair (the pair twists read it).
            if (Elements.IsEarth(element) && ModConfig.EarthEnabled.Value)
                EarthBursts.OnEarthHit(damage, damageInfo, targetHealthContainer, element == Elements.EarthDouble);
            if (Elements.IsWind(element) && ModConfig.AirEnabled.Value)
                AirLift.OnAirHit(damage, damageInfo, targetHealthContainer, element == Elements.WindDouble);

            // Earth + Fire: the game's own Fire effect (burn) runs as well. The DamageInfo may be shared by more hits of
            // the spell, so the element is switched for this call only and put back in the finalizer.
            var partner = Elements.Partner(element);
            if (partner == ElementType.None) return false; // the game has no effect for this number; skip it
            // The partner's effect runs on a copy that keeps the partner element. Lightning's chain (and other
            // effects) keep using the DamageInfo after this call (its ricochets run over the next frames); with the
            // original, the element was already back to the pair by then and the chain found no targets.
            var copy = damageInfo.ShallowClone();
            if (copy != null)
            {
                copy.Element = partner;
                __instance.Execute(damage, copy, targetHealthContainer);
                return false;
            }

            __state = element;
            damageInfo.Element = partner;
            return true;
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("execute", ex, Time.unscaledTime);
            return __state == ElementType.None ? false : true;
        }
    }

    private static Exception? ExecuteFinalizer(DamageInfo damageInfo, ElementType __state, Exception? __exception)
    {
        if (__state != ElementType.None && damageInfo != null)
        {
            try { damageInfo.Element = __state; } catch { /* nothing to restore */ }
        }
        return __exception;
    }

    // Airborne enemies take extra damage from players. The DamageInfo may be shared by several hits of one spell,
    // so the damage is raised for this call only and put back after.
    private static void HitPrefix(Hitbox __instance, DamageInfo damageInfo, out float __state)
    {
        __state = -1f;
        try
        {
            if (damageInfo == null || __instance == null || damageInfo.IsFromEnemy()) return;
            var health = __instance.HealthContainer;
            if (health == null || !AirLift.TakesBonus(health.Pointer.ToInt64(), Time.time)) return;
            __state = damageInfo.Damage;
            damageInfo.Damage = __state * (1f + AirLift.DamageBonus);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("air-bonus", ex, Time.unscaledTime);
        }
    }

    private static void HitPostfix(DamageInfo damageInfo, float __state)
    {
        if (__state < 0f || damageInfo == null) return;
        try
        {
            damageInfo.Damage = __state;
        }
        catch
        {
            // nothing to restore
        }
    }

    // ---- infusing ----

    private static bool GetInfusedElementPrefix(ElementType currentElement, ElementType newElement, ref ElementType __result)
    {
        try
        {
            var combined = NewElements.Combine((int)currentElement, (int)newElement);
            // Test hotkey switching a spell between Earth and Air: the new element replaces the old one.
            if (combined == null && TestHotkeys.Switching && Elements.IsNew(currentElement) && Elements.IsNew(newElement))
                combined = (int)newElement;
            if (combined == null) return true;
            if (NewElements.IsPair(combined.Value) && !ModConfig.Combos.Value) return true;
            __result = (ElementType)combined.Value;
            if (_logged++ < 10) ModLog.Info($"Infusion: {Elements.Name(currentElement)} + {Elements.Name(newElement)} = {Elements.Name(__result)}.");
            return false;
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("combine", ex, Time.unscaledTime);
            return true;
        }
    }

    // ---- placeholder look ----

    private static void StandInPrefix(ref ElementType element)
    {
        if (Elements.IsNew(element)) element = Elements.StandIn(element);
    }

    /// <summary>A new element uses its stand-in's pools: create them only if that element has none yet.</summary>
    private static bool CreatePoolsPrefix(DamagePopupFactory __instance, ref ElementType element)
    {
        if (!Elements.IsNew(element)) return true;
        element = Elements.StandIn(element);
        try
        {
            var pools = __instance.elementalPools;
            if (pools != null && pools.ContainsKey(element)) return false;
        }
        catch
        {
            // fall through to the game's own code
        }
        return true;
    }

    /// <summary>
    /// Never dispose pools on behalf of a new element: they belong to its stand-in, which other spells may still
    /// use. The pool update disposes the stand-in itself once nothing uses it (see ActiveElementsPostfix).
    /// </summary>
    private static bool DisposePoolsPrefix(ElementType element) => !Elements.IsNew(element);

    private static void ActiveElementsPostfix(ref Il2CppSystem.Collections.Generic.HashSet<ElementType> __result)
    {
        if (__result == null) return;
        try
        {
            var mapped = new Il2CppSystem.Collections.Generic.HashSet<ElementType>();
            var changed = false;
            var e = __result.GetEnumerator();
            while (e.MoveNext())
            {
                var element = e.Current;
                if (Elements.IsNew(element))
                {
                    element = Elements.StandIn(element);
                    changed = true;
                }
                mapped.Add(element);
            }
            if (changed) __result = mapped;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Popup pools: {ex.Message}");
        }
    }

    private static int _hitErrors;

    // Diagnostic (0.6.30): a hit that throws inside the game is logged with its element and spell (first 5 only).
    private static Exception? HitFinalizer(Exception? __exception, DamageInfo damageInfo)
    {
        if (__exception != null && _hitErrors++ < 5)
        {
            var spell = "-";
            try { spell = damageInfo?.TryCast<PlayerSpellDamageInfo>()?.Spell.ToString() ?? damageInfo?.GetIl2CppType().Name ?? "-"; } catch { }
            ModLog.Warn($"Hitbox.Hit threw ({_hitErrors}) on a {Elements.DisplayName(damageInfo?.Element ?? ElementType.None)} hit from {spell} " +
                        $"(mod hit: {AirLift.Landing != 0}): {__exception}");
        }
        return __exception;
    }

    private static int _determineFixes;

    private static Exception? DetermineFinalizer(Exception? __exception, RandomElementDeterminer __instance, SpellType spellType,
        ref ElementType __result)
    {
        if (__exception == null) return null;
        try
        {
            var element = __instance.playerStats.GetElement(spellType);
            if (!Elements.IsNew(element)) return __exception;
            __result = element;
            if (_determineFixes++ < 3)
                ModLog.Warn($"Random element roll for {spellType} with {Elements.DisplayName(element)} failed in the game; it keeps {Elements.DisplayName(element)} ({_determineFixes}).");
            return null;
        }
        catch
        {
            return __exception;
        }
    }

    private static int _resetterFixes;

    private static void ShieldPrefix(PlayerHealthContainer __instance, ref float amount)
    {
        try
        {
            if (!ModConfig.EarthEnabled.Value || Stoneskin.Value <= 0f || amount <= 0f) return;
            if (__instance == null || !__instance.IsLocalPlayer()) return;
            amount = Stoneskin.Absorb(amount);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("stoneskin-shield", ex, UnityEngine.Time.unscaledTime);
        }
    }

    private static bool ResetterPrefix(TrailAndParticleResetter __instance)
    {
        try
        {
            var list = __instance.particleSystems;
            var removed = 0;
            if (list != null)
                for (var i = list.Count - 1; i >= 0; i--)
                    if (list[i] == null) { list.RemoveAt(i); removed++; }
            var trail = __instance.trailRenderer;
            var trailOk = trail != null;
            if (removed == 0 && trailOk && list != null) return true; // the usual case: nothing dead, game resets it

            if (_resetterFixes++ < 5)
                ModLog.Warn($"Projectile reset on '{__instance.gameObject.name}': {(trailOk ? "trail ok" : "trail missing")}, " +
                            $"{(list == null ? "no particle list" : $"{removed} dead particle system(s) dropped, {list.Count} left")} ({_resetterFixes}).");
            if (trailOk && list != null) return true; // dead entries gone, the game's reset is safe now

            if (trailOk) trail!.Clear();
            if (list != null)
                foreach (var ps in list)
                    ps.Clear(true);
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private static void PopupPrefix(ref ElementType element, out ElementType __state)
    {
        __state = element;
        if (Elements.IsNew(element)) element = Elements.StandIn(element);
    }

    // Air numbers come from Lightning's (blue) pool: paint them sage, and put a reused popup back for everything else.
    private static void PopupPostfix(ElementType __state, IDamagePopup __result)
    {
        try { PopupColours.Apply(__result, Elements.IsPureWind(__state)); }
        catch (Exception e) { ModLog.WarnOnce("popup-colour", $"Air damage number colour: {e.GetType().Name}: {e.Message}"); }
    }

    private static void StandInPrefixElementType(ref ElementType elementType)
    {
        if (Elements.IsNew(elementType)) elementType = Elements.StandIn(elementType);
    }

    private static void PlainPrefix(ref ElementType element, out ElementType __state)
    {
        __state = element;
        // Earth + Fire uses the Fire spell as it is; Earth, Air and Earth + Air a recoloured copy of the plain spell.
        if (Elements.IsVanillaPair(element)) element = Elements.Partner(element);
        else if (Elements.IsNew(element)) element = ElementType.None;
    }

    private static void PrefabPostfix(ref GameObject __result, ElementType __state)
    {
        if (__result == null || !Elements.IsNew(__state)) return;
        try
        {
            var palette = ElementLook.PaletteFor(__state);
            if (palette != null) __result = ElementLook.Variant(__result, palette);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Spell look: {ex.Message}");
        }
    }

    private static bool SkipForNewPrefix(ElementType element) => !Elements.IsNew(element);

    private static int _analyticsErrors;

    private static Exception? AnalyticsFinalizer(Exception? __exception)
    {
        if (__exception == null) return null;
        if (_analyticsErrors++ < 3)
            ModLog.Warn($"Shop: the game's shop analytics failed ({__exception.GetType().Name}: {__exception.Message.Split('\n')[0]}); skipped it so the pick goes through.");
        return null;
    }

    private static void StatLocPrefix(ref ElementType elementName)
    {
        if (Elements.IsNew(elementName)) elementName = Elements.StandIn(elementName);
    }

    // UI colours: Earth ochre, Air sage green. The game is asked for the stand-in's colour first so the
    // hex string keeps whatever format the game uses ("#RRGGBB" or "RRGGBB").
    private static readonly Color EarthColor = new(0.69f, 0.48f, 0.24f, 1f);
    private const string EarthHex = "B07A3D";
    private static readonly Color AirColor = new(0.62f, 0.75f, 0.54f, 1f);
    private const string AirHex = "9EBF8A";

    // __state = the new element the call was made for, or None.
    private static void ThemePrefix(ref ElementType element, out ElementType __state)
    {
        __state = Elements.IsNew(element) ? element : ElementType.None;
        if (__state != ElementType.None) element = Elements.StandIn(element);
    }

    private static void ColorPostfix(ElementType __state, ref Color __result)
    {
        if (Elements.LooksEarth(__state)) __result = EarthColor;
        else if (Elements.LooksWind(__state)) __result = AirColor;
    }

    // Earth icons are recoloured brown; Air keeps its stand-in's icon until it has art.
    private static void BrownSpritePostfix(ElementType __state, ref Sprite __result)
    {
        if (Elements.LooksEarth(__state)) __result = EarthSprites.Brown(__result)!;
    }

    private static void FramePrefix(SpellFrameVisualizer __instance, ref ElementType element, out ElementType __state)
    {
        try { EarthSprites.Restore(__instance); } catch (Exception e) { ModLog.Warn($"[frame] {e.Message}"); }
        __state = Elements.IsNew(element) ? element : ElementType.None;
        if (__state != ElementType.None) element = Elements.StandIn(element);
    }

    private static void FramePostfix(SpellFrameVisualizer __instance, ElementType __state)
    {
        try
        {
            if (Elements.LooksEarth(__state)) EarthSprites.Paint(__instance);
            else if (Elements.LooksWind(__state)) EarthSprites.Paint(__instance, EarthSprites.AirTint, FrameKeywords(Elements.StandIn(__state)), "Air", EarthSprites.AirRim);
        }
        catch (Exception e) { ModLog.Warn($"[frame] {e.Message}"); }
    }

    /// <summary>Words in the sprite names of a game element's spell frame art.</summary>
    private static string[] FrameKeywords(ElementType standIn)
    {
        var name = standIn.ToString().Replace("Double", "").ToLowerInvariant();
        return name == "lightning" ? new[] { "lightning", "electric", "thunder" } : new[] { name };
    }

    private static void HexPostfix(ElementType __state, ref string __result)
    {
        if (__state == ElementType.None || Elements.IsVanillaPair(__state)) return; // pairs keep their game element's colour
        var hash = __result != null && __result.StartsWith("#");
        __result = (hash ? "#" : "") + (Elements.LooksWind(__state) ? AirHex : EarthHex);
    }

    private static bool ElementNamePrefix(ElementType element, ref string __result)
    {
        if (!Elements.IsNew(element)) return true;
        __result = Elements.DisplayName(element);
        return false;
    }

    // ---- shop ----

    private static bool IsUnlockedPrefix(ElementType element, ref bool __result)
    {
        if (!Elements.IsNew(element)) return true;
        __result = Elements.IsWind(element) ? ShopRules.AirUnlocked() : ShopRules.EarthUnlocked();
        return false;
    }

    private static void PossibleItemsPostfix(InfusionInventoryGenerator __instance, SpellType spell, ref Il2CppSystem.Collections.Generic.List<StoreItem> __result)
    {
        try
        {
            ShopRules.Adjust(__instance, spell, __result);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("shop", ex, Time.unscaledTime);
        }
    }

    private static void CardSetupPrefix(SpellInfusionCard __instance, StoreItem item, out ElementType __state)
    {
        __state = ElementType.None;
        try
        {
            ShopRules.RestoreLocalisation(__instance); // a reused card may still have Earth's text switched on
            var infusion = item?.TryCast<SpellInfusionItem>();
            if (infusion == null || !Elements.IsNew(infusion.Element)) return;
            // The card's frame, colours and texts only know vanilla elements: set it up as the stand-in, then put Earth back.
            __state = infusion.Element;
            infusion._Element_k__BackingField = Elements.StandIn(infusion.Element);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("card-pre", ex, Time.unscaledTime);
        }
    }

    private static void CardSetupPostfix(SpellInfusionCard __instance, StoreItem item, ElementType __state)
    {
        try
        {
            var infusion = item?.TryCast<SpellInfusionItem>();
            if (__state == ElementType.None)
            {
                // A game element's card on an Earth or Air spell makes a pair: show the pair's text instead of the game's.
                if (infusion != null && NewElements.IsVanillaSingle((int)infusion.Element)) ShopRules.WritePairCardText(__instance, infusion.Element);
                return;
            }
            if (infusion != null) infusion._Element_k__BackingField = __state;
            ShopRules.WriteCardText(__instance, __state);
            // Back on in 0.6.32: the NREs blamed on it in 0.6.29 came from the Turret projectile pool (fixed in 0.6.31).
            try { CardColours(__instance, __state); }
            catch (Exception ex) { ModLog.Warn($"Shop card colours: {ex.Message}"); }
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("card-post", ex, Time.unscaledTime);
        }
    }

    /// <summary>
    /// The card was set up as its stand-in (Air as Lightning, Earth as Fire), so its panel lines, highlight and frame
    /// came out blue or orange (round 38 capture). Recolour them to the element; the game resets them on the next Setup.
    /// </summary>
    private static void CardColours(SpellInfusionCard card, ElementType element)
    {
        var air = Elements.LooksWind(element);
        if (!air && !Elements.LooksEarth(element)) return;
        var col = air ? AirColor : EarthColor;
        foreach (var img in new[] { card.panelLines, card.panelHighlight, card.panelBottomHighlight })
            if (img != null) img.color = new Color(col.r, col.g, col.b, img.color.a);
        if (card.fusionText != null) card.fusionText.color = new Color(col.r, col.g, col.b, card.fusionText.color.a);
        var vis = card.spellFrameVisualizer;
        if (vis == null) return;
        if (air) EarthSprites.Paint(vis, EarthSprites.AirTint, FrameKeywords(Elements.StandIn(element)), "Air", EarthSprites.AirRim);
        else EarthSprites.Paint(vis);
    }

    // ---- escape menu ----

    private static void PauseElementPostfix(SpellStatDetailsPanel __instance, ElementType element)
    {
        try
        {
            if (Elements.IsNew(element))
            {
                var pair = NewElements.PairName((int)element);
                UiText.Set(__instance.elementName, pair ?? Elements.DisplayName(element));
                PauseCombinedPostfix(__instance);
            }
            else
            {
                UiText.Restore(__instance.elementName);
            }
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("pause-element", ex, Time.unscaledTime);
        }
    }

    private static void PauseCombinedPostfix(SpellStatDetailsPanel __instance)
    {
        try
        {
            var element = __instance.currentElement;
            if (!Elements.IsNew(element) || __instance.combinedElements == null) return;
            var combined = NewElements.IsDouble((int)element) || NewElements.IsPair((int)element);
            __instance.combinedElements.text = combined ? Elements.DisplayName(element) : "";
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("pause-combined", ex, Time.unscaledTime);
        }
    }

    // ---- missing translations ----

    private static readonly HashSet<string> SeenMissing = new();

    private static void MissingTextPostfix(string key, long keyId, ref string __result)
    {
        try
        {
            var text = MissingText.For(key);
            if (text == null) return;
            __result = text;
            if (SeenMissing.Add(key ?? "")) ModLog.Info($"Text: no game translation for '{key}', using \"{text}\".");
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("missing-text", ex, Time.unscaledTime);
        }
    }
}
