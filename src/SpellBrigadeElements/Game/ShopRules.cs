namespace SpellBrigadeElements.Game;

using System;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine.Localization.Components;
using StoreList = Il2CppSystem.Collections.Generic.List<StoreItem>;

/// <summary>
/// What the infusion shop offers on top of the game's list. Earth is offered on a spell with no element (becomes Earth)
/// or with Earth (becomes Earth + Earth); Air the same way. On an Earth or Air spell every other element is taken out,
/// because the pairs don't exist yet. Nothing is offered on Earth + Earth or Air + Air.
/// </summary>
internal static class ShopRules
{
    private static int _logged;

    public static bool EarthUnlocked() => ModConfig.EarthEnabled.Value && ModConfig.AlwaysUnlocked.Value;

    public static bool AirUnlocked() => ModConfig.AirEnabled.Value && ModConfig.AlwaysUnlocked.Value;

    public static void Adjust(InfusionInventoryGenerator generator, SpellType spell, StoreList items)
    {
        if (items == null) return;
        var stats = generator.PlayerStats;
        var current = stats == null ? ElementType.None : stats.GetElement(spell);
        // find the card to copy before anything is removed: on an Earth/Air spell every vanilla card goes, and
        // looking afterwards found nothing, which left the shop empty (0.4.4: the pick then failed in the game's analytics)
        var template = Template(items, generator);

        if (Elements.IsNew(current))
        {
            // No pairs yet: on an Earth spell only Earth stays, on an Air spell only Air.
            var keepEarth = Elements.IsEarth(current);
            for (var i = items.Count - 1; i >= 0; i--)
            {
                var inf = items[i]?.TryCast<SpellInfusionItem>();
                if (inf == null) continue;
                if (keepEarth ? !Elements.IsEarth(inf.Element) : !Elements.IsWind(inf.Element)) items.RemoveAt(i);
            }
        }

        if (!ModConfig.OfferInShop.Value) return;
        if (EarthUnlocked() && (current == ElementType.None || current == Elements.Earth))
            Offer(items, template, Elements.Earth, spell, current);
        if (AirUnlocked() && (current == ElementType.None || current == Elements.Wind))
            Offer(items, template, Elements.Wind, spell, current);
    }

    private static void Offer(StoreList items, SpellInfusionItem? template, ElementType element, SpellType spell, ElementType current)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var inf = items[i]?.TryCast<SpellInfusionItem>();
            if (inf != null && inf.Element == element) return; // already there
        }

        if (template == null)
        {
            ModLog.InfoOnce("shop-template", $"Shop: no game infusion card to copy for {spell}; new elements not offered this time.");
            return;
        }

        var item = new SpellInfusionItem(template.TitleEntry, template.DescriptionEntry, element, template.Configuration);
        items.Add(item.Cast<StoreItem>());
        if (_logged++ < 8) ModLog.Info($"Shop: {Elements.DisplayName(element)} offered for {spell} (currently {Elements.Name(current)}).");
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

    /// <summary>Overwrites the card's title and description with Earth's or Air's own text (no localisation entries exist for them).</summary>
    public static void WriteCardText(SpellInfusionCard card, ElementType element)
    {
        var upgrade = false;
        try
        {
            var stats = PlayerAccess.Local(UnityEngine.Time.unscaledTime)?.stats;
            upgrade = stats != null && stats.GetElement(card.Spell) == element;
        }
        catch
        {
            // the card still works with the single-Earth text
        }

        string title, description;
        if (Elements.IsWind(element))
        {
            title = upgrade ? "Air + Air" : "Air";
            description = upgrade
                ? "Juggle: hitting an enemy that's already in the air throws it higher. The third hit slams it down on everything nearby."
                : "Updraft: hits throw enemies into the air. Up there they can't move or attack and take 20% more damage, " +
                  "and their landing hurts the enemies underneath. Bosses can't be lifted but still take the extra damage.";
        }
        else
        {
            title = upgrade ? "Earth + Earth" : "Earth";
            description = upgrade
                ? "Aftershock: each crack bursts twice. Stoneskin: you can hold more armor stacks."
                : "Aftershock: hits crack the ground under enemies; a second later it bursts and hits everything nearby. " +
                  "Stoneskin: each burst that lands gives you armor for a few seconds.";
        }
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
