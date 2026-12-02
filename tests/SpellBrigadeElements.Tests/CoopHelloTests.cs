using System.Collections.Generic;
using SpellBrigadeElements.Core;
using Xunit;

public class CoopHelloTests
{
    [Fact]
    public void AloneIsAlwaysEveryone()
    {
        Assert.True(CoopHello.EveryoneHasIt(new ulong[] { 0 }, 0, new HashSet<ulong>()));
        Assert.True(CoopHello.EveryoneHasIt(new ulong[0], 0, new HashSet<ulong>()));
    }

    [Fact]
    public void OnePlayerWithoutHelloClosesIt()
    {
        var hello = new HashSet<ulong> { 1 };
        Assert.True(CoopHello.EveryoneHasIt(new ulong[] { 0, 1 }, 0, hello));
        Assert.False(CoopHello.EveryoneHasIt(new ulong[] { 0, 1, 2 }, 0, hello));
        hello.Add(2);
        Assert.True(CoopHello.EveryoneHasIt(new ulong[] { 0, 1, 2 }, 0, hello));
    }

    [Fact]
    public void AnswersRoundTrip()
    {
        Assert.True(CoopHello.ReadAnswer(CoopHello.Answer(true)));
        Assert.False(CoopHello.ReadAnswer(CoopHello.Answer(false)));
        Assert.True(CoopHello.IsHello(CoopHello.Hello));
    }

    [Fact]
    public void OtherVersionsAreNotUnderstood()
    {
        Assert.Null(CoopHello.ReadAnswer("E0;A;1"));
        Assert.Null(CoopHello.ReadAnswer(CoopHello.Hello));
        Assert.Null(CoopHello.ReadAnswer(null));
        Assert.False(CoopHello.IsHello("E2;H"));
        Assert.False(CoopHello.IsHello(CoopHello.Answer(true)));
    }
}
