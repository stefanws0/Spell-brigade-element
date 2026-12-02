namespace SpellBrigadeElements.Core;

using System.Collections.Generic;

/// <summary>
/// The co-op "who has this mod" handshake, without the game (unit-tested). A client says hello to the host; the host
/// answers with whether every player in the run has said hello. Earth and Air are only offered while everyone has
/// the mod: a player without it can't draw or simulate an Earth or Air spell.
/// Messages: "E1;H" (hello, client to host) and "E1;A;1" / "E1;A;0" (answer, host to client).
/// </summary>
public static class CoopHello
{
    /// <summary>Bump when Earth/Air behave differently between versions in a way two players must agree on.</summary>
    public const string Protocol = "E1";

    public const string Hello = Protocol + ";H";

    public static string Answer(bool everyoneHasIt) => Protocol + ";A;" + (everyoneHasIt ? "1" : "0");

    public static bool IsHello(string? payload) => payload == Hello;

    /// <summary>True/false for an answer of this protocol, null for anything else (another version's message).</summary>
    public static bool? ReadAnswer(string? payload)
    {
        if (payload == Protocol + ";A;1") return true;
        if (payload == Protocol + ";A;0") return false;
        return null;
    }

    /// <summary>Host: every other player in the run has said hello.</summary>
    public static bool EveryoneHasIt(IEnumerable<ulong> players, ulong host, ICollection<ulong> saidHello)
    {
        foreach (var id in players)
            if (id != host && !saidHello.Contains(id)) return false;
        return true;
    }
}
