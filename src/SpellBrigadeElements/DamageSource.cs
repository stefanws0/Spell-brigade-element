namespace SpellBrigadeElements;

/// <summary>
/// For other mods (e.g. a damage log): which of Elements' own effects is dealing damage right now. Set only while
/// the hits go out (synchronously, inside <c>Hitbox.Hit</c>), so a damage hook can read it to label the hit.
/// Null for every other hit. Read by reflection: <c>SpellBrigadeElements.DamageSource.Current</c> (public static string).
/// </summary>
public static class DamageSource
{
    public const string EarthBurst = "Earth burst";
    public const string AirThud = "Air thud";
    public const string AirSlam = "Air slam";

    public static string? Current =>
        Game.EarthBursts.Bursting ? EarthBurst :
        Game.AirLift.Landing == 1 ? AirThud :
        Game.AirLift.Landing == 2 ? AirSlam : null;
}
