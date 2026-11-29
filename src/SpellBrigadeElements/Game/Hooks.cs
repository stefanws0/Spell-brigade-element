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
///  * <c>ElementEffectExecutor.Execute</c>: Earth hits make cracks instead of a vanilla status effect.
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
        if (!ModConfig.EarthEnabled.Value)
        {
            ModLog.Info("Earth is off in the config; nothing patched.");
            return;
        }

        Patch("effects", typeof(ElementEffectExecutor), nameof(ElementEffectExecutor.Execute),
            new[] { typeof(float), typeof(DamageInfo), typeof(HealthContainer) }, prefix: nameof(ExecutePrefix));
        Patch("combine", typeof(PlayerStats), nameof(PlayerStats.GetInfusedElement),
            new[] { typeof(ElementType), typeof(ElementType) }, prefix: nameof(GetInfusedElementPrefix));
        Patch("popup-pools", typeof(DamagePopupFactory), nameof(DamagePopupFactory.CreatePoolsForElement),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("popup-dispose", typeof(DamagePopupFactory), nameof(DamagePopupFactory.DisposePoolsForElement),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("popup", typeof(DamagePopupFactory), nameof(DamagePopupFactory.CreateEnemyDamagePopup),
            new[] { typeof(ElementType), typeof(bool) }, prefix: nameof(StandInPrefix));
        Patch("icon", typeof(ElementIconsResource), nameof(ElementIconsResource.GetIconForElement),
            new[] { typeof(ElementType) }, prefix: nameof(StandInPrefix));
        Patch("unlocked", typeof(InfusionInventoryGenerator), nameof(InfusionInventoryGenerator.IsUnlocked),
            new[] { typeof(ElementType) }, prefix: nameof(IsUnlockedPrefix));
        Patch("shop", typeof(InfusionInventoryGenerator), nameof(InfusionInventoryGenerator.GetAllPossibleInfusionItems),
            new[] { typeof(SpellType) }, postfix: nameof(PossibleItemsPostfix));
        Patch("card", typeof(SpellInfusionCard), nameof(SpellInfusionCard.Setup),
            new[] { typeof(StoreItem), typeof(int), typeof(IProvideSpellInformation) }, prefix: nameof(CardSetupPrefix), postfix: nameof(CardSetupPostfix));
        Patch("card-name", typeof(SpellInfusionCard), "GetLocalizedElementName",
            new[] { typeof(ElementType) }, prefix: nameof(ElementNamePrefix));

        var on = new List<string>();
        var off = new List<string>();
        foreach (var kv in Installed) (kv.Value ? on : off).Add(kv.Key);
        ModLog.Info($"Patches: {on.Count} on ({string.Join(", ", on)})" + (off.Count > 0 ? $", {off.Count} off ({string.Join(", ", off)})." : "."));
        if (!Has("effects")) ModLog.Warn("Earth hits can't make cracks in this game version (the damage hook is off).");
    }

    private static void Patch(string key, Type type, string name, Type[] args, string? prefix = null, string? postfix = null)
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
                prefix: prefix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Hooks), prefix)),
                postfix: postfix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Hooks), postfix)));
            ModLog.Step($"Patch '{key}': ok");
            Installed[key] = true;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Patch '{key}': {label} failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // ---- damage ----

    private static bool ExecutePrefix(float damage, DamageInfo damageInfo, HealthContainer targetHealthContainer)
    {
        try
        {
            if (damageInfo == null) return true;
            var element = damageInfo.Element;
            if (!Elements.IsEarth(element)) return true;
            EarthBursts.OnEarthHit(damage, damageInfo, targetHealthContainer, element == Elements.EarthDouble);
            return false; // the game has no effect for this number; skip it
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("execute", ex, Time.unscaledTime);
            return true;
        }
    }

    // ---- infusing ----

    private static bool GetInfusedElementPrefix(ElementType currentElement, ElementType newElement, ref ElementType __result)
    {
        try
        {
            var combined = NewElements.Combine((int)currentElement, (int)newElement);
            if (combined == null) return true;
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

    private static bool ElementNamePrefix(ElementType element, ref string __result)
    {
        if (!Elements.IsNew(element)) return true;
        __result = element == Elements.EarthDouble ? "Earth + Earth" : "Earth";
        return false;
    }

    // ---- shop ----

    private static bool IsUnlockedPrefix(ElementType element, ref bool __result)
    {
        if (!Elements.IsNew(element)) return true;
        __result = ShopRules.EarthUnlocked();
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
        if (__state == ElementType.None) return;
        try
        {
            var infusion = item.TryCast<SpellInfusionItem>();
            if (infusion != null) infusion._Element_k__BackingField = __state;
            ShopRules.WriteCardText(__instance, __state);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("card-post", ex, Time.unscaledTime);
        }
    }
}
