namespace SpellBrigadeElements.Game;

using System.Collections.Generic;

/// <summary>
/// The wizards in the mission, by their network client id. The game runs every player's spells on every PC (only the
/// host's copy really damages enemies), so Earth and Air handle every player's hits, each with that player's stats.
/// Read from the game's GameplayPlayerManager at most twice a second (a new identity per player every level).
/// </summary>
internal static class PlayerAccess
{
    private static readonly Dictionary<ulong, GameplayPlayerIdentity> ByClient = new();
    private static readonly List<ulong> Ids = new();
    private static GameplayPlayerIdentity? _local;
    private static float _nextLookup;

    /// <summary>The local player's identity in a mission.</summary>
    public static GameplayPlayerIdentity? Local(float now)
    {
        if (!Alive(_local)) _local = null;
        if (_local == null) Refresh(now);
        return _local;
    }

    /// <summary>The identity of the player with this client id (the local one or a teammate), or null.</summary>
    public static GameplayPlayerIdentity? Of(ulong client, float now)
    {
        if (ByClient.TryGetValue(client, out var found))
        {
            if (Alive(found)) return found;
            ByClient.Remove(client);
        }

        Refresh(now);
        return ByClient.TryGetValue(client, out found) && Alive(found) ? found : null;
    }

    /// <summary>True when this client id is the local player's.</summary>
    public static bool IsLocal(ulong client, float now)
    {
        var local = Local(now);
        return local != null && local.OwnerClientId == client;
    }

    /// <summary>The client ids of every wizard in the mission (empty outside one).</summary>
    public static IReadOnlyList<ulong> ClientIds(float now)
    {
        Refresh(now);
        Ids.Clear();
        foreach (var kv in ByClient)
            if (Alive(kv.Value)) Ids.Add(kv.Key);
        return Ids;
    }

    private static bool Alive(GameplayPlayerIdentity? identity)
    {
        try
        {
            return identity != null && !identity.WasCollected && identity.stats != null;
        }
        catch
        {
            return false;
        }
    }

    // 0.6.46 (performance): the game's GameplayPlayerManager keeps the identities, so no whole-scene search
    // (FindObjectsOfType walked 200k+ objects twice a second, a dropped frame on a weak laptop).
    private static void Refresh(float now)
    {
        if (now < _nextLookup) return;
        _nextLookup = now + 0.5f;
        ByClient.Clear();
        var manager = GameplayPlayerManager.Instance;
        if (manager == null) return;
        var list = manager.Identities;
        if (list == null) return;
        for (var i = 0; i < list.Count; i++)
        {
            var identity = list[i]?.TryCast<GameplayPlayerIdentity>();
            if (!Alive(identity)) continue;
            ByClient[identity!.OwnerClientId] = identity;
            if (identity.IsOwner) _local = identity;
        }
    }
}
