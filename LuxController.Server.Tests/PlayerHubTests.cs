// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;
using LuxHPA.Api;

namespace LuxController.Server.Tests;

/// <summary>
/// The connections the browsers share
/// </summary>
public sealed class PlayerHubTests
{
    #region Public methods

    /// <summary>
    /// Two browsers on a player share its connection, which closes with the last of them; another player has its own
    /// </summary>
    [Fact]
    public async Task SharesTheConnectionOfAPlayer()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        IPlayerWatch first = controller.Players.Watch("kitchen", () => { }, _ => { });
        IPlayerWatch second = controller.Players.Watch("kitchen", () => { }, _ => { });
        await TestController.UntilAsync(() => controller.Players.Live && first.Current.Live);
        Assert.Equal("Kitchen", Assert.Single(controller.Players.Players).Name);
        Assert.Equal(["", "kitchen"], luxDsp.Followed.Values.Order());

        await luxDsp.SendAsync("kitchen", PlayState.Playing);
        await TestController.UntilAsync(() => first.Current.Snapshot?.Player.State == PlayState.Playing);
        Assert.Same(first.Current, second.Current);

        first.Dispose();
        first = controller.Players.Watch("study", () => { }, _ => { });
        await TestController.UntilAsync(() => first.Current.Live);
        Assert.Equal(["", "kitchen", "study"], luxDsp.Followed.Values.Order());

        second.Dispose();
        await TestController.UntilAsync(() => luxDsp.Followed.Count == 2);
        Assert.Equal(["", "study"], luxDsp.Followed.Values.Order());
    }

    /// <summary>
    /// A LuxDSP that restarts without the session, and counts its revisions from the start, is followed again; the last
    /// state stays meanwhile
    /// </summary>
    [Fact]
    public async Task FollowsAgainAfterARestart()
    {
        FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        string address = luxDsp.Address.AbsoluteUri;
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        IPlayerWatch watch = controller.Players.Watch("kitchen", () => { }, _ => { });
        await TestController.UntilAsync(() => controller.Players.Live && watch.Current.Live);
        for (int sent = 0; sent < 20; sent++)
            await luxDsp.SendAsync("kitchen", PlayState.Playing);
        await TestController.UntilAsync(() => watch.Current.Snapshot?.Player.State == PlayState.Playing);

        await luxDsp.DisposeAsync();
        await TestController.UntilAsync(() => !controller.Players.Live && !watch.Current.Live);
        Assert.NotNull(watch.Current.Snapshot);
        Assert.Single(controller.Players.Players);

        await using FakeLuxDsp restarted = await FakeLuxDsp.StartAsync(address);
        await TestController.UntilAsync(() => controller.Players.Live && watch.Current.Live);
        Assert.Equal(PlayState.Stopped, watch.Current.Snapshot?.Player.State);
        Assert.Equal(1, restarted.Logins);
    }

    /// <summary>
    /// What the music server offers is there while it is connected, and asked again each time it connects and when the
    /// settings change while it is connected; the last answer stays until the new one, also after a failure, which has
    /// the request made again by itself, and goes at once when the settings name another music server
    /// </summary>
    [Fact]
    public async Task AsksWhatTheMusicServerOffers()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await TestController.UntilAsync(() => controller.Players.Info is not null);
        Assert.Equal((true, false), (controller.Players.Info!.Services, controller.Players.Info.Radio));

        await luxDsp.SendControlAsync(ControlState.Unreachable);
        await TestController.UntilAsync(() => controller.Players.Control == ControlState.Unreachable);
        Assert.Null(controller.Players.Info);

        await luxDsp.SendControlAsync(ControlState.Connected);
        await TestController.UntilAsync(() => controller.Players.Info is not null);

        ControlInfo last = controller.Players.Info!;
        TaskCompletionSource asked = new TaskCompletionSource();
        luxDsp.Informing = asked.Task;
        int told = 0;
        controller.Players.Changed += () => told++;
        await luxDsp.SendControlAsync(ControlState.Connected, 1);
        await TestController.UntilAsync(() => told == 1);
        Assert.Same(last, controller.Players.Info);
        luxDsp.MusicServerName = "Renamed";
        int asks = luxDsp.Asks;
        asked.SetException(new InvalidOperationException());
        await TestController.UntilAsync(() => luxDsp.Asks > asks);
        Assert.Same(last, controller.Players.Info);
        luxDsp.Informing = Task.CompletedTask;
        await TestController.UntilAsync(() => controller.Players.Info?.MusicServerName == "Renamed");

        luxDsp.Informing = new TaskCompletionSource().Task;
        await luxDsp.SendControlAsync(ControlState.Connected, 2,
            new SourceSettings.Plex("http://other:32400", null, []));
        await TestController.UntilAsync(() => controller.Players.Info is null);
        Assert.Equal(ControlState.Connected, controller.Players.Control);
    }

    /// <summary>
    /// A reading that fails on a connection that stays open is made again: the list of the players, and the player
    /// followed
    /// </summary>
    [Fact]
    public async Task ReadsAgainAfterAFailure()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        luxDsp.Listing = Task.FromException(new InvalidOperationException());
        luxDsp.Following = Task.FromException(new InvalidOperationException());
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        using IPlayerWatch watch = controller.Players.Watch("kitchen", () => { }, _ => { });
        await TestController.UntilAsync(() => controller.Players.Info is not null && luxDsp.Followed.Count == 2);
        await Task.Delay(500);
        Assert.Equal((false, false), (controller.Players.Live, watch.Current.Live));

        luxDsp.Listing = Task.CompletedTask;
        luxDsp.Following = Task.CompletedTask;
        await TestController.UntilAsync(() => controller.Players.Live && watch.Current.Live);
        Assert.Equal(1, luxDsp.Logins);
    }

    /// <summary>
    /// How LuxDSP plays is read while a page shows it, also from a LuxDSP that restarted, and forgotten with the last page
    /// </summary>
    [Fact]
    public async Task ReadsHowLuxDspPlaysWhileAPageShowsIt()
    {
        FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        string address = luxDsp.Address.AbsoluteUri;
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await TestController.UntilAsync(() => controller.Players.Info is not null);
        Assert.Empty(controller.Players.Statuses);

        IDisposable first = controller.Players.WatchStatuses(() => { });
        IDisposable second = controller.Players.WatchStatuses(() => { });
        await TestController.UntilAsync(() => controller.Players.Statuses.Count > 0);
        Assert.Equal("luxplayer-1", Assert.Single(controller.Players.Statuses).Id);
        first.Dispose();
        Assert.Single(controller.Players.Statuses);

        for (int sent = 0; sent < 20; sent++)
            await luxDsp.SendControlAsync(ControlState.Connected);
        await luxDsp.DisposeAsync();
        await TestController.UntilAsync(() => !controller.Players.Live);
        int told = 0;
        IDisposable third = controller.Players.WatchStatuses(() => told++);
        await using FakeLuxDsp restarted = await FakeLuxDsp.StartAsync(address);
        await TestController.UntilAsync(() => controller.Players.Live && told > 0);

        second.Dispose();
        third.Dispose();
        Assert.Empty(controller.Players.Statuses);
    }

    /// <summary>
    /// How LuxDSP plays reaches a page that opens while the connection still reads the list of the players
    /// </summary>
    [Fact]
    public async Task ReadsHowLuxDspPlaysForAPageThatComesWhileItConnects()
    {
        TaskCompletionSource listed = new TaskCompletionSource();
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        luxDsp.Listing = listed.Task;
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await TestController.UntilAsync(() => controller.Players.Info is not null);

        using IDisposable watch = controller.Players.WatchStatuses(() => { });
        listed.SetResult();
        await TestController.UntilAsync(() => controller.Players.Statuses.Count > 0);
    }

    #endregion
}
