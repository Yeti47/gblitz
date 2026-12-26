using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;

namespace GBlitz.Tests.CrossCutting.Rendering.Hud;

public sealed class HudCanvasTests
{
    private static readonly HudFont Font = HudFont.Load(
        Path.Combine(AppContext.BaseDirectory, "Assets", "fonts")
    );

    [Fact]
    public void Text_ScalesWithTheResolution()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        canvas.Text("A", 100, 200, 50, Vector4.One);
        var small = Assert.Single(canvas.Quads.ToArray()).Rectangle;

        canvas.Clear(3840, 2160);
        canvas.Text("A", 100, 200, 50, Vector4.One);
        var large = Assert.Single(canvas.Quads.ToArray()).Rectangle;

        Assert.Equal(1920, canvas.Width);
        Assert.Equal(small * 2, large);
    }

    [Fact]
    public void Align_MovesTheTextByItsWidth()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        canvas.Text("574", 500, 0, 100, Vector4.One);
        canvas.Text("574", 500, 0, 100, Vector4.One, HudAlign.Right);
        canvas.Text("574", 500, 0, 100, Vector4.One, HudAlign.Center);

        var width = Font.Measure("574") * 100;
        var left = canvas.Quads[0].Rectangle.X;
        Assert.Equal(left - width, canvas.Quads[3].Rectangle.X, tolerance: 0.01f);
        Assert.Equal(left - width / 2, canvas.Quads[6].Rectangle.X, tolerance: 0.01f);
    }

    [Fact]
    public void Digits_AreEquallyWide_SoTimesDoNotJitter()
    {
        Assert.Single("0123456789".Select(digit => Font.Measure([digit])).Distinct());
    }

    [Fact]
    public void FullCanvas_IgnoresTheRest()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        for (var i = 0; i < HudCanvas.MaxQuads + 10; i++)
        {
            canvas.Bar(0, 0, 10, 10, Vector4.One);
        }

        Assert.Equal(HudCanvas.MaxQuads, canvas.Quads.Length);
    }
}
