using System.IO;
using SpellBrigadeElements.Core;
using Xunit;

public class PngWriterTests
{
    [Fact]
    public void WritesAValidPng()
    {
        // 2x2, bottom row first: bottom = red, green; top = blue, half-transparent white
        var px = new byte[] { 255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 255, 255, 255, 128 };
        var png = PngWriter.Encode(2, 2, px);
        Assert.Equal(137, png[0]);
        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "sbe_png_test.png"), png);
    }
}
