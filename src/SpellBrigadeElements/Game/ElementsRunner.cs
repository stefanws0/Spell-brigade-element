namespace SpellBrigadeElements.Game;

using System;
using UnityEngine;

/// <summary>
/// The mod's only injected MonoBehaviour (IL2CPP needs the IntPtr constructor), on BepInEx's persistent manager object.
/// Installs the patches on the first frame, then drives the bursts, armor and test hotkeys.
/// </summary>
public class ElementsRunner : MonoBehaviour
{
    private static bool _started;

    public ElementsRunner(IntPtr ptr) : base(ptr)
    {
    }

    public void Update()
    {
        if (!_started)
        {
            _started = true;
            try
            {
                Hooks.InstallAll();
                Registry.Register();
            }
            catch (Exception ex)
            {
                ModLog.Error($"Setup failed: {ex}");
            }
        }

        if (!ModConfig.AnyEnabled) return;
        try
        {
            CoopGuard.Tick(Time.unscaledTime);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("coop", ex, Time.unscaledTime);
        }

        Sounds.Tick(Time.unscaledTime);
        try
        {
            EarthBursts.Update(Time.time);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("bursts", ex, Time.unscaledTime);
        }

        try
        {
            if (ModConfig.AirEnabled.Value) AirLift.Update(Time.time);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("air", ex, Time.unscaledTime);
        }

        try
        {
            EarthSprites.Tick();
            SelfTest.Tick();
            EarthSpikes.Tick(Visuals.Root);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("tint", ex, Time.unscaledTime);
        }

        try
        {
            TestHotkeys.Update();
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("hotkeys", ex, Time.unscaledTime);
        }
    }

    public void LateUpdate()
    {
        if (!_started) return;
        if (ModConfig.EarthEnabled.Value) Stoneskin.LateUpdate();
        if (!ModConfig.AirEnabled.Value) return;
        try
        {
            AirLift.LateUpdate(Time.time);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("air-late", ex, Time.unscaledTime);
        }
    }

    /// <summary>Marks a normal quit, so the next start can tell a crash from a clean exit.</summary>
    public void OnApplicationQuit() => ModLog.Step(ModLog.CleanExit);
}
