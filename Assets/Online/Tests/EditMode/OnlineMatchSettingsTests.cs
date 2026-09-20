using DroneExpress.Online;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;

public sealed class OnlineMatchSettingsTests
{
    [Test]
    public void DefaultsPreserveExistingRules()
    {
        var settings = OnlineMatchSettings.Default;
        Assert.That(settings.MatchSeconds, Is.EqualTo(OnlineMatchRules.MatchSeconds));
        Assert.That(settings.MaxHp, Is.EqualTo(OnlineMatchRules.MaxHp));
        Assert.That(settings.OvertimeSeconds, Is.EqualTo(OnlineMatchRules.OvertimeSeconds));
        Assert.That(settings.RespawnSeconds, Is.EqualTo(OnlineMatchRules.RespawnSeconds));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("60,7,0")]
    [TestCase("bad,7,0,2")]
    public void InvalidRoomPropertiesUseSafeDefaults(string value) =>
        Assert.That(OnlineMatchSettings.Decode(value), Is.EqualTo(OnlineMatchSettings.Default));

    [Test]
    public void SettingsClampAndRoundTrip()
    {
        Assert.That(OnlineMatchSettings.Decode("-20,0,-1,0").Encode(), Is.EqualTo("60,1,0,1"));
        Assert.That(OnlineMatchSettings.Decode("9999,99,999,99").Encode(), Is.EqualTo("600,10,180,10"));
        var settings = OnlineMatchSettings.Decode("300,7,0,2");
        Assert.That(OnlineMatchSettings.Decode(settings.Encode()), Is.EqualTo(settings));
        Assert.That(settings.Summary, Does.Contain("5分").And.Contain("HP 7").And.Contain("なし"));
    }

    [Test]
    public void ReadyOnlyAppliesToTheExactSettingsRevision()
    {
        const string first = "revision1:180,3,60,5", second = "revision2:180,3,60,5";
        Assert.That(OnlineMatchSettings.IsReadyForRules(first, first), Is.True);
        Assert.That(OnlineMatchSettings.IsReadyForRules(first, second), Is.False, "Returning to old values must still require confirmation");
        Assert.That(OnlineMatchSettings.IsReadyForRules("1", first), Is.False);
        Assert.That(OnlineMatchSettings.IsReadyForRules(null, null), Is.False);
        Assert.That(OnlineMatchSettings.IsReadyForRules("", ""), Is.False);
    }

    [Test]
    public void AllSettingsSurviveNetworkSerialization()
    {
        var settings = OnlineMatchSettings.Decode("300,7,0,2");
        using var writer = new FastBufferWriter(64, Allocator.Temp);
        writer.WriteNetworkSerializable(settings);
        using var reader = new FastBufferReader(writer, Allocator.Temp);
        reader.ReadNetworkSerializable(out OnlineMatchSettings received);
        Assert.That(received, Is.EqualTo(settings));
    }

    [TestCase(0, 0, "あなたの勝利！")]
    [TestCase(1, 1, "あなたの勝利！")]
    [TestCase(0, 1, "敗北")]
    [TestCase(1, 0, "敗北")]
    [TestCase(-1, 0, "引き分け")]
    [TestCase(-1, 1, "引き分け")]
    public void ResultIsRelativeToLocalPlayer(int winner, int local, string title) =>
        Assert.That(OnlineMatchControls.ResultTitle(winner, local), Is.EqualTo(title));
}
