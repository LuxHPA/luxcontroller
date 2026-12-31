// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;
using LuxHPA.Api;
using LuxHPA.Design.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Globalization;

namespace LuxController.Server.Tests;

/// <summary>
/// The player a browser commands
/// </summary>
public sealed class BrowserSessionTests
{
    #region Public methods

    /// <summary>
    /// The player kept by the browser is told missing while the music server does not list it, and is found again under
    /// another id of the music server; what LuxDSP tells is put in the language of the browser
    /// </summary>
    [Fact]
    public async Task FindsThePlayerKept()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await using AsyncServiceScope circuit = controller.Services.CreateAsyncScope();
        BrowserSession session = circuit.ServiceProvider.GetRequiredService<BrowserSession>();
        Lock dispatcher = new Lock();
        string? cause = null;
        session.Changed += () => cause = session.Cause;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("it-IT");
        session.Start(new KeptChoices("luxplayer-1", "Old name", "artists"), action =>
        {
            lock (dispatcher)
                action();
            return Task.CompletedTask;
        });
        await TestController.UntilAsync(() => session.Player is { Live: true, Snapshot: not null });
        Assert.Equal(("kitchen", "Kitchen", SessionProblem.None), (session.MusicPlayerId, session.PlayerName, session.Problem));

        await luxDsp.SendPlayersAsync();
        await TestController.UntilAsync(() => session.Problem == SessionProblem.PlayerMissing);
        Assert.Equal((null, "Kitchen", "Kitchen non compare su Music"), (session.Player, session.PlayerName, cause));

        await luxDsp.SendPlayersAsync(FakeLuxDsp.Kitchen("zone-2"));
        await TestController.UntilAsync(() => session.Player is { Live: true, Snapshot.Player.Id: "zone-2" });
        Assert.Equal(SessionProblem.None, session.Problem);

        await luxDsp.SendControlAsync(ControlState.Connecting);
        await TestController.UntilAsync(() => session.Problem == SessionProblem.Connecting);
        Assert.Equal("Connessione al server musicale…", cause);
    }

    /// <summary>
    /// A track the player chosen could not play shows in a snackbar, in the language of the browser
    /// </summary>
    [Fact]
    public async Task ShowsTheTracksThatFail()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await using AsyncServiceScope circuit = controller.Services.CreateAsyncScope();
        BrowserSession session = circuit.ServiceProvider.GetRequiredService<BrowserSession>();
        Toasts toasts = circuit.ServiceProvider.GetRequiredService<Toasts>();
        session.TrackFailed += circuit.ServiceProvider.GetRequiredService<MusicCommands>().ShowTrackFailure;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("it-IT");
        session.Start(new KeptChoices("luxplayer-1", "Kitchen", "artists"), action =>
        {
            action();
            return Task.CompletedTask;
        });
        await TestController.UntilAsync(() => session.Player is { Live: true, Snapshot: not null });

        await luxDsp.SendAsync("kitchen", PlayState.Loading, new FailedTrack(1, "So What"));

        await TestController.UntilAsync(() => toasts.Current is not null);
        Assert.Equal((ToastKind.Error, "Impossibile riprodurre: So What"), (toasts.Current!.Kind, toasts.Current.Title));
    }

    /// <summary>
    /// A change that reaches the dispatcher after the end of the circuit watches no player
    /// </summary>
    [Fact]
    public async Task WatchesNothingOnceTheCircuitEnded()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await using AsyncServiceScope circuit = controller.Services.CreateAsyncScope();
        BrowserSession session = circuit.ServiceProvider.GetRequiredService<BrowserSession>();
        ConcurrentQueue<Action> dispatcher = new ConcurrentQueue<Action>();
        session.Start(new KeptChoices("luxplayer-1", "Kitchen", "artists"), action =>
        {
            dispatcher.Enqueue(action);
            return Task.CompletedTask;
        });
        await TestController.UntilAsync(() =>
        {
            while (dispatcher.TryDequeue(out Action? action))
                action();
            return session.Player is { Live: true, Snapshot: not null };
        });

        await luxDsp.SendPlayersAsync(FakeLuxDsp.Kitchen("zone-2"));
        await TestController.UntilAsync(() => controller.Players.Players is [{ Id: "zone-2" }] && !dispatcher.IsEmpty);
        session.Dispose();
        foreach (Action action in dispatcher)
            action();

        Assert.Equal("kitchen", session.MusicPlayerId);
        await TestController.UntilAsync(() => luxDsp.Followed.Values.All(string.IsNullOrEmpty));
    }

    #endregion
}
