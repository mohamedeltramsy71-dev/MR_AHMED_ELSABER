using LmsPlatform.API.Hubs;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class PresenceTrackerTests
{
    [Fact]
    public void FirstConnection_ReportsOnline_SecondDoesNot()
    {
        var p = new PresenceTracker();

        Assert.True(p.UserConnected(1));
        Assert.False(p.UserConnected(1));
        Assert.True(p.IsOnline(1));
    }

    [Fact]
    public void UserStaysOnline_UntilLastConnectionCloses()
    {
        var p = new PresenceTracker();
        p.UserConnected(1);
        p.UserConnected(1);

        Assert.False(p.UserDisconnected(1));   // لسه فيه تبويب مفتوح
        Assert.True(p.IsOnline(1));

        Assert.True(p.UserDisconnected(1));    // آخر تبويب
        Assert.False(p.IsOnline(1));
    }

    [Fact]
    public void Disconnect_OfUnknownUser_IsHarmless()
    {
        var p = new PresenceTracker();

        Assert.False(p.UserDisconnected(99));
        Assert.False(p.IsOnline(99));
    }

    [Fact]
    public void Users_AreIndependent()
    {
        var p = new PresenceTracker();
        p.UserConnected(1);

        Assert.False(p.IsOnline(2));
        Assert.True(p.UserConnected(2));
    }

    [Fact]
    public void ReconnectAfterOffline_ReportsOnlineAgain()
    {
        var p = new PresenceTracker();
        p.UserConnected(1);
        p.UserDisconnected(1);

        Assert.True(p.UserConnected(1));
    }

    [Fact]
    public async Task ConcurrentConnectAndDisconnect_EndsOffline()
    {
        var p = new PresenceTracker();

        await Task.WhenAll(Enumerable.Range(0, 200).Select(_ => Task.Run(() => p.UserConnected(1))));
        await Task.WhenAll(Enumerable.Range(0, 200).Select(_ => Task.Run(() => p.UserDisconnected(1))));

        Assert.False(p.IsOnline(1));
    }
}