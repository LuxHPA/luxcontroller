// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Link;
using LuxHPA.Api;

namespace LuxController.Server.Tests;

/// <summary>
/// The link to LuxDSP: its address, its search and its session
/// </summary>
public sealed class LuxDspLinkTests
{
    #region Public methods

    /// <summary>
    /// The only LuxDSP of the network is linked to, none or several are told, and one that comes back at another address
    /// is followed there
    /// </summary>
    [Fact]
    public async Task FindsTheOnlyLuxDspOfTheNetwork()
    {
        await using FakeLuxDsp first = await FakeLuxDsp.StartAsync();
        await using FakeLuxDsp second = await FakeLuxDsp.StartAsync();
        List<Uri> network = [first.Address, second.Address];
        await using TestController controller = await TestController.StartAsync(network: network);
        await TestController.UntilAsync(() => controller.Link.Current.State == LinkState.Several);
        Assert.Equal((0, 0), (first.Logins, second.Logins));

        network.Remove(second.Address);
        await TestController.UntilAsync(() => controller.Players.Live);
        Assert.Equal(first.Address, controller.Link.Current.Client!.Address);

        network[0] = second.Address;
        await first.DisposeAsync();
        await TestController.UntilAsync(() => controller.Link.Current.Client?.Address == second.Address && controller.Players.Live);

        network.Clear();
        controller.Link.Choose(null);
        await TestController.UntilAsync(() => controller.Link.Current.State == LinkState.NotFound);
    }

    /// <summary>
    /// The address chosen in the settings takes the place of the one of the environment, also after a restart
    /// </summary>
    [Fact]
    public async Task KeepsTheAddressChosen()
    {
        await using FakeLuxDsp environment = await FakeLuxDsp.StartAsync();
        await using FakeLuxDsp chosen = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(environment.Address);
        await TestController.UntilAsync(() => controller.Link.Current.Client?.Address == environment.Address);

        controller.Link.Choose(chosen.Address);
        await TestController.UntilAsync(() => controller.Link.Current.Client?.Address == chosen.Address);

        DirectoryInfo copy = Directory.CreateTempSubdirectory("luxcontroller-");
        File.Copy(Path.Combine(controller.DataDirectory, "settings.json"), Path.Combine(copy.FullName, "settings.json"));
        await using TestController restarted = await TestController.StartAsync(environment.Address, dataDirectory: copy.FullName);
        Assert.Equal(chosen.Address, restarted.Link.Chosen);
    }

    /// <summary>
    /// The requests refused together for a session LuxDSP forgot open one new session and are answered on it
    /// </summary>
    [Fact]
    public async Task RenewsTheSessionOnce()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await TestController.UntilAsync(() => controller.Link.Current.State == LinkState.Open);
        LuxDspClient client = controller.Link.Current.Client!;

        luxDsp.Sessions.Clear();
        ControlInfo[] answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.InfoAsync(CancellationToken.None)));

        Assert.All(answers, info => Assert.Equal("LMS", info.MusicServerName));
        Assert.Equal(2, luxDsp.Logins);
    }

    /// <summary>
    /// A LuxDSP that asks for a sign-in receives none: it would count it among the wrong ones
    /// </summary>
    [Fact]
    public async Task SendsNoLoginThroughAProxy()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync(loginRequired: true);
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);

        await TestController.UntilAsync(() => controller.Link.Current.State == LinkState.LoginNeeded);

        Assert.Equal(0, luxDsp.Logins);
    }

    #endregion
}
