using System.Collections.Generic;
using DroneExpress.Online;
using NUnit.Framework;
using UnityEngine;

public sealed class OnlineMatchRulesTests
{
    [Test]
    public void SpawnSelectionVariesAndNeverChoosesPreviousWhenAlternativesAreSafe()
    {
        var points = new[] { Vector3.zero, Vector3.right * 20, Vector3.right * 40, Vector3.right * 60 };
        var chosen = new HashSet<int>();
        for (int seed = 0; seed < 100; seed++)
        {
            int index = OnlineMatchRules.SelectRespawnPoint(points, null, null, 0, 14, 3, seed);
            Assert.That(index, Is.InRange(1, 3));
            chosen.Add(index);
        }
        Assert.That(chosen.Count, Is.EqualTo(3), "not always the first available point");
    }

    [Test]
    public void BlockedSpawnNeverOverlapsExistingCargoEvenAfterRelaxation()
    {
        var points = new[] { Vector3.zero, Vector3.right * 20 };
        Assert.That(OnlineMatchRules.SelectRespawnPoint(points, points, points, 0, 14, 7, 5), Is.EqualTo(-1));
        Assert.That(OnlineMatchRules.SelectRespawnPoint(points, points, new[] { points[1] }, 0, 14, 7, 5), Is.EqualTo(0));
    }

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
