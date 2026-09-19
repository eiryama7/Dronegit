using System.Collections.Generic;
using DroneExpress.Online;
using NUnit.Framework;
using UnityEngine;

public sealed class OnlineMatchRulesTests
{
    [Test]
    public void RegulationTieEntersOvertime()
    {
        Assert.That(OnlineMatchRules.ShouldFinishRegulation(200, 200), Is.False);
        Assert.That(OnlineMatchRules.ResolveWinner(200, 200), Is.EqualTo(-1));
    }

    [Test]
    public void RegulationWinnerUsesHigherDeliveryScore()
    {
        Assert.That(OnlineMatchRules.ShouldFinishRegulation(300, 200), Is.True);
        Assert.That(OnlineMatchRules.ResolveWinner(300, 200), Is.EqualTo(0));
        Assert.That(OnlineMatchRules.ResolveWinner(100, 400), Is.EqualTo(1));
    }

    [Test]
    public void RespawnSelectionAvoidsPlayersCargoAndPreviousPoint()
    {
        var candidates = new List<Vector3>
        {
            Vector3.zero,
            new(20f, 0f, 0f),
            new(40f, 0f, 0f),
            new(60f, 0f, 0f)
        };
        var players = new List<Vector3> { new(20f, 0f, 0f) };
        var cargo = new List<Vector3> { new(40f, 0f, 0f) };

        var selected = OnlineMatchRules.SelectRespawnPoint(candidates, players, cargo, 0, 10f, 10f, 42);

        Assert.That(selected, Is.EqualTo(3));
    }
}
