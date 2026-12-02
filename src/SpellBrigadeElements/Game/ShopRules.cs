namespace SpellBrigadeElements.Game;

using System;
using Il2CppInterop.Runtime;
using SpellBrigadeElements.Core;
using TMPro;
using UnityEngine.Localization.Components;
using StoreList = Il2CppSystem.Collections.Generic.List<StoreItem>;

/// <summary>
/// What the infusion shop offers on top of the game's list. Earth is offered on a spell with no element (becomes Earth),
/// with Earth (Earth + Earth), with one of the game's five elements (a pair, e.g. Fire + Earth = Magma) or with Air
/// (Earth + Air); Air the same way. An Earth or Air spell is offered more of the same, the game's five elements and the
/// other new element. Doubles and pairs are full.
/// </summary>
internal static class ShopRules
{
    private static int _logged;

    public static bool EarthUnlocked() => ModConfig.EarthEnabled.Value && ModConfig.AlwaysUnlocked.Value && CoopGuard.Open;

    public static bool AirUnlocked() => ModConfig.AirEnabled.Value && ModConfig.AlwaysUnlocked.Value && CoopGuard.Open;

    /// <summary>Self-test step 698: the shop it opens offers only Earth, Air and two game cards.</summary>
    public static bool TestCards;

    public static void Adjust(InfusionInventoryGenerator generator, SpellType spell, StoreList items)
    {
        if (items == null) return;
        AdjustNormal(generator, spell, items);
        if (!TestCards) return;
        // Two game cards stay, so the shop still has more choices than slots (a short list might upset the game's
        // picker); with three slots at least one of Earth and Air always shows.
        var keptVanilla = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var inf = items[i]?.TryCast<SpellInfusionItem>();
            if (inf == null || Elements.IsNew(inf.Element)) continue;
            if (keptVanilla < 2) { keptVanilla++; continue; }
            items.RemoveAt(i);
            i--;
        }
    }

    private static void AdjustNormal(InfusionInventoryGenerator generator, SpellType spell, StoreList items)
    {
        var stats = generator.PlayerStats;
        var current = stats == null ? ElementType.None : stats.GetElement(spell);
        // find the card to copy before anything is removed: on an Earth/Air spell every vanilla card goes, and
        // looking afterwards found nothing, which left the shop empty (0.4.4: the pick then failed in the game's analytics)
        var template = Template(items, generator);
        var combos = ModConfig.Combos.Value;

        if (Elements.IsNew(current))
        {
            // Earth: more Earth, or (with combos) a game element or Air for a pair. Air the same way.
            // Earth + Earth, Air + Air and the pairs are full: nothing more.
            var single = current == Elements.Earth || current == Elements.Wind;
            for (var i = items.Count - 1; i >= 0; i--)
            {
                var inf = items[i]?.TryCast<SpellInfusionItem>();
                if (inf == null) continue;
                var keep = single && (inf.Element == current || (combos && NewElements.Combine((int)current, (int)inf.Element) != null));
                if (!keep) items.RemoveAt(i);
            }

            if (!single || !ModConfig.OfferInShop.Value) return;
            if (combos)
            {
                foreach (var v in NewElements.VanillaSingles)
                {
                    var element = (ElementType)v;
                    if (Unlocked(generator, element)) Offer(items, template, element, spell, current);
                }
            }
        }
        else if (!ModConfig.OfferInShop.Value)
        {
            return;
        }
        else if (current != ElementType.None && !(combos && NewElements.IsVanillaSingle((int)current)))
        {
            return; // a game double or pair is full
        }

        if (EarthUnlocked() && NewElements.Combine((int)current, NewElements.Earth) is { } withEarth && (combos || !NewElements.IsPair(withEarth)))
            Offer(items, template, Elements.Earth, spell, current);
        if (AirUnlocked() && NewElements.Combine((int)current, NewElements.Wind) is { } withAir && (combos || !NewElements.IsPair(withAir)))
            Offer(items, template, Elements.Wind, spell, current);
    }

    private static bool Unlocked(InfusionInventoryGenerator generator, ElementType element)
    {
        try
        {
            return generator.IsUnlocked(element);
        }
        catch
        {
            return true;
        }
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

    /// <summary>
    /// Overwrites the card's title and description for Earth or Air (no localisation entries exist for them). The
    /// description uses the game's own wording ("Infuse this Spell with Earth."), as Stefan asked on 30 Nov: the
    /// vanilla cards don't explain the element, the tooltips do.
    /// </summary>
    /// <summary>Every Earth/Air card text written this session ("title | description"), newest last; read by self-test step 698.</summary>
    public static readonly System.Collections.Generic.List<string> Written = new();

    public static void WriteCardText(SpellInfusionCard card, ElementType element)
    {
        var current = ElementType.None;
        try
        {
            var stats = PlayerAccess.Local(UnityEngine.Time.unscaledTime)?.stats;
            if (stats != null) current = stats.GetElement(card.Spell);
        }
        catch
        {
            // the card still works with the single text
        }

        try
        {
            var result = NewElements.Combine((int)current, (int)element);
            if (result != null && NewElements.IsPair(result.Value))
            {
                WritePair(card, current, element, result.Value);
                return;
            }
        }
        catch
        {
            // fall back to the single text
        }

        var upgrade = current == element;
        var single = Elements.IsWind(element) ? "Air" : "Earth";
        var title = upgrade ? $"{single} + {single}" : single;
        var hex = Hex(card, element);
        var description = upgrade
            ? CardTexts.Second(single, hex, single, hex, title, Hex(card, (ElementType)(Elements.IsWind(element) ? NewElements.WindDouble : NewElements.EarthDouble)), more: true)
            : CardTexts.First(single, hex);
        Set(card.localizedTitle, title);
        Set(card.localizedDescription, description);
        if (card.fusionText != null) card.fusionText.text = title;
        Remember(title, description);
    }

    private static void Remember(string title, string description)
    {
        if (Written.Count > 50) Written.RemoveAt(0);
        Written.Add($"{title} | {description}");
    }

    /// <summary>A game element's card on an Earth or Air spell: the card shows the pair it makes.</summary>
    public static void WritePairCardText(SpellInfusionCard card, ElementType cardElement)
    {
        var stats = PlayerAccess.Local(UnityEngine.Time.unscaledTime)?.stats;
        if (stats == null) return;
        var current = stats.GetElement(card.Spell);
        if (!Elements.IsNew(current)) return;
        var pair = NewElements.Combine((int)current, (int)cardElement);
        if (pair == null || !NewElements.IsPair(pair.Value)) return;
        WritePair(card, current, cardElement, pair.Value);
    }

    private static void WritePair(SpellInfusionCard card, ElementType current, ElementType added, int pair)
    {
        var title = PairTexts.Title(pair);
        var result = NewElements.PairName(pair) ?? NewElements.DisplayName(pair);
        var description = CardTexts.Second(NameOf(card, current), Hex(card, current), NameOf(card, added), Hex(card, added),
            result, Hex(card, (ElementType)pair), more: false);
        Set(card.localizedTitle, title);
        Set(card.localizedDescription, description);
        if (card.fusionText != null) card.fusionText.text = title;
        Remember(title, description);
    }

    private static string NameOf(SpellInfusionCard card, ElementType element)
    {
        if (Elements.IsNew(element)) return Elements.DisplayName(element);
        try
        {
            var name = card.GetLocalizedElementName(element);
            if (!string.IsNullOrEmpty(name)) return name;
        }
        catch
        {
            // fall back to the enum name
        }
        return element.ToString();
    }

    /// <summary>The game's colour for the element (the mod's hex patch answers for Earth and Air; pairs get their game element's colour).</summary>
    private static string Hex(SpellInfusionCard card, ElementType element)
    {
        try
        {
            return card.theme?.GetElementHexadecimal(element) ?? "";
        }
        catch
        {
            return "";
        }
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
