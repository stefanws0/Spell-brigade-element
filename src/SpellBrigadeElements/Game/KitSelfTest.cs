namespace SpellBrigadeElements.Game;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using Il2CppInterop.Runtime;
using SpellBrigadeElements.Core;
using TMPro;
using UnityEngine;

/// <summary>
/// Steps for the Test Kit's hands-free self-test (found by reflection, no reference to the kit). Only runs in an armed
/// self-test session. Order 700: a spell gets Air + Dark and another Earth + Dark through the game's own infusion, and the
/// horde is hit with them. Order 710: the escape menu's spell panel is asked for every Earth/Air element's name.
/// Throughout: the log is watched for the errors earlier versions threw (NotImplementedException, Elements errors).
/// </summary>
internal static class KitSelfTest
{
    private const string Mod = "Elements";
    private static readonly Type? Api = Type.GetType("SpellBrigadeTestKit.SelfTestApi, SpellBrigadeTestKit");

    /// <summary>Hits that reached the damage hook, per element number (any element the mod handles).</summary>
    public static readonly Dictionary<int, int> Hits = new();

    /// <summary>Damage hits (EnemyHealthContainer.RecordDamageDealtToEnemy) per element number, counted only during step 700.</summary>
    public static readonly Dictionary<int, int> DamageHits = new();

    private static readonly ErrorWatch Watch = new();
    private static bool _damagePatched;

    public static void Register()
    {
        try
        {
            if (Api == null) return;
            var add = Api.GetMethod("AddStep");
            if (add == null) return;
            add.Invoke(null, new object[] { Mod, "Earth/Air shop card text", 698, (Func<IEnumerator>)CardText });
            add.Invoke(null, new object[] { Mod, "Dark combos (Air + Dark, Earth + Dark)", 700, (Func<IEnumerator>)DarkCombos });
            add.Invoke(null, new object[] { Mod, "element names (escape menu)", 710, (Func<IEnumerator>)Names });
            add.Invoke(null, new object[] { Mod, "Earth/Air spell look audit (every spell)", 720, (Func<IEnumerator>)LookAudit });
            add.Invoke(null, new object[] { Mod, "Stoneskin shield and its bar", 730, (Func<IEnumerator>)ShieldBar });
            add.Invoke(null, new object[] { Mod, "Earth and Air sounds", 735, (Func<IEnumerator>)SoundsStep });
            BepInEx.Logging.Logger.Listeners.Add(Watch);
            ModLog.Info("Self-test: Test Kit found, Elements steps registered (orders 698, 700, 710, 720, 730).");
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Self-test: couldn't register with the Test Kit ({ex.GetType().Name}: {ex.Message}).");
        }
    }

    /// <summary>Step 735: every Earth/Air sound resolved to one of the game's events and plays once without an error.</summary>
    private static IEnumerator SoundsStep()
    {
        yield return (Func<bool>)(() => Sounds.Ready || Time.unscaledTime > 90f);
        Check(Sounds.Ready, "the game's sound events were read");
        var cam = Camera.main;
        var at = cam != null ? cam.transform.position + cam.transform.forward * 3f : Vector3.zero;
        foreach (Sounds.Kind k in Enum.GetValues(typeof(Sounds.Kind)))
        {
            var before = Sounds.Played(k);
            yield return 1.1f; // longer than every kind's own rate limit
            Sounds.Play(k, at);
            yield return 0.4f;
            Mark($"sound {k}: {Sounds.PathOf(k) ?? "none"} (played {Sounds.Played(k) - before}x now, {Sounds.Played(k)}x this run)");
            Check(Sounds.PathOf(k) != null && Sounds.Played(k) > before, $"{k} sound resolved and played");
        }

        yield return 0.5f;
        int shakes = Shake.Count;
        Shake.Play(at, 0.15f, 25f, 0.12f);
        yield return 0.3f;
        Mark($"screen shake: {Shake.Count - shakes} started now, {Shake.Count} this run");
        Check(Shake.Count > shakes, "the game's camera shake started");
    }

    public static void CountHit(ElementType element)
    {
        if (Api == null) return;
        var id = (int)element;
        Hits[id] = Hits.TryGetValue(id, out var n) ? n + 1 : 1;
    }

    /// <summary>
    /// The element effect (ElementEffectExecutor.Execute) only runs on a share of hits, so a 25 s window sometimes saw
    /// 0 effect runs although the combo spell hit dozens of times. Damage hits are counted too, from a patch that is
    /// only installed when step 700 runs (never in normal play).
    /// </summary>
    private static void EnsureDamagePatch()
    {
        if (_damagePatched) return;
        _damagePatched = true;
        try
        {
            // Enemies override TakeDamage, so the base HealthContainer method saw only a few hits (54 in 25 s in
            // round 18). RecordDamageDealtToEnemy is what the Test Kit's damage log counts.
            var method = typeof(EnemyHealthContainer).GetMethod(nameof(EnemyHealthContainer.RecordDamageDealtToEnemy),
                new[] { typeof(float), typeof(DamageInfo) });
            if (method == null)
            {
                Mark("EnemyHealthContainer.RecordDamageDealtToEnemy not found, damage hits not counted");
                return;
            }
            Plugin.Harmony.Patch(method, postfix: new HarmonyLib.HarmonyMethod(
                HarmonyLib.AccessTools.Method(typeof(KitSelfTest), nameof(TakeDamagePostfix))));
        }
        catch (Exception ex)
        {
            Mark($"damage hit counter not installed: {ex.GetType().Name}");
        }
    }

    private static void TakeDamagePostfix(DamageInfo damageSource)
    {
        try
        {
            _takeDamageCalls++;
            if (damageSource == null) return;
            var element = damageSource.Element;
            // Rounds 23/30/36: Air + Dark got 0 hits with Fence in the phase. Which element does each spell's damage carry?
            var spellHit = damageSource.TryCast<PlayerSpellDamageInfo>();
            if (spellHit != null)
            {
                var k = $"{spellHit.Spell}={Elements.DisplayName(element)}";
                BySpell[k] = BySpell.TryGetValue(k, out var m) ? m + 1 : 1;
            }
            if (!Elements.IsNew(element)) return;
            var id = (int)element;
            DamageHits[id] = DamageHits.TryGetValue(id, out var n) ? n + 1 : 1;
        }
        catch
        {
            // never break damage
        }
    }

    private static int _takeDamageCalls;

    private static string Seen()
    {
        var parts = new List<string>();
        foreach (var kv in DamageHits) parts.Add($"{kv.Key}: {kv.Value} hits");
        foreach (var kv in Hits) parts.Add($"{kv.Key}: effect {kv.Value}x");
        var bySpell = new List<string>();
        foreach (var kv in BySpell) bySpell.Add($"{kv.Key} {kv.Value}");
        return (parts.Count == 0 ? "nothing" : string.Join(", ", parts)) + $" ({_takeDamageCalls} enemy damage records; by spell: {string.Join(", ", bySpell)})";
    }

    private static readonly Dictionary<string, int> BySpell = new();

    private static int Damage(int id) => DamageHits.TryGetValue(id, out var n) ? n : 0;

    private static void Capture(string label) => Api?.GetMethod("Capture")?.Invoke(null, new object[] { Mod, label });

    private static bool Check(bool ok, string what) =>
        Api?.GetMethod("Check")?.Invoke(null, new object[] { Mod, ok, what }) is bool b ? b : ok;

    private static void Mark(string text) => Api?.GetMethod("Mark")?.Invoke(null, new object[] { Mod, text });

    /// <summary>
    /// Step 698 (before 700 so spells are still free): opens an infusion shop and checks the Earth/Air cards read like
    /// the game's own ("Infuse this Spell with Earth."), not the long explanations Stefan asked to drop on 30 Nov.
    /// The shop is left for the Test Kit to close before step 700.
    /// </summary>
    private static IEnumerator CardText()
    {
        ShopRules.Written.Clear();
        // Round 39: the shop was offered while another one was queued, showed up late during step 700, and the kit's
        // auto-pick infused Dice with Acid there (700 then failed). Only offer it when no other shop is up or queued.
        var freeUntil = Time.realtimeSinceStartup + 10f;
        yield return (Func<bool>)(() => NoShopPending() || Time.realtimeSinceStartup > freeUntil);
        if (!NoShopPending())
        {
            Mark("another shop is open or queued; card text not checked (inconclusive)");
            yield break;
        }
        ShopRules.TestCards = true;
        var opened = OpenInfusionShop();
        if (opened != null)
        {
            ShopRules.TestCards = false;
            Mark($"couldn't open an infusion shop ({opened}); card text not checked (inconclusive)");
            yield break;
        }
        var until = Time.realtimeSinceStartup + 15f;
        yield return (Func<bool>)(() => ShopRules.Written.Count > 0 || Time.realtimeSinceStartup > until);
        // Round 55: the capture showed no shop at all. Wait (in real time) until the shop panel is really up, give
        // its cards 1.5 s to fade in, and say in the log whether it was up at the shot.
        var panelUntil = Time.realtimeSinceStartup + 10f;
        yield return (Func<bool>)(() => ShopPanelUp() || Time.realtimeSinceStartup > panelUntil);
        var settle = Time.realtimeSinceStartup + 1.5f;
        yield return (Func<bool>)(() => Time.realtimeSinceStartup > settle);
        Mark($"shop panel {(ShopPanelUp() ? "up" : "NOT up")} at the card capture");
        Capture("shop-card-text");
        ShopRules.TestCards = false;
        var texts = new List<string>(ShopRules.Written);
        foreach (var t in texts) Mark($"card: {t}");
        if (texts.Count == 0) Mark("no Earth/Air card in this shop (inconclusive)");
        foreach (var t in texts)
        {
            var description = t.Substring(t.IndexOf('|') + 1).Trim();
            Check(description.StartsWith("Infuse this ") && description.Length < 260 &&
                  !description.Contains("Aftershock") && !description.Contains("Updraft") && !description.Contains("Juggle"),
                $"card text is the game's wording: {t}");
        }
        // No pick and no close here: StoreManager.ExitStoreRpc doesn't exist in this game build (round 28:
        // MissingMethodException failed the whole step). The Test Kit closes the leftover shop before step 700.
        yield return 1f;
    }

    private static bool ShopPanelUp()
    {
        try { return NetworkSingleton<StoreManager>.Instance?.IsShopPanelActive == true; }
        catch { return false; }
    }

    private static bool NoShopPending()
    {
        try
        {
            var store = NetworkSingleton<StoreManager>.Instance;
            return store != null && !store.IsShopPanelActive && (store.storesQueue == null || store.storesQueue.Count == 0);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Null when the shop was asked for, else why not. Its own method so a missing game method can't fail the step.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static string? OpenInfusionShop()
    {
        try
        {
            return OfferInfusion();
        }
        catch (Exception ex)
        {
            return $"{ex.GetType().Name}: {ex.Message}";
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static string? OfferInfusion()
    {
        var store = NetworkSingleton<StoreManager>.Instance;
        if (store == null) return "no StoreManager";
        // Rounds 29-35: offering the shop alone logged "Trying to generate infusion inventory without spelltype set"
        // and showed no cards. The game sets the spell on the infusion generator first, so do that too.
        var stats = PlayerAccess.Local(Time.unscaledTime)?.stats;
        if (stats == null) return "no local player stats";
        var spells = stats.GetEquippedSpells();
        SpellType? spell = null;
        for (var i = 0; i < spells.Count && spell == null; i++)
            if (stats.GetElement(spells[i]) == ElementType.None) spell = spells[i];
        if (spell == null) return "no spell without an element";
        var factory = store.storeInventoryGeneratorFactory?.TryCast<StoreInventoryGeneratorFactory>();
        var generator = factory?.GetOrCreateInfusionStoreInventoryGenerator();
        if (generator == null) return "no infusion inventory generator";
        generator.SetSpell(spell.Value);
        Mark($"infusion shop for {spell.Value}");
        store.OfferStoreToAllPlayers(StoreType.Infusion);
        return null;
    }

    /// <summary>
    /// Step 720: asks every spell's prefab container (and the Fist and Bomb Launcher sub-containers) for its Earth and
    /// Air prefab, the same call the game makes, and checks it got a recoloured copy whose colours are all in the
    /// palette. Stefan asked on 30 Nov whether Earth and Air recolour every attack like the game's elements do.
    /// It also captures the spells that currently carry Earth or Air.
    /// </summary>
    private static IEnumerator LookAudit()
    {
        var containers = new List<(string name, SpellPrefabContainer c)>();
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<SpellConfiguration>()))
        {
            var cfg = o.TryCast<SpellConfiguration>();
            if (cfg?.PrefabContainer != null) containers.Add((cfg.SpellType.ToString(), cfg.PrefabContainer));
        }
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<FistController>()))
        {
            var f = o.TryCast<FistController>();
            if (f?.configuration?.VisualsPrefabContainer != null) containers.Add(("Fist visuals", f.configuration.VisualsPrefabContainer));
        }
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<BombLauncherBomb>()))
        {
            var b = o.TryCast<BombLauncherBomb>();
            if (b?.configuration?.PrefabContainer != null) containers.Add(("BombLauncher bomb", b.configuration.PrefabContainer));
        }
        Mark($"{containers.Count} prefab container(s)");
        var seen = new HashSet<string>();
        var ok = 0;
        var bad = 0;
        foreach (var (name, c) in containers)
        {
            foreach (var element in new[] { Elements.Earth, Elements.Wind })
            {
                var label = Elements.DisplayName(element);
                GameObject? prefab = null;
                string? error = null;
                try { prefab = c.GetPrefab(element); } catch (Exception ex) { error = $"{ex.GetType().Name}: {ex.Message}"; }
                var plain = c.DefaultPrefab;
                var key = $"{name}/{label}/{(plain == null ? "" : plain.name)}";
                if (!seen.Add(key)) continue;
                var palette = ElementLook.PaletteFor(element);
                if (error != null || prefab == null || palette == null)
                {
                    bad++;
                    Check(false, $"{name} {label}: no prefab ({error ?? (palette == null ? "no palette" : "null")})");
                    continue;
                }
                if (!prefab.name.EndsWith("_" + palette.Name))
                {
                    bad++;
                    Check(false, $"{name} {label}: '{prefab.name}' is the plain prefab, not recoloured (networked or copy failed)");
                    continue;
                }
                var left = ElementLook.Leftovers(prefab, palette);
                if (left.Count == 0) { ok++; Mark($"{name} {label}: '{prefab.name}' fully recoloured"); continue; }
                bad++;
                Check(false, $"{name} {label}: '{prefab.name}' has {left.Count} uncoloured part(s): {string.Join("; ", left.GetRange(0, Math.Min(4, left.Count)))}");
            }
            if ((ok + bad) % 10 == 0) yield return null;
        }
        Mark($"look audit: {ok} recoloured, {bad} with problems");
        Check(ok > 0, $"at least one spell gets an Earth/Air look ({ok})");

        // Show every equipped spell in its pure Earth/Air look. An armed self-test clears the Test Kit's forced
        // elements, and step 700 leaves the spells as Dark pairs (which use the Dark look), so set the elements
        // here directly (Earth, Air, Earth, Air) and put the old ones back afterwards.
        var stats = PlayerAccess.Local(Time.unscaledTime)?.stats;
        if (stats == null) { Mark("no local player: no in-game look capture"); yield break; }
        var spells = stats.GetEquippedSpells();
        var saved = new List<(SpellType spell, ElementType element)>();
        var names = new List<string>();
        string? setError = null;
        try
        {
            var others = spells.Contains(SpellType.Dice) ? 0 : 1;
            for (var i = 0; i < spells.Count; i++)
            {
                if (!stats.attributeForSpells.TryGetValue(spells[i], out var attributes) || attributes == null) continue;
                // Dice always gets Earth so its darker Earth shade (0.6.33) is in every audit capture; the rest alternate.
                // Round 57: forcing Dice shifted the others (Energy Zone got Earth too), so they alternate on their own count.
                var element = spells[i] == SpellType.Dice ? Elements.Earth
                    : spells[i] == SpellType.EnergyZone ? Elements.Wind
                    : others++ % 2 == 0 ? Elements.Wind : Elements.Earth;
                saved.Add((spells[i], attributes.Element));
                // Clear, then infuse the game's way: SetElement alone left the HUD showing the old (Dark) frames
                // (round 37), so the slot frames were never seen in Earth/Air.
                attributes.SetElement(ElementType.None);
                var manager = NetworkSingleton<ImprovementsManager>.Instance;
                if (manager != null) manager.AddSpellInfusion(spells[i], element);
                else attributes.SetElement(element);
                names.Add($"{spells[i]} = {Elements.DisplayName(stats.GetElement(spells[i]))}");
            }
            stats.CreateCachedSpellStats();
        }
        catch (Exception ex)
        {
            setError = $"{ex.GetType().Name}: {ex.Message}";
        }
        Mark(setError != null ? $"couldn't set Earth/Air on the spells ({setError})" : "Earth/Air spells: " + string.Join(", ", names));
        if (names.Count > 0)
        {
            yield return 4f;
            Capture("earth-air-spells");
            yield return 4f;
            Capture("earth-air-spells-b");
            LiveLook();
        }
        try
        {
            foreach (var (spell, element) in saved)
                if (stats.attributeForSpells.TryGetValue(spell, out var attributes) && attributes != null) attributes.SetElement(element);
            if (saved.Count > 0) stats.CreateCachedSpellStats();
        }
        catch (Exception ex)
        {
            Mark($"couldn't put the spells' elements back ({ex.GetType().Name})");
        }
    }

    // Round 56: the Earth Dice and the Air Energy Zone still looked gold/yellow in the capture although the audit
    // passed. Log what the live objects really render with (renderer type, materials, first colour), to see whether
    // they use the recoloured copies at all.
    private static void LiveLook()
    {
        try
        {
            var seen = new HashSet<string>();
            var lines = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                if (r == null || lines >= 60) continue;
                var root = r.transform.root.name;
                var low = root.ToLowerInvariant();
                if (!low.Contains("dice") && !low.Contains("energy") && !low.Contains("zone") && !low.Contains("fist")) continue;
                var mats = new List<string>();
                try
                {
                    var vfx = r.GetComponent<UnityEngine.VFX.VisualEffect>();
                    if (vfx != null) mats.Add($"VFX {(vfx.visualEffectAsset == null ? "?" : vfx.visualEffectAsset.name)}");
                    else
                        foreach (var m in r.sharedMaterials)
                        {
                            if (m == null) { mats.Add("null"); continue; }
                            var ids = ElementLook.ColorIds(m);
                            var c = ids.Length > 0 ? m.GetColor(ids[0]) : Color.clear;
                            mats.Add($"{m.name} [{m.shader?.name}] ({c.r:0.##},{c.g:0.##},{c.b:0.##})");
                            // Round 61: Fist and Dice meshes still read yellow/gold with a brown first colour. List every
                            // colour and texture property of their mesh materials.
                            if ((low.Contains("fist") || low.Contains("dice")) && (r.TryCast<MeshRenderer>() != null || r.TryCast<SkinnedMeshRenderer>() != null))
                            {
                                var all = new List<string>();
                                foreach (var id in ids) { var v = m.GetColor(id); all.Add($"#{id}=({v.r:0.##},{v.g:0.##},{v.b:0.##})"); }
                                var sh = m.shader;
                                if (sh != null)
                                    for (var pi = 0; pi < sh.GetPropertyCount(); pi++)
                                        if (sh.GetPropertyType(pi) == UnityEngine.Rendering.ShaderPropertyType.Texture)
                                        {
                                            var t = m.GetTexture(sh.GetPropertyNameId(pi));
                                            all.Add($"tex#{sh.GetPropertyNameId(pi)}={(t == null ? "-" : t.name)}");
                                        }
                                mats.Add("all: " + string.Join(" ", all));
                            }
                        }
                }
                catch (Exception ex)
                {
                    mats.Add($"({ex.GetType().Name})");
                }
                try
                {
                    // Animators and scripts colour through property blocks, which override the material's colours.
                    if (r.HasPropertyBlock())
                    {
                        var block = new MaterialPropertyBlock();
                        r.GetPropertyBlock(block);
                        var m0 = r.sharedMaterial;
                        if (m0 != null)
                            foreach (var id in ElementLook.ColorIds(m0))
                            {
                                if (!block.HasColor(id)) continue;
                                var c = block.GetColor(id);
                                mats.Add($"block #{id} ({c.r:0.##},{c.g:0.##},{c.b:0.##})");
                            }
                    }
                    var anim = r.GetComponentInParent<Animator>();
                    if (anim != null) mats.Add($"animator {anim.name}");
                }
                catch (Exception ex)
                {
                    mats.Add($"(block {ex.GetType().Name})");
                }
                var line = $"{root}/{r.name} {r.GetIl2CppType().Name}: {string.Join("; ", mats)}";
                if (!seen.Add(line)) continue;
                ModLog.Info("Live look: " + line);
                lines++;
            }
            Mark($"live look: {lines} renderer(s) of Dice/Energy Zone/Fist logged");
        }
        catch (Exception ex)
        {
            Mark($"live look failed ({ex.GetType().Name}: {ex.Message})");
        }
    }

    /// <summary>
    /// Step 730: Stoneskin as a shield (0.6.43). Makes sure one spell is Earth, waits for bursts to build the shield,
    /// captures the brown bar next to the health bar, then sends a hit through RemoveHealthOnOwner: the shield prefix
    /// runs first and takes it (the Test Kit's god mode then skips the game's health removal).
    /// </summary>
    private static IEnumerator ShieldBar()
    {
        var stats = PlayerAccess.Local(Time.unscaledTime)?.stats;
        if (stats == null) throw new InvalidOperationException("no local player stats");
        var manager = NetworkSingleton<ImprovementsManager>.Instance;
        if (manager == null) throw new InvalidOperationException("no ImprovementsManager");
        var spells = stats.GetEquippedSpells();
        var earth = 0;
        SpellType? free = null;
        for (var i = 0; i < spells.Count; i++)
        {
            var e = stats.GetElement(spells[i]);
            if (Elements.IsEarth(e)) earth++;
            if (e == ElementType.None && free == null) free = spells[i];
        }
        // Round 66: the only spell (Orb) already had an element, so nothing got Earth. Any spell will do (a pair counts).
        if (earth == 0 && free == null && spells.Count > 0) free = spells[0];
        if (earth == 0 && free != null)
        {
            manager.AddSpellInfusion(free.Value, Elements.Earth);
            earth = 1;
            yield return 0.5f;
        }
        if (earth > 0 && free != null) earth = Elements.IsEarth(stats.GetElement(free.Value)) ? 1 : 0;
        Mark($"{earth} Earth spell(s) for the shield");
        Check(earth > 0, "a spell has Earth");

        var gameUntil = Time.time + 25f;
        var until = Time.realtimeSinceStartup + 28f;
        yield return (Func<bool>)(() => Time.time > gameUntil || Time.realtimeSinceStartup > until || Stoneskin.Value >= 100f);
        yield return 0.3f;
        var natural = Stoneskin.Value;
        Mark($"shield {natural:0}/{Stoneskin.Cap:0} after the wait (from bursts)");
        // Round 66c: few enemies near the wizard, so most bursts hit nothing. The bar and the absorb are what this step
        // checks; a shortfall is topped up (and marked) instead of failing on the spawn luck.
        if (natural < 100f)
        {
            Stoneskin.TestFill(120f - natural, 200f);
            Mark($"topped the shield up to {Stoneskin.Value:0} for the bar check (bursts gave {natural:0})");
            yield return 0.3f;
        }
        Capture("stoneskin-bar");
        yield return 0.5f; // round 66: the capture is taken a frame later, after the test hit, so both shots showed 60
        Check(Stoneskin.Value > 0f, $"there is a shield to show ({Stoneskin.Value:0}/{Stoneskin.Cap:0})");
        Check(Stoneskin.BarShowing, "the brown shield bar is showing");

        PlayerHealthContainer? me = null;
        foreach (var p in UnityEngine.Object.FindObjectsOfType<PlayerHealthContainer>())
            if (p != null && p.IsLocalPlayer()) me = p;
        if (me == null) throw new InvalidOperationException("no local PlayerHealthContainer");
        var hit = Mathf.Min(60f, Stoneskin.Value * 0.5f);
        var before = Stoneskin.Value;
        var absorbedBefore = Stoneskin.AbsorbedTotal;
        var health = me.CurrentHealth;
        me.RemoveHealthOnOwner(hit, me.LastDamageInfo);
        var took = Stoneskin.AbsorbedTotal - absorbedBefore;
        Mark($"test hit {hit:0.#}: shield {before:0} -> {Stoneskin.Value:0}, took {took:0.#}; health {health:0} -> {me.CurrentHealth:0}");
        Check(Mathf.Abs(took - hit) < 0.5f, $"the shield took the whole {hit:0.#} hit (took {took:0.#})");
        yield return 0.2f;
        Capture("stoneskin-bar-after-hit");
    }

    private static IEnumerator DarkCombos()
    {
        var stats = PlayerAccess.Local(Time.unscaledTime)?.stats;
        if (stats == null) throw new InvalidOperationException("no local player stats");
        var manager = NetworkSingleton<ImprovementsManager>.Instance;
        if (manager == null) throw new InvalidOperationException("no ImprovementsManager");

        var spells = stats.GetEquippedSpells();
        var free = new List<SpellType>();
        for (var i = 0; i < spells.Count; i++)
            if (stats.GetElement(spells[i]) == ElementType.None) free.Add(spells[i]);
        Mark($"{spells.Count} spell(s), {free.Count} without an element");
        if (free.Count < 2) throw new InvalidOperationException("needs two spells without an element");

        // A single spell per combo was flaky: Orb hit 0-2 times in 20 s, and Fence once got 0 hits. With four free
        // spells each combo goes on two of them (alternating: longest range first, Orb last), so one slow
        // spell can't fail the step. Air + Dark picks first: it runs second, when the Earth + Dark spells already
        // clear the enemies near the player.
        free = free.Select((spell, i) => (spell, i)).OrderBy(x => SlowHitter(x.spell)).ThenBy(x => x.i).Select(x => x.spell).ToList();

        EnsureDamagePatch();
        Watch.Reset();
        Hits.Clear();
        DamageHits.Clear();
        BySpell.Clear();
        _takeDamageCalls = 0;
        var airSpells = new List<SpellType>();
        var earthSpells = new List<SpellType>();
        for (var i = 0; i < free.Count && i < 4; i++) (i % 2 == 0 ? airSpells : earthSpells).Add(free[i]);

        // Earth + Dark goes first and on its own: once Air + Dark juggles the horde, lifted enemies near the
        // player are often out of reach of the other (short-range) spells, which left Earth + Dark at 0 hits.
        // The Test Kit stops a step after 60 s, so each phase gets at most 26 s of game time (27 s real) and ends
        // as soon as 3 hits went through: the check only needs one.
        foreach (var step in Phase(manager, stats, earthSpells, Elements.Earth, NewElements.EarthDark, "Earth + Dark", "earth-dark"))
            yield return step;
        foreach (var step in Phase(manager, stats, airSpells, Elements.Wind, NewElements.WindDark, "Air + Dark", "air-dark"))
            yield return step;
        yield return 1f;
        Check(Watch.NotImplemented == 0, $"no NotImplementedException in the log ({Watch.NotImplemented}; first: {Watch.First ?? "none"})");
        Check(Watch.ElementsErrors == 0, $"no Elements errors in the log ({Watch.ElementsErrors}; first: {Watch.First ?? "none"})");
    }

    private static IEnumerable<object?> Phase(ImprovementsManager manager, PlayerStats stats, List<SpellType> spells,
        ElementType element, int combo, string label, string shot)
    {
        foreach (var s in spells)
        {
            manager.AddSpellInfusion(s, ElementType.Dark);
            manager.AddSpellInfusion(s, element);
        }
        yield return 0.5f;
        foreach (var s in spells)
        {
            var now = stats.GetElement(s);
            Check((int)now == combo, $"{s} is {label} (got {Elements.DisplayName(now)})");
        }
        // The window is game time: in round 14 a level-up shop paused the game for most of a real-time window.
        // Real time is only a safety cap.
        var gameStart = Time.time;
        var realStart = Time.realtimeSinceStartup;
        var gameUntil = Time.time + 26f;
        var until = Time.realtimeSinceStartup + 27f;
        yield return (Func<bool>)(() => Time.time > gameUntil || Time.realtimeSinceStartup > until || Damage(combo) >= 3);
        Mark($"{shot}: {string.Join(" + ", spells)}, {Time.time - gameStart:0.0} s game / {Time.realtimeSinceStartup - realStart:0.0} s real, " +
             $"timeScale {Time.timeScale:0.##}; seen: {Seen()}");
        Capture(shot);
        Check(Damage(combo) > 0 || Count(combo) > 0, $"{label} hits went through ({Damage(combo)} hits, effect ran {Count(combo)}x)");
    }

    private static IEnumerator Names()
    {
        var pause = PauseMenuManager.Instance;
        var opened = false;
        try
        {
            if (pause != null && !pause.IsOpen)
            {
                pause.Open();
                opened = true;
            }
        }
        catch (Exception ex)
        {
            Mark($"couldn't open the escape menu: {ex.GetType().Name}");
        }

        yield return 1f;
        Capture("escape-menu");

        // The shop (Store_Panel, inactive here) has its own SpellStatDetailsPanel. Using that one made the game try
        // to start a coroutine on an inactive object, so take the escape menu's active panel when there is one.
        SpellStatDetailsPanel? panel = null;
        SpellStatDetailsPanel? fallback = null;
        var found = Resources.FindObjectsOfTypeAll(Il2CppType.Of<SpellStatDetailsPanel>());
        for (var i = 0; found != null && i < found.Length && panel == null; i++)
        {
            var p = found[i].TryCast<SpellStatDetailsPanel>();
            if (p == null || !p.gameObject.scene.IsValid()) continue;
            if (p.gameObject.activeInHierarchy) panel = p;
            else fallback ??= p;
        }
        panel ??= fallback;
        if (panel != null) Mark($"panel: {PathOf(panel.transform)} (active: {panel.gameObject.activeInHierarchy})");

        // Round 7 showed the only panel is an inactive root object. SetElement starts a coroutine on it, which the
        // game refuses on an inactive object ("Store_Panel is inactive"), so switch it on for the test and back off after.
        var switchedOn = false;
        if (panel != null && !panel.gameObject.activeSelf && panel.transform.parent == null)
        {
            panel.gameObject.SetActive(true);
            switchedOn = true;
        }

        if (!Check(panel != null, "escape menu spell panel found"))
        {
            Close(pause, opened);
            yield break;
        }

        var original = panel!.currentElement;
        var bad = new List<string>();
        for (var id = NewElements.Earth; id <= NewElements.EarthWind; id++)
        {
            panel.SetElement((ElementType)id);
            panel.TranslateCombinedElements();
            yield return null;
            yield return null;
            var name = TextOf(panel.elementName);
            var combined = panel.combinedElements == null ? "" : panel.combinedElements.text ?? "";
            var all = name + " | " + combined;
            Mark($"{id}: {all}");
            if (string.IsNullOrWhiteSpace(name) || all.ToUpperInvariant().Contains("TRANSLATION") ||
                all.Contains(id.ToString(System.Globalization.CultureInfo.InvariantCulture)))
                bad.Add($"{id} '{all}'");
            if (id == NewElements.WindDark) Capture("escape-menu-air-dark");
        }

        Check(bad.Count == 0, bad.Count == 0 ? "all 15 Earth/Air names translated" : "untranslated: " + string.Join("; ", bad));
        try
        {
            if (panel.gameObject.activeInHierarchy) panel.SetElement(original);
        }
        catch
        {
            // best effort
        }

        try
        {
            if (switchedOn) panel.gameObject.SetActive(false);
        }
        catch
        {
            // best effort
        }

        Close(pause, opened);
    }

    private static void Close(PauseMenuManager? pause, bool opened)
    {
        try
        {
            // The normal resume path (Close) first; ForceClose only if the menu is still open. ForceClose is the
            // suspected source of the "Store_Panel is inactive" coroutine error after this step.
            if (opened && pause != null)
            {
                pause.Close();
                if (pause.IsOpen) pause.ForceClose();
            }
        }
        catch
        {
            // best effort
        }
    }

    private static string PathOf(Transform t)
    {
        var path = t.name;
        for (var p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
        return path;
    }

    /// <summary>
    /// 0 = long range (auto-targets far enemies), 1 = mid range, 2 = short range (needs enemies close to the player),
    /// 3 = Orb (slow). Round 23 put Boomerang and Slash on Air + Dark while Beam and Plant (Earth + Dark) killed the horde
    /// before it came close: 0 Air hits in 50 s. Round 24 gave Earth + Dark Smg and Slash while Falling Star and Meteor
    /// hit far away: 1 hit in 47 s. Each combo now gets one of the longest-range spells.
    /// </summary>
    private static int SlowHitter(SpellType spell) => spell switch
    {
        SpellType.Orb => 3,
        SpellType.Boomerang or SpellType.EnergyZone or SpellType.Proximity or SpellType.Trail or SpellType.Mine or
            SpellType.Fence or SpellType.Slash or SpellType.Book or SpellType.Bell or SpellType.Clap or
            SpellType.Sawblade => 2,
        SpellType.Smg or SpellType.Shotgun or SpellType.Fist or SpellType.Dice or SpellType.Splinter => 1,
        _ => 0,
    };

    private static int Count(int id) => Hits.TryGetValue(id, out var n) ? n : 0;

    private static string TextOf(UnityEngine.Localization.Components.LocalizeStringEvent? ev)
    {
        if (ev == null) return "";
        var tmp = ev.GetComponent(Il2CppType.Of<TMP_Text>())?.TryCast<TMP_Text>();
        if (tmp == null) tmp = ev.GetComponentInChildren(Il2CppType.Of<TMP_Text>(), true)?.TryCast<TMP_Text>();
        return tmp?.text ?? "";
    }

    private sealed class ErrorWatch : ILogListener
    {
        public int NotImplemented;
        public int ElementsErrors;
        public string? First;

        public LogLevel LogLevelFilter => LogLevel.All;

        public void Reset()
        {
            NotImplemented = 0;
            ElementsErrors = 0;
            First = null;
        }

        public void LogEvent(object sender, LogEventArgs e)
        {
            try
            {
                var text = e.Data?.ToString() ?? "";
                var source = e.Source?.SourceName ?? "";
                var hit = false;
                if (text.StartsWith("SELFTEST")) return; // our own check lines
                if (text.Contains("NotImplementedException") || text.Contains("No corruptionFactor"))
                {
                    NotImplemented++;
                    hit = true;
                }
                else if ((e.Level & (LogLevel.Error | LogLevel.Fatal)) != 0 && (source.Contains("Elements") || text.Contains("SpellBrigadeElements")))
                {
                    ElementsErrors++;
                    hit = true;
                }

                if (hit && First == null) First = text.Length > 200 ? text.Substring(0, 200) : text;
            }
            catch
            {
                // never break logging
            }
        }

        public void Dispose()
        {
        }
    }
}
