namespace SpellBrigadeElements.Game;

using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine.Localization.Components;

/// <summary>Writes a literal text into a localised label (and gives the label back to the localiser later).</summary>
internal static class UiText
{
    public static void Set(LocalizeStringEvent? ev, string text)
    {
        if (ev == null) return;
        ev.enabled = false; // stop the localiser from writing its (missing) translation back
        var tmp = ev.GetComponent(Il2CppType.Of<TMP_Text>())?.TryCast<TMP_Text>();
        if (tmp == null) tmp = ev.GetComponentInChildren(Il2CppType.Of<TMP_Text>(), true)?.TryCast<TMP_Text>();
        if (tmp != null) tmp.text = text;
    }

    public static void Restore(LocalizeStringEvent? ev)
    {
        if (ev != null && !ev.enabled) ev.enabled = true;
    }
}
