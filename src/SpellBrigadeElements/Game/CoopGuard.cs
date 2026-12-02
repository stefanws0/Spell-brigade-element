namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using SpellBrigadeElements.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Co-op: Earth and Air are only offered while every player in the run has this mod (<see cref="CoopHello"/>). The
/// game sends a spell's element to every player and each PC runs every player's spells itself, so a PC without the
/// mod gets an element number it doesn't know. One Netcode named message, the same pattern as the Trinkets and
/// Coop Pause mods; players without the mod never see it. Alone (not networked, or hosting with nobody else in the
/// run) the guard is always open.
/// </summary>
internal static class CoopGuard
{
    public const string MessageName = "SpellBrigadeElements.Hello";
    private const ulong ServerClientId = 0;
    private const float HelloEvery = 3f;
    private const float CheckEvery = 1f;

    private static CustomMessagingManager.HandleNamedMessageDelegate? _handler; // kept alive for IL2CPP
    private static IntPtr _registeredOn;
    private static readonly HashSet<ulong> SaidHello = new();
    private static bool? _hostAnswer;
    private static bool _lastSent = true;
    private static bool _sentOnce;
    private static float _nextHello;
    private static float _nextCheck;
    private static bool _open = true;
    private static string _state = "alone";

    /// <summary>True when Earth and Air may be offered: alone, or everyone in the run has the mod.</summary>
    public static bool Open => _open;

    /// <summary>For the log and the self-test: "alone", "host", "client".</summary>
    public static string State => _state;

    public static void Tick(float now)
    {
        NetworkManager? nm;
        try
        {
            nm = NetworkManager.Singleton;
        }
        catch
        {
            nm = null;
        }

        if (nm == null || !nm.IsListening || nm.CustomMessagingManager == null)
        {
            if (_registeredOn != IntPtr.Zero) Reset();
            Set(true, "alone", null);
            return;
        }

        var cmm = nm.CustomMessagingManager;
        if (_registeredOn != cmm.Pointer)
        {
            Reset();
            _handler ??= DelegateSupport.ConvertDelegate<CustomMessagingManager.HandleNamedMessageDelegate>(
                new Action<ulong, FastBufferReader>(OnReceived));
            cmm.RegisterNamedMessageHandler(MessageName, _handler);
            _registeredOn = cmm.Pointer;
            ModLog.Info($"Co-op: listening for other players' Elements ({(nm.IsServer ? "host" : "client")}, client id {nm.LocalClientId}).");
        }

        if (nm.IsServer)
        {
            if (now < _nextCheck) return;
            _nextCheck = now + CheckEvery;
            var players = PlayerAccess.ClientIds(now);
            var all = CoopHello.EveryoneHasIt(players, nm.LocalClientId, SaidHello);
            if (!_sentOnce || all != _lastSent)
            {
                _sentOnce = true;
                _lastSent = all;
                foreach (var id in SaidHello) Send(cmm, id, CoopHello.Answer(all));
            }

            Set(all, players.Count > 1 ? "host" : "alone",
                "Co-op: a player in this run doesn't have the Elements mod (or has another version), so Earth and Air aren't offered. Everyone needs the same version.");
            return;
        }

        if (_hostAnswer == null && now >= _nextHello)
        {
            _nextHello = now + HelloEvery;
            Send(cmm, ServerClientId, CoopHello.Hello);
        }

        Set(_hostAnswer == true, "client", _hostAnswer == null
            ? "Co-op: the host hasn't answered for the Elements mod (yet), so Earth and Air aren't offered. The host needs the same version."
            : "Co-op: the host says a player in this run doesn't have the Elements mod, so Earth and Air aren't offered.");
    }

    private static void Set(bool open, string state, string? whyClosed)
    {
        if (open != _open || state != _state)
        {
            if (state != "alone")
                ModLog.Info(open ? $"Co-op ({state}): everyone has Elements; Earth and Air are on." : whyClosed ?? "Co-op: Earth and Air are off.");
        }

        _open = open;
        _state = state;
    }

    private static void Reset()
    {
        _registeredOn = IntPtr.Zero;
        SaidHello.Clear();
        _hostAnswer = null;
        _sentOnce = false;
        _lastSent = true;
        _nextHello = 0f;
        _nextCheck = 0f;
    }

    private static void Send(CustomMessagingManager cmm, ulong to, string payload)
    {
        try
        {
            var writer = new FastBufferWriter(payload.Length * 2 + 64, Allocator.Temp, -1);
            try
            {
                writer.WriteValueSafe(payload, false);
                cmm.SendNamedMessage(MessageName, to, writer, NetworkDelivery.ReliableSequenced);
            }
            finally
            {
                writer.Dispose();
            }
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("coop-send", ex, Time.unscaledTime);
        }
    }

    private static void OnReceived(ulong sender, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out string payload, false);
            var nm = NetworkManager.Singleton;
            if (nm == null) return;
            if (nm.IsServer)
            {
                if (!CoopHello.IsHello(payload)) return; // another version: it stays "doesn't have it"
                if (SaidHello.Add(sender)) ModLog.Info($"Co-op: player {sender} has Elements.");
                _nextCheck = 0f;
                Send(nm.CustomMessagingManager, sender, CoopHello.Answer(
                    CoopHello.EveryoneHasIt(PlayerAccess.ClientIds(Time.unscaledTime), nm.LocalClientId, SaidHello)));
                return;
            }

            if (sender != ServerClientId) return;
            var answer = CoopHello.ReadAnswer(payload);
            if (answer != null) _hostAnswer = answer;
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("coop-receive", ex, Time.unscaledTime);
        }
    }
}
