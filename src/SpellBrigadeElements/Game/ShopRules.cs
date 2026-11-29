namespace SpellBrigadeElements.Game;

using System;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine.Localization.Components;
using StoreList = Il2CppSystem.Collections.Generic.List<StoreItem>;

/// <summary>
/// What the infusion shop offers on top of the game's list. Phase 1 rules: Earth is offered on a spell with no element
/// (becomes Earth) or with Earth (becomes Earth + Earth). On an Earth spell the game's own elements are taken out,
/// because Earth has no pairs yet. Nothing is offered on Earth + Earth.
/// </summary>
internal static class ShopRules
{
    private static int _logged;

    public static bool EarthUnlocked() => ModConfig.EarthEnabled.Value && ModConfig.AlwaysUnlocked.Value;

    public static void Adjust(InfusionInventoryGenerator generator, SpellType spell, StoreList items)
    {
        if (items == null) return;
        var stats = generator.PlayerStats;
        var current = stats == null ? ElementType.None : stats.GetElement(spell);

        if (Elements.IsNew(current))
        {
            // No pairs yet: drop every vanilla infusion for this spell.
            for (var i = items.Count - 1; i >= 0; i--)
            {
                var inf = items[i]?.TryCast<SpellInfusionItem>();
                if (inf != null && !Elements.IsNew(inf.Element)) items.RemoveAt(i);
            }
        }

        if (!ModConfig.OfferInShop.Value || !EarthUnlocked()) return;
        if (current != ElementType.None && current != Elements.Earth) return;
        for (var i = 0; i < items.Count; i++)
        {
            var inf = items[i]?.TryCast<SpellInfusionItem>();
            if (inf != null && inf.Element == Elements.Earth) return; // already there
        }

        var template = Template(items, generator);
        if (template == null)
        {
            ModLog.InfoOnce("shop-template", $"Shop: no game infusion card to copy for {spell}; Earth not offered this time.");
            return;
        }

        var earth = new SpellInfusionItem(template.TitleEntry, template.DescriptionEntry, Elements.Earth, template.Configuration);
        items.Add(earth.Cast<StoreItem>());
        if (_logged++ < 5) ModLog.Info($"Shop: Earth offered for {spell} (currently {Elements.Name(current)}).");
    }

    /// <summary>A vanilla infusion card for this spell to borrow texts keys and the spell configuration from.</summary>
    private static SpellInfusionItem? Template(StoreList items, InfusionInventoryGenerator generator)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var inf = items[i]?.TryCast<SpellInfusionItem>();
            if (inf != null && !Elements.IsNew(inf.Element) && inf.Configuration != null) return inf;
        }

        return null;
    }

    /// <summary>Overwrites the card's title and description with Earth's own text (no localisation entries exist for it).</summary>
    public static void WriteCardText(SpellInfusionCard card, ElementType element)
    {
        var upgrade = false;
        try
        {
            var stats = PlayerAccess.Local(UnityEngine.Time.unscaledTime)?.stats;
            upgrade = stats != null && stats.GetElement(card.Spell) == Elements.Earth;
        }
        catch
        {
            // the card still works with the single-Earth text
        }

        var title = upgrade ? "Earth + Earth" : "Earth";
        var description = upgrade
            ? "Aftershock: each crack bursts twice. Stoneskin: you can hold more armor stacks."
            : "Aftershock: hits crack the ground under enemies; a second later it bursts and hits everything nearby. " +
              "Stoneskin: each burst that lands gives you armor for a few seconds.";
        Set(card.localizedTitle, title);
        Set(card.localizedDescription, description);
        if (card.fusionText != null) card.fusionText.text = title;
    }

    public static void RestoreLocalisation(SpellInfusionCard card)
    {
        if (card.localizedTitle != null && !card.localizedTitle.enabled) card.localizedTitle.enabled = true;
        if (card.localizedDescription != null && !card.localizedDescription.enabled) card.localizedDescription.enabled = true;
    }

    private static void Set(LocalizeStringEvent? ev, string text)
    {
        if (ev == null) return;
        ev.enabled = false; // stop the localiser from writing the borrowed text back
        var tmp = ev.GetComponent(Il2CppType.Of<TMP_Text>())?.TryCast<TMP_Text>();
        if (tmp == null) tmp = ev.GetComponentInChildren(Il2CppType.Of<TMP_Text>(), true)?.TryCast<TMP_Text>();
        if (tmp != null) tmp.text = text;
    }
}
