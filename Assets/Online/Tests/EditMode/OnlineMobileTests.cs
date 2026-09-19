using DroneExpress.Online;
using NUnit.Framework;
using UnityEngine;

public sealed class OnlineMobileTests
{
    [TestCase(" ａｂ１２ＣＤ\n", "AB12CD")]
    [TestCase(" ab-12 cd ", "AB12CD")]
    [TestCase(null, "")]
    [TestCase("abcdefghijklmn", "ABCDEFGHIJKL")]
    public void MobileCodesNormalize(string input, string expected) =>
        Assert.That(OnlineMobileSupport.NormalizeJoinCode(input), Is.EqualTo(expected));

    [TestCase(2532, 1170, 132, 63, 2268, 1107)]
    [TestCase(1920, 1080, 0, 0, 1920, 1080)]
    [TestCase(2048, 1536, 0, 40, 2048, 1456)]
    [TestCase(800, 600, 20, 0, 780, 600)]
    public void DesignFitsPhoneAndTabletSafeAreas(int width, int height, int x, int y, int safeWidth, int safeHeight)
    {
        var safe = OnlineMobileSupport.ClampSafeArea(new Rect(x,y,safeWidth,safeHeight),width,height);
        var design = new Vector2(1920,1080);
        var scale = OnlineMobileSupport.FitScale(safe.size,design);
        Assert.That(design.x * scale, Is.LessThanOrEqualTo(safe.width + .01f));
        Assert.That(design.y * scale, Is.LessThanOrEqualTo(safe.height + .01f));
        Assert.That(safe.xMin, Is.GreaterThanOrEqualTo(0));
        Assert.That(safe.xMax, Is.LessThanOrEqualTo(width));
    }

    [Test]
    public void EmptySafeAreaFallsBackToDisplay() =>
        Assert.That(OnlineMobileSupport.ClampSafeArea(default,1920,1080), Is.EqualTo(new Rect(0,0,1920,1080)));
}
