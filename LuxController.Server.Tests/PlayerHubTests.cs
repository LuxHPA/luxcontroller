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
        IPlayerWatch first = controller.Players.Watch("kitchen", () => { });
        IPlayerWatch second = controller.Players.Watch("kitchen", () => { });
        await TestController.UntilAsync(() => controller.Players.Live && first.Current.Live);
        Assert.Equal("Kitchen", Assert.Single(controller.Players.Players).Name);
        Assert.Equal(["", "kitchen"], luxDsp.Followed.Values.Order());

        await luxDsp.SendAsync("kitchen", PlayState.Playing);
        await TestController.UntilAsync(() => first.Current.Snapshot?.Player.State == PlayState.Playing);
        Assert.Same(first.Current, second.Current);

        first.Dispose();
        first = controller.Players.Watch("study", () => { });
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
        IPlayerWatch watch = controller.Players.Watch("kitchen", () => { });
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
    /// What the music server offers is there while it is connected, and asked again each time it connects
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
    }

    #endregion
}
