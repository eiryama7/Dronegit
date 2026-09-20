using DroneExpress.Online;
using NUnit.Framework;

public sealed class OnlineCombatRulesTests
{
    [TestCase(OnlineCargoPhase.Spawned, -1, false)]
    [TestCase(OnlineCargoPhase.Carried, 0, false)]
    [TestCase(OnlineCargoPhase.Carried, 1, false)]
    [TestCase(OnlineCargoPhase.Carried, -1, false)]
    [TestCase(OnlineCargoPhase.Dropped, 0, false)]
    [TestCase(OnlineCargoPhase.Dropped, -1, true)]
    [TestCase(OnlineCargoPhase.Delivered, -1, false)]
    public void OnlyReleasedCargoMayScore(OnlineCargoPhase phase, int carrier, bool expected) =>
        Assert.That(OnlineCargo.CanDeliverState(phase, carrier), Is.EqualTo(expected));

    [Test]
    public void RespawnCountdownUsesServerDeadlineAndNeverGoesNegative()
    {
        Assert.That(OnlinePlayerController.SecondsRemaining(105, 100), Is.EqualTo(5));
        Assert.That(OnlinePlayerController.SecondsRemaining(105, 104.75), Is.EqualTo(.25f));
        Assert.That(OnlinePlayerController.SecondsRemaining(105, 106), Is.Zero);
        Assert.That(OnlineMatchRules.HitMoveScale, Is.InRange(.25f, .75f));
        Assert.That(OnlineMatchRules.FireCooldownSeconds, Is.GreaterThanOrEqualTo(OnlineMatchRules.DamageCooldownSeconds));
    }
}
