// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;
using LuxHPA.Api;
using Microsoft.Extensions.DependencyInjection;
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
    }

    #endregion
}
