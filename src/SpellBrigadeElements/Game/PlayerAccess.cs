namespace SpellBrigadeElements.Game;

using Il2CppInterop.Runtime;
using Object = UnityEngine.Object;

internal static class PlayerAccess
{
    private static GameplayPlayerIdentity? _cached;
    private static float _nextLookup;

    /// <summary>The local player's identity in a mission (a new one every level), looked up at most twice a second.</summary>
    public static GameplayPlayerIdentity? Local(float now)
    {
        if (_cached != null)
        {
            try
            {
                if (_cached.WasCollected || _cached.stats == null) _cached = null;
            }
            catch
            {
                _cached = null;
            }
        }

        if (_cached != null || now < _nextLookup) return _cached;
        _nextLookup = now + 0.5f;
        var found = Object.FindObjectsOfType(Il2CppType.Of<GameplayPlayerIdentity>());
        if (found == null) return null;
        foreach (var obj in found)
        {
            var identity = obj?.TryCast<GameplayPlayerIdentity>();
            if (identity != null && identity.IsOwner)
            {
                _cached = identity;
                break;
            }
        }

        return _cached;
    }
}
