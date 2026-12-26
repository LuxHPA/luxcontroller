// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Configuration;
using LuxController.Server.Link;
using LuxController.Server.Live;
using LuxHPA.Protocol;
using LuxHPA.Protocol.Discovery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;

namespace LuxController.Server.Tests;

/// <summary>
/// A LuxController on the loopback interface, with a data folder of its own and the LuxDSP servers a test puts on its
/// network
/// </summary>
internal sealed class TestController : IAsyncDisposable
{
    #region Constants

    /// <summary>
    /// The header that carries the address a request comes from
    /// </summary>
    public const string PeerHeader = "Test-Peer";

    #endregion

    #region Static fields

    /// <summary>
    /// The longest wait for a state, over the pause between two searches and the first attempts
    /// </summary>
    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(20);

    #endregion

    #region Fields

    /// <summary>
    /// The host
    /// </summary>
    private readonly WebApplication _app;

    #endregion

    #region Constructor

    /// <summary>
    /// Builds a controller
    /// </summary>
    /// <param name="luxDsp">The address of the environment</param>
    /// <param name="network">The LuxDSP servers of the network</param>
    /// <param name="dataDirectory">The data folder</param>
    private TestController(Uri? luxDsp, List<Uri> network, string dataDirectory)
    {
        this.DataDirectory = dataDirectory;
        StartupConfig config = new StartupConfig { Bind = new IPEndPoint(IPAddress.Loopback, 0), DataDirectory = dataDirectory, LuxDsp = luxDsp };
        WebApplicationBuilder builder = ControllerHost.CreateBuilder([], config, (_, _) => network.ConvertAll(address => new DiscoveredServer(
            new DiscoverAnswer(address.Authority, ProtocolVersion.Current, null, (ushort)address.Port), address.Host)));
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IStartupFilter, PeerFilter>();
        this._app = ControllerHost.Build(builder);
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Starts a controller
    /// </summary>
    /// <param name="luxDsp">The address of the environment</param>
    /// <param name="network">The LuxDSP servers of the network, which the test can change</param>
    /// <param name="dataDirectory">The data folder of a controller before; a new one by default</param>
    /// <returns>The controller</returns>
    public static async Task<TestController> StartAsync(Uri? luxDsp = null, List<Uri>? network = null, string? dataDirectory = null)
    {
        TestController controller = new TestController(luxDsp, network ?? [], dataDirectory ?? Directory.CreateTempSubdirectory("luxcontroller-").FullName);
        await controller._app.StartAsync();
        controller.Http.BaseAddress = new Uri(controller._app.Urls.Single());
        return controller;
    }

    /// <summary>
    /// Waits for a state
    /// </summary>
    /// <param name="reached">Whether the state is there</param>
    public static async Task UntilAsync(Func<bool> reached)
    {
        using CancellationTokenSource patience = new CancellationTokenSource(s_patience);
        while (!reached())
            await Task.Delay(20, patience.Token);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        this.Http.Dispose();
        await this._app.DisposeAsync();
        Directory.Delete(this.DataDirectory, true);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The link to LuxDSP
    /// </summary>
    public LuxDspLink Link => this._app.Services.GetRequiredService<LuxDspLink>();

    /// <summary>
    /// The live connections
    /// </summary>
    public PlayerHub Players => this._app.Services.GetRequiredService<PlayerHub>();

    /// <summary>
    /// The services
    /// </summary>
    public IServiceProvider Services => this._app.Services;

    /// <summary>
    /// The data folder
    /// </summary>
    public string DataDirectory { get; }

    /// <summary>
    /// A browser
    /// </summary>
    public HttpClient Http { get; } = new HttpClient();

    #endregion

    #region Nested classes

    /// <summary>
    /// Gives a request the address of <see cref="PeerHeader"/>, before the server sees it
    /// </summary>
    private sealed class PeerFilter : IStartupFilter
    {
        /// <inheritdoc/>
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, pass) =>
            {
                if (context.Request.Headers.TryGetValue(PeerHeader, out Microsoft.Extensions.Primitives.StringValues peer))
                    context.Connection.RemoteIpAddress = IPAddress.Parse(peer.ToString());
                return pass(context);
            });
            next(app);
        };
    }

    #endregion
}
