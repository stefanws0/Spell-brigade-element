namespace SpellBrigadeElements.Game;

using System;
using SpellBrigadeElements.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Stoneskin (0.6.43, Stefan 2 Dec): a shield of extra HP on the local wizard. Each Earth burst that hits something
/// adds to it (<see cref="EarthTuning.ShieldPerBurst"/>, capped); damage comes out of the shield before the health
/// (<see cref="Hooks"/> patches <c>PlayerHealthContainer.RemoveHealthOnOwner</c>, which runs on the wizard's own PC,
/// so in co-op every player's shield only guards themselves). The shield shows as a brown copy of the health bar to the
/// right of it.
/// </summary>
internal static class Stoneskin
{
    private static readonly StoneShield Shield = new();
    private static GameplayPlayerIdentity? _owner;
    private static int _logged;

    public static float Value => Shield.Value;
    public static float Cap => Shield.Cap;

    /// <summary>Total damage the shield took this session (self-test reads it).</summary>
    public static float AbsorbedTotal { get; private set; }

    public static void AddStack(float now, EarthTuning t, bool isDouble)
    {
        if (!Current()) return;
        Shield.Add(now, t.ShieldPerBurst, isDouble ? t.MaxShieldDouble : t.MaxShield);
        if (ModConfig.VerboseLog.Value && _logged < 8)
        {
            _logged++;
            ModLog.Info(FormattableString.Invariant($"Stoneskin: shield {Shield.Value:0}/{Shield.Cap:0} (wizard health {Health()})."));
        }
    }

    public static void Update(float now, EarthTuning t)
    {
        if (!Current()) return;
        Shield.Tick(now, t.ShieldHoldSeconds, t.ShieldFadeSeconds);
    }

    /// <summary>Called from the damage hook for the local wizard: returns the damage left after the shield.</summary>
    public static float Absorb(float amount)
    {
        if (Shield.Value <= 0f || amount <= 0f) return amount;
        var before = Shield.Value;
        var left = Shield.Absorb(amount);
        AbsorbedTotal += before - Shield.Value;
        if (ModConfig.VerboseLog.Value && _absorbLogged < 8)
        {
            _absorbLogged++;
            ModLog.Info(FormattableString.Invariant($"Stoneskin: shield took {before - Shield.Value:0.#} of a {amount:0.#} hit, {left:0.#} goes to health; shield {Shield.Value:0}/{Shield.Cap:0}."));
        }
        return left;
    }

    private static int _absorbLogged;

    private static bool Current()
    {
        var local = PlayerAccess.Local(Time.unscaledTime);
        if (local == null || _owner == null || local.Pointer != _owner.Pointer)
        {
            // New mission or no wizard: the shield doesn't carry over.
            Shield.Clear();
            _owner = local;
        }

        return local != null;
    }

    private static string Health()
    {
        try
        {
            var p = PlayerAccess.Local(Time.unscaledTime)?.GetComponentInChildren<PlayerHealthContainer>();
            if (p != null) return FormattableString.Invariant($"{p.CurrentHealth:0}/{p.MaxHealth:0}");
        }
        catch
        {
            // diagnostics only
        }

        return "?";
    }

    // ---- bar ----

    private const float WidthShare = 0.4f;
    private const float Gap = 12f;
    private static readonly Color Brown = new(0.69f, 0.48f, 0.24f, 1f); // #B07A3D, Earth's UI colour

    private static PlayerHealthDisplay? _display;
    private static GameObject? _bar;
    private static Slider? _slider;
    private static TMP_Text? _text;
    private static int _shownValue = -1;
    private static IntPtr _shownOn;
    private static float _nextLookup;
    private static bool _described;

    public static bool BarShowing => _bar != null && !_bar.WasCollected && _bar.activeInHierarchy;

    public static void LateUpdate()
    {
        try
        {
            if (!ModConfig.ShieldBar.Value) { Show(false); return; }
            var show = Shield.Value > 0.5f && Shield.Cap > 0f && Ensure();
            Show(show);
            if (!show || _slider == null) return;
            _slider.value = Mathf.Clamp01(Shield.Value / Shield.Cap);
            if (_text != null)
            {
                var whole = Mathf.CeilToInt(Shield.Value);
                if (whole != _shownValue || _text.Pointer != _shownOn)
                {
                    _shownValue = whole;
                    _shownOn = _text.Pointer;
                    _text.text = whole.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("stoneskin-bar", ex, Time.unscaledTime);
            _bar = null;
        }
    }

    private static void Show(bool on)
    {
        if (_bar != null && _bar.activeSelf != on) _bar.SetActive(on);
    }

    private static bool Ensure()
    {
        if (_display != null && _display.WasCollected) _display = null;
        if (_bar != null && _bar.WasCollected) _bar = null;
        if (_display == null)
        {
            _bar = null;
            if (Time.unscaledTime < _nextLookup) return false;
            _nextLookup = Time.unscaledTime + 5f; // a whole-scene search: rare retries only
            _display = Object.FindObjectOfType<PlayerHealthDisplay>();
            if (_display == null) return false;
        }

        if (_bar != null) return true;
        var src = _display.bar;
        if (src == null) return false;
        Build(src);
        return _bar != null;
    }

    private static void Build(Slider src)
    {
        var go = src.gameObject;
        var rt = go.GetComponent<RectTransform>();
        if (!_described)
        {
            _described = true;
            Describe(src, rt);
        }

        var copy = Object.Instantiate(go, go.transform.parent, false);
        copy.name = "Elements_StoneskinBar";
        // Behaviours the game drives on the health bar would fight the copy (animations, the display itself).
        foreach (var d in copy.GetComponentsInChildren<PlayerHealthDisplay>(true)) Object.Destroy(d);
        foreach (var a in copy.GetComponentsInChildren<Animator>(true)) a.enabled = false;

        var le = copy.GetComponent<LayoutElement>() ?? copy.AddComponent<LayoutElement>();
        le.ignoreLayout = true;

        var crt = copy.GetComponent<RectTransform>();
        var w = rt.rect.width;
        var newW = w * WidthShare;
        crt.sizeDelta = new Vector2(rt.sizeDelta.x + (newW - w), rt.sizeDelta.y);
        crt.anchoredPosition = rt.anchoredPosition + new Vector2(w * (1f - rt.pivot.x) + Gap + newW * rt.pivot.x, 0f);

        var slider = copy.GetComponent<Slider>();
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        if (slider.fillRect != null)
            foreach (var img in slider.fillRect.GetComponentsInChildren<Image>(true)) img.color = Brown;

        _text = null;
        foreach (var t in copy.GetComponentsInChildren<TMP_Text>(true))
        {
            if (_text == null) _text = t;
            else t.gameObject.SetActive(false);
        }

        _bar = copy;
        _slider = slider;
        ModLog.Info(FormattableString.Invariant(
            $"Stoneskin bar: copied '{go.name}' ({w:0}x{rt.rect.height:0}) as a {newW:0} wide bar at {crt.anchoredPosition}, text {(_text != null ? "yes" : "no")}."));
    }

    private static void Describe(Slider src, RectTransform rt)
    {
        try
        {
            var p = rt.parent;
            ModLog.Info(FormattableString.Invariant(
                $"Health bar: '{src.name}' under '{(p != null ? p.name : "-")}', anchors {rt.anchorMin}-{rt.anchorMax}, pivot {rt.pivot}, pos {rt.anchoredPosition}, size {rt.sizeDelta}, rect {rt.rect.width:0}x{rt.rect.height:0}, layout group on parent: {(p != null && p.GetComponent<LayoutGroup>() != null)}, fill '{(src.fillRect != null ? src.fillRect.name : "-")}'."));
            foreach (var img in src.GetComponentsInChildren<Image>(true))
                ModLog.Info($"Health bar part: '{img.name}' image '{(img.sprite != null ? img.sprite.name : "-")}' colour {img.color}.");
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Health bar description failed: {ex.Message}");
        }
    }
}
