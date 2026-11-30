using SpellBrigadeElements.Core;
using Xunit;

public class AirborneTests
{
    private static readonly AirTuning T = new();

    private static Airborne<int> Make() => new();

    [Fact]
    public void HitLiftsAndLandsWithAThud()
    {
        var a = Make();
        Assert.Equal(LiftResult.Lifted, a.Hit(1, 0, 0, 100f, false, true, false, 0f, T, 0));
        Assert.True(a.IsAirborne(1));
        Assert.True(a.TakesBonus(1, 0.1f));
        Assert.Empty(a.Due(T.LiftSeconds - 0.01f, T));
        var land = Assert.Single(a.Due(T.LiftSeconds, T));
        Assert.False(land.Slam);
        Assert.Equal(100f * T.ThudDamage, land.Damage, 3);
        Assert.Equal(T.ThudRadius, land.Radius);
        Assert.False(a.IsAirborne(1));
    }

    [Fact]
    public void SingleAirDoesNotExtendTheLift()
    {
        var a = Make();
        a.Hit(1, 0, 0, 100f, false, true, false, 0f, T, 0);
        Assert.Equal(LiftResult.Ignored, a.Hit(1, 0, 0, 100f, false, true, false, 0.4f, T, 0));
        Assert.Single(a.Due(T.LiftSeconds, T));
    }

    [Fact]
    public void JustLandedEnemiesCantBeLiftedRightAway()
    {
        var a = Make();
        a.Hit(1, 0, 0, 100f, false, true, false, 0f, T, 0);
        a.Due(T.LiftSeconds, T);
        Assert.Equal(LiftResult.Ignored, a.Hit(1, 0, 0, 100f, false, true, false, T.LiftSeconds + 0.1f, T, 0));
        Assert.Equal(LiftResult.Lifted, a.Hit(1, 0, 0, 100f, false, true, false, T.LiftSeconds + T.RelandImmunity, T, 0));
    }

    [Fact]
    public void DoubleJugglesThenSlams()
    {
        var a = Make();
        a.Hit(1, 0, 0, 100f, true, true, false, 0f, T, 0);
        Assert.Equal(LiftResult.Juggled, a.Hit(1, 0, 0, 100f, true, true, false, 0.3f, T, 0));
        Assert.True(a.TryGet(1, out var s));
        Assert.True(s.LandAt > 0.3f + T.LiftSeconds);
        Assert.True(s.Peak > T.LiftHeight);
        Assert.Equal(LiftResult.Slam, a.Hit(1, 0, 0, 80f, true, true, false, 0.6f, T, 0));
        Assert.Equal(LiftResult.Ignored, a.Hit(1, 0, 0, 80f, true, true, false, 0.7f, T, 0));
        var land = Assert.Single(a.Due(0.6f + T.SlamFallSeconds, T));
        Assert.True(land.Slam);
        Assert.Equal(80f * T.SlamDamage, land.Damage, 3);
        Assert.Equal(T.SlamRadius, land.Radius);
    }

    [Fact]
    public void HitsInTheSameMomentCountOnce()
    {
        var a = Make();
        a.Hit(1, 0, 0, 100f, true, true, false, 0f, T, 0);
        Assert.Equal(LiftResult.Ignored, a.Hit(1, 0, 0, 100f, true, true, false, 0.05f, T, 0));
    }

    [Fact]
    public void BossesAreBuffetedNotLifted()
    {
        var a = Make();
        Assert.Equal(LiftResult.Buffeted, a.Hit(7, 0, 0, 100f, true, false, false, 0f, T, 0));
        Assert.False(a.IsAirborne(7));
        Assert.True(a.TakesBonus(7, T.LiftSeconds - 0.01f));
        Assert.False(a.TakesBonus(7, T.LiftSeconds + 0.01f));
        Assert.Empty(a.Due(5f, T));
    }

    [Fact]
    public void ElitesLiftToHalfHeight()
    {
        var a = Make();
        a.Hit(2, 0, 0, 100f, false, true, true, 0f, T, 0);
        Assert.True(a.TryGet(2, out var s));
        Assert.Equal(T.LiftHeight * T.EliteHeightFactor, s.Peak, 3);
    }

    [Fact]
    public void ArcStartsAndEndsOnTheGroundAndPeaksMidway()
    {
        var a = Make();
        a.Hit(1, 0, 0, 100f, false, true, false, 0f, T, 0);
        a.TryGet(1, out var s);
        Assert.Equal(0f, Airborne<int>.HeightOf(s, 0f), 3);
        Assert.Equal(T.LiftHeight, Airborne<int>.HeightOf(s, T.LiftSeconds / 2), 3);
        Assert.Equal(0f, Airborne<int>.HeightOf(s, T.LiftSeconds), 3);
    }

    [Fact]
    public void CapLimitsHowManyAreUp()
    {
        var a = Make();
        var t = new AirTuning { MaxAirborne = 2 };
        Assert.Equal(LiftResult.Lifted, a.Hit(1, 0, 0, 1f, false, true, false, 0f, t, 0));
        Assert.Equal(LiftResult.Lifted, a.Hit(2, 0, 0, 1f, false, true, false, 0f, t, 0));
        Assert.Equal(LiftResult.Ignored, a.Hit(3, 0, 0, 1f, false, true, false, 0f, t, 0));
    }

    [Fact]
    public void NoDamageNoLift() => Assert.Equal(LiftResult.Ignored, Make().Hit(1, 0, 0, 0f, false, true, false, 0f, T, 0));

    [Fact]
    public void LandingHitsAreCappedPerEnemy()
    {
        var a = Make();
        Assert.True(a.TryLandingHit(7, 0f, T));
        Assert.False(a.TryLandingHit(7, 0.3f, T));
        Assert.True(a.TryLandingHit(8, 0.3f, T));
        Assert.True(a.TryLandingHit(7, T.LandingHitCooldown, T));
    }

    [Fact]
    public void LandingCapOffWhenZero()
    {
        var a = Make();
        var t = new AirTuning { LandingHitCooldown = 0f };
        Assert.True(a.TryLandingHit(7, 0f, t));
        Assert.True(a.TryLandingHit(7, 0f, t));
    }

    [Fact]
    public void ScaledHopIsSmallShortAndCanSkipTheThud()
    {
        var a = Make();
        Assert.Equal(LiftResult.Lifted, a.Hit(1, 0, 0, 100f, false, true, false, 0f, T, 0, 0.25f, true));
        Assert.True(a.TryGet(1, out var s));
        Assert.Equal(T.LiftHeight * 0.25f, s.Peak, 3);
        Assert.Equal(T.LiftSeconds * 0.25f, s.LandAt, 3);
        // a hop never juggles
        Assert.Equal(LiftResult.Ignored, a.Hit(1, 0, 0, 100f, true, true, false, 0.1f, T, 0, 0.25f, true));
        var land = Assert.Single(a.Due(T.LiftSeconds * 0.25f, T));
        Assert.Equal(0f, land.Damage);
        // reland immunity shrinks too, so a real lift isn't blocked for long
        Assert.Equal(LiftResult.Lifted, a.Hit(1, 0, 0, 100f, false, true, false, T.LiftSeconds * 0.25f + T.RelandImmunity * 0.25f, T, 0));
    }

    [Fact]
    public void ScaledHopKeepsAScaledThud()
    {
        var a = Make();
        a.Hit(1, 0, 0, 100f, false, true, false, 0f, T, 0, 0.5f, false);
        var land = Assert.Single(a.Due(T.LiftSeconds, T));
        Assert.Equal(100f * T.ThudDamage * 0.5f, land.Damage, 3);
    }

    [Fact]
    public void ZeroScaleDoesNothing()
    {
        var a = Make();
        Assert.Equal(LiftResult.Ignored, a.Hit(1, 0, 0, 100f, false, true, false, 0f, T, 0, 0f, false));
        Assert.False(a.IsAirborne(1));
    }
}
