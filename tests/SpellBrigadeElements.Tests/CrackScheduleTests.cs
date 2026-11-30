using SpellBrigadeElements.Core;
using Xunit;

public class CrackScheduleTests
{
    private static readonly EarthTuning T = new();

    [Fact]
    public void SingleCrackBurstsOnceAfterTheDelay()
    {
        var s = new CrackSchedule<int>();
        Assert.NotNull(s.TryAdd(1, 0, 0, 100f, false, 0f, T, 0));
        Assert.Empty(s.Due(0.5f, T));
        var due = s.Due(1.0f, T);
        Assert.Single(due);
        Assert.Equal(30f, due[0].Damage, 3);
        Assert.Equal(0, s.Count);
    }

    [Fact]
    public void DoubleCrackBurstsTwiceSecondWeaker()
    {
        var s = new CrackSchedule<int>();
        s.TryAdd(1, 0, 0, 100f, true, 0f, T, 0);
        var first = s.Due(1.0f, T);
        Assert.Single(first);
        Assert.Equal(1, s.Count);
        Assert.Empty(s.Due(1.2f, T));
        var second = s.Due(1.5f, T);
        Assert.Single(second);
        Assert.Equal(1, second[0].Index);
        Assert.Equal(18f, second[0].Damage, 3);
        Assert.Equal(0, s.Count);
    }

    [Fact]
    public void SameEnemyCooldown()
    {
        var s = new CrackSchedule<int>();
        Assert.NotNull(s.TryAdd(7, 0, 0, 10f, false, 0f, T, 0));
        Assert.Null(s.TryAdd(7, 0, 0, 10f, false, 0.2f, T, 0));
        Assert.NotNull(s.TryAdd(8, 0, 0, 10f, false, 0.2f, T, 0));
        // past the cooldown, but its first crack hasn't burst yet: no stacking (0.4.6, no chain reactions)
        Assert.Null(s.TryAdd(7, 0, 0, 10f, false, 0.6f, T, 0));
        s.Due(1.0f, T);
        Assert.NotNull(s.TryAdd(7, 0, 0, 10f, false, 1.1f, T, 0));
    }

    [Fact]
    public void CapAndZeroDamage()
    {
        var t = new EarthTuning { MaxPendingCracks = 2 };
        var s = new CrackSchedule<int>();
        Assert.Null(s.TryAdd(1, 0, 0, 0f, false, 0f, t, 0));
        Assert.NotNull(s.TryAdd(1, 0, 0, 5f, false, 0f, t, 0));
        Assert.NotNull(s.TryAdd(2, 0, 0, 5f, false, 0f, t, 0));
        Assert.Null(s.TryAdd(3, 0, 0, 5f, false, 0f, t, 0));
    }
}

public class CrackScheduleChainTests
{
    private static readonly SpellBrigadeElements.Core.EarthTuning T = new();

    [Fact]
    public void No_second_crack_while_the_first_is_pending()
    {
        var s = new SpellBrigadeElements.Core.CrackSchedule<int>();
        Assert.NotNull(s.TryAdd(1, 0, 0, 10, false, 0f, T, 0));
        Assert.Null(s.TryAdd(1, 0, 0, 10, false, 0.7f, T, 0)); // past the 0.5 s cooldown, crack still pending
        s.Due(1.0f, T);
        Assert.NotNull(s.TryAdd(1, 0, 0, 10, false, 1.1f, T, 0));
    }

    [Fact]
    public void Burst_hit_enemies_are_shielded()
    {
        var s = new SpellBrigadeElements.Core.CrackSchedule<int>();
        s.Shield(2, 5f, T);
        Assert.Null(s.TryAdd(2, 0, 0, 10, false, 5.2f, T, 0));
        Assert.Null(s.TryAdd(2, 0, 0, 10, false, 6.4f, T, 0));
        Assert.NotNull(s.TryAdd(2, 0, 0, 10, false, 6.6f, T, 0));
        Assert.NotNull(s.TryAdd(3, 0, 0, 10, false, 5.2f, T, 0)); // other enemies unaffected
    }
}

public class CrackScheduleOverlapTests
{
    [Fact]
    public void One_burst_per_enemy_per_cooldown()
    {
        var t = new SpellBrigadeElements.Core.EarthTuning();
        var s = new SpellBrigadeElements.Core.CrackSchedule<int>();
        Assert.True(s.TryBurstHit(1, 1f, t));
        Assert.False(s.TryBurstHit(1, 1.01f, t)); // second overlapping burst in the same moment
        Assert.True(s.TryBurstHit(2, 1.01f, t));
        Assert.True(s.TryBurstHit(1, 1.5f, t));   // Earth + Earth's second burst 0.5 s later still lands
    }
}
