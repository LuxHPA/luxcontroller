// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Components;
using LuxController.Ui.Services;
using LuxHPA.Api;
using LuxHPA.Api.Presentation;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;

namespace LuxController.Server.Tests;

/// <summary>
/// The volume bar of the player a browser commands
/// </summary>
public sealed class PlayerVolumeBarTests : IAsyncLifetime
{
    #region Fields

    /// <summary>
    /// The LuxDSP that takes the commands
    /// </summary>
    private FakeLuxDsp _luxDsp = default!;

    /// <summary>
    /// The controller
    /// </summary>
    private TestController _controller = default!;

    /// <summary>
    /// The circuit of the browser
    /// </summary>
    private AsyncServiceScope _circuit;

    /// <summary>
    /// The page with the bar
    /// </summary>
    private ComponentPage _page = default!;

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public async Task InitializeAsync()
    {
        this._luxDsp = await FakeLuxDsp.StartAsync();
        this._controller = await TestController.StartAsync(this._luxDsp.Address);
        this._circuit = this._controller.Services.CreateAsyncScope();
        this._page = new ComponentPage(this._circuit.ServiceProvider);
        BrowserSession session = this._circuit.ServiceProvider.GetRequiredService<BrowserSession>();
        session.Start(new KeptChoices("luxplayer-1", "Kitchen", "artists"),
            action => this._page.Dispatcher.InvokeAsync(action));
        await TestController.UntilAsync(() => session.Player is { Live: true });
    }

    /// <inheritdoc/>
    public async Task DisposeAsync()
    {
        await this._page.DisposeAsync();
        await this._circuit.DisposeAsync();
        await this._controller.DisposeAsync();
        await this._luxDsp.DisposeAsync();
    }

    /// <summary>
    /// The level under the pointer shows while the slider moves, whatever the player tells meanwhile on the same scale,
    /// and is sent where the slider is left
    /// </summary>
    [Fact]
    public async Task SendsTheLevelTheSliderIsLeftOn()
    {
        await this.DrawAsync(101, 0);
        Func<EventArgs, Task> move = await this._page.EventAsync("oninput");
        Func<EventArgs, Task> release = await this._page.EventAsync("onchange");

        await move(At(15));
        await this.DrawAsync(101, 3);
        Assert.Equal(("15", Formats.VolumeLabel(-85)),
            (await this._page.ReadAsync("data-value"), await this._page.ReadAsync("aria-valuetext")));
        await release(At(16));

        Assert.Equal([("kitchen", new PlayerCommand.SetVolume(-84))], this._luxDsp.Commands);
        Assert.Equal("3", await this._page.ReadAsync("data-value"));
    }

    /// <summary>
    /// The scale changes under the pointer: the bar goes to the volume of now, on a slider of its own, and where the
    /// pointer was left is sent to nobody
    /// </summary>
    /// <param name="levels">The levels of the other scale</param>
    [Theory]
    [InlineData(16)]
    [InlineData(10)]
    [InlineData(201)]
    public async Task DropsTheGestureWhenTheScaleChanges(int levels)
    {
        await this.DrawAsync(101, 0);
        Func<EventArgs, Task> move = await this._page.EventAsync("oninput");
        Func<EventArgs, Task> release = await this._page.EventAsync("onchange");
        await move(At(15));

        await this.DrawAsync(levels, 0);
        Assert.Equal("0", await this._page.ReadAsync("data-value"));
        await move(At(15));
        await release(At(15));
        Assert.Equal("0", await this._page.ReadAsync("data-value"));
        Assert.Empty(this._luxDsp.Commands);

        await (await this._page.EventAsync("onchange"))(At(1));
        Assert.Equal([("kitchen", new PlayerCommand.SetVolume(2 - levels))], this._luxDsp.Commands);
    }

    /// <summary>
    /// The scale changes while a level is on its way: the slider of now follows the volume, also once the level is
    /// taken
    /// </summary>
    [Fact]
    public async Task FollowsTheVolumeWhenTheScaleChangesWhileALevelIsSent()
    {
        TaskCompletionSource taken = new TaskCompletionSource();
        this._luxDsp.Commanding = taken.Task;
        await this.DrawAsync(101, 0);
        Task released = (await this._page.EventAsync("onchange"))(At(15));

        await this.DrawAsync(10, 2);
        Assert.Equal("2", await this._page.ReadAsync("data-value"));
        taken.SetResult();
        await released;

        Assert.Equal("2", await this._page.ReadAsync("data-value"));
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Draws the bar of a player with levels one dB apart up to 0 dB
    /// </summary>
    /// <param name="levels">How many they are</param>
    /// <param name="position">The position of the volume among them</param>
    private Task DrawAsync(int levels, int position)
    {
        List<double?> scale = [.. Enumerable.Range(1 - levels, levels).Select(level => (double?)level)];

        return this._page.DrawAsync<PlayerVolumeBar>(new Dictionary<string, object?>
        {
            [nameof(PlayerVolumeBar.Volume)] = new PlayerVolume(VolumeKind.Absolute, scale[position], scale, false),
        });
    }

    /// <summary>
    /// The event of a slider at a position
    /// </summary>
    /// <param name="position">The position</param>
    /// <returns>The event</returns>
    private static ChangeEventArgs At(int position) =>
        new ChangeEventArgs { Value = position.ToString(CultureInfo.InvariantCulture) };

    #endregion
}
