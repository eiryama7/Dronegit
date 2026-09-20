using DroneExpress.Online;
using NUnit.Framework;

public sealed class OnlineCargoVarietyTests
{
    [TestCase(false, 45f, false)]
    [TestCase(false, 5.1f, false)]
    [TestCase(false, 5f, true)]
    [TestCase(false, 0f, true)]
    [TestCase(true, 45f, true)]
    public void SpecialWarningOnlyAppearsJustBeforeSpawn(bool active, float seconds, bool shown) =>
        Assert.That(OnlineCargoRules.ShowSpecialStatus(active, seconds), Is.EqualTo(shown));

    [TestCase(OnlineCargoKind.Light, 0, 100)]
    [TestCase(OnlineCargoKind.Heavy, 0, 180)]
    [TestCase(OnlineCargoKind.Fragile, 0, 200)]
    [TestCase(OnlineCargoKind.Fragile, 1, 160)]
    [TestCase(OnlineCargoKind.Fragile, 3, 80)]
    [TestCase(OnlineCargoKind.Fragile, 100, 80)]
    [TestCase(OnlineCargoKind.Fragile, -1, 200)]
    public void ScoreDependsOnKindAndClampsDamage(OnlineCargoKind kind, int damage, int expected) =>
        Assert.That(OnlineCargoRules.Score(kind, damage), Is.EqualTo(expected));

    [Test]
    public void HeavyCargoHasTradeoffAndSpecialHasFixedBonus()
    {
        Assert.That(OnlineCargoRules.CarryMass(OnlineCargoKind.Light), Is.EqualTo(OnlineRopePhysics.CarryMass));
        Assert.That(OnlineCargoRules.CarryMass(OnlineCargoKind.Heavy), Is.GreaterThan(OnlineRopePhysics.CarryMass));
        Assert.That(OnlineCargoRules.MoveScale(OnlineCargoKind.Heavy), Is.InRange(.5f, .9f));
        Assert.That(OnlineCargoRules.Score(OnlineCargoKind.Light, 0, true), Is.EqualTo(350));
    }

    [Test]
    public void FragileDamageRequiresRealImpactAfterPickup()
    {
        Assert.That(OnlineCargoRules.CanDamage(OnlineCargoKind.Fragile, OnlineCargoPhase.Carried, 8), Is.True);
        Assert.That(OnlineCargoRules.CanDamage(OnlineCargoKind.Fragile, OnlineCargoPhase.Dropped, 8), Is.True);
        Assert.That(OnlineCargoRules.CanDamage(OnlineCargoKind.Fragile, OnlineCargoPhase.Spawned, 8), Is.False);
        Assert.That(OnlineCargoRules.CanDamage(OnlineCargoKind.Fragile, OnlineCargoPhase.Dropped, 2), Is.False);
        Assert.That(OnlineCargoRules.CanDamage(OnlineCargoKind.Heavy, OnlineCargoPhase.Carried, 8), Is.False);
        Assert.That(OnlineCargoRules.CanDamage(OnlineCargoKind.Fragile, OnlineCargoPhase.Dropped, float.NaN), Is.False);
        Assert.That(OnlineCargoRules.CanDamage(OnlineCargoKind.Fragile, OnlineCargoPhase.Dropped, float.PositiveInfinity), Is.False);
    }
}
