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
        Assert.Equal(60f, due[0].Damage, 3);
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
        Assert.Equal(45f, second[0].Damage, 3);
        Assert.Equal(0, s.Count);
    }

    [Fact]
    public void SameEnemyCooldown()
    {
        var s = new CrackSchedule<int>();
        Assert.NotNull(s.TryAdd(7, 0, 0, 10f, false, 0f, T, 0));
        Assert.Null(s.TryAdd(7, 0, 0, 10f, false, 0.2f, T, 0));
        Assert.NotNull(s.TryAdd(8, 0, 0, 10f, false, 0.2f, T, 0));
        Assert.NotNull(s.TryAdd(7, 0, 0, 10f, false, 0.6f, T, 0));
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
