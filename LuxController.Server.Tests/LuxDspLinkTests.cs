// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Link;
using LuxController.Ui.Services;

namespace LuxController.Server.Tests;

/// <summary>
/// The link to LuxDSP: its address and its search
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
    /// A LuxDSP that asks for a sign-in after the link opened is told so and asked no more, with a player watched too;
    /// the same address chosen again is asked once more, and another address is linked to
    /// </summary>
    /// <param name="chosen">Its address is of the settings; otherwise it was found on the network</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StopsAtTheSignInAskedAfterTheLinkOpened(bool chosen)
    {
        FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        string address = luxDsp.Address.AbsoluteUri;
        List<Uri> network = [luxDsp.Address];
        await using TestController controller = await TestController.StartAsync(
            chosen ? luxDsp.Address : null, network);
        using IPlayerWatch watch = controller.Players.Watch("kitchen", () => { }, _ => { });
        await TestController.UntilAsync(() => controller.Players.Live && watch.Current.Live);

        await luxDsp.DisposeAsync();
        await using FakeLuxDsp restarted = await FakeLuxDsp.StartAsync(address, loginRequired: true);
        await TestController.UntilAsync(() => controller.Link.Current.State == LinkState.LoginNeeded);
        Assert.Equal((false, 0), (controller.Players.Live, restarted.Logins));

        int openings = restarted.Openings;
        await Task.Delay(TimeSpan.FromSeconds(4));
        Assert.Equal((LinkState.LoginNeeded, openings), (controller.Link.Current.State, restarted.Openings));

        if (chosen)
        {
            controller.Link.Choose(restarted.Address);
            await TestController.UntilAsync(() =>
                controller.Link.Current.State == LinkState.LoginNeeded && restarted.Openings > openings);
        }

        await using FakeLuxDsp other = await FakeLuxDsp.StartAsync();
        network[0] = other.Address;
        if (chosen)
            controller.Link.Choose(other.Address);
        await TestController.UntilAsync(() =>
            controller.Link.Current.Client?.Address == other.Address && controller.Players.Live && watch.Current.Live);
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

    #endregion
}
