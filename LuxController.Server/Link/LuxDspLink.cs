// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Configuration;
using LuxController.Ui.Services;
using LuxHPA.Api.Client;
using LuxHPA.Protocol.Discovery;
using LuxHPA.Web.Hosting;

namespace LuxController.Server.Link;

/// <summary>
/// The link of this server to its one LuxDSP, at the address of the settings or found on the network when it is the only
/// one there. It tries until LuxDSP answers; from then on the client and the live connections come back by
/// themselves. A LuxDSP that asks for a sign-in stops the link until the settings are saved again. The link looks for a LuxDSP
/// found on the network when it no longer answers at its address
/// </summary>
public sealed class LuxDspLink : BackgroundService, ILuxDspLink
{
    #region Static fields

    /// <summary>
    /// The pause between two searches on the network, and between two looks at an open link
    /// </summary>
    private static readonly TimeSpan s_searchPause = TimeSpan.FromSeconds(5);

    #endregion

    #region Fields

    /// <summary>
    /// The file of the settings
    /// </summary>
    private readonly string _file;

    /// <summary>
    /// The search of the LuxDSP servers of the network
    /// </summary>
    private readonly ServerSearch _search;

    /// <summary>
    /// The log of the clients
    /// </summary>
    private readonly ILogger<LuxDspClient> _clientLogger;

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger<LuxDspLink> _logger;

    /// <summary>
    /// The settings in force
    /// </summary>
    private volatile LinkSettings _settings;

    /// <summary>
    /// Stops the link to the address chosen before
    /// </summary>
    private volatile CancellationTokenSource _choice = new CancellationTokenSource();

    /// <summary>
    /// The players arrive from LuxDSP
    /// </summary>
    private volatile bool _live;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the link and reads its settings
    /// </summary>
    /// <param name="config">The configuration of the start</param>
    /// <param name="search">The search of the LuxDSP servers of the network</param>
    /// <param name="clientLogger">The log of the clients</param>
    /// <param name="logger">The log</param>
    public LuxDspLink(StartupConfig config, ServerSearch search, ILogger<LuxDspClient> clientLogger, ILogger<LuxDspLink> logger)
    {
        this._file = Path.Combine(config.DataDirectory, "settings.json");
        this._search = search;
        this._clientLogger = clientLogger;
        this._logger = logger;
        this._settings = DataFile.Read(this._file, new LinkSettings(config.LuxDsp));
    }

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public void Choose(Uri? address)
    {
        LinkSettings chosen = new LinkSettings(address);

        DataFile.Write(this._file, chosen);
        this._settings = chosen;
        this._choice.Cancel();
    }

    /// <summary>
    /// Takes whether the players arrive from LuxDSP: a LuxDSP found on the network is looked for again while they do not
    /// </summary>
    /// <param name="live">Whether they arrive</param>
    public void TellLive(bool live) => this._live = live;

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (true)
        {
            // The settings are read after their stop is in place, so that a choice made meanwhile is not missed
            CancellationTokenSource choice = new CancellationTokenSource();
            this._choice = choice;
            using CancellationTokenSource run = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, choice.Token);
            try
            {
                await this.LinkAsync(this._settings.LuxDsp, run.Token);
            }
            catch (OperationCanceledException)
            {
                if (stoppingToken.IsCancellationRequested || !choice.IsCancellationRequested)
                    throw;
            }
        }
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Links to a LuxDSP until the settings change
    /// </summary>
    /// <param name="chosen">The address of the settings, or <see langword="null"/> for the one found on the network</param>
    /// <param name="cancellationToken">Stops the link</param>
    /// <returns>A task that ends with the cancellation</returns>
    private async Task LinkAsync(Uri? chosen, CancellationToken cancellationToken)
    {
        LuxDspClient? client = null;
        long attempts = 0;

        this.Tell(new LinkStatus(LinkState.Connecting), chosen);
        while (true)
        {
            Uri? address = chosen ?? await this.FindAsync(cancellationToken);
            if (address is null)
            {
                await Task.Delay(s_searchPause, cancellationToken);
                continue;
            }

            // A client LuxDSP asked for a sign-in still holds the session it no longer takes
            if (client?.Address != address || client.LoginNeeded)
                client = new LuxDspClient(address, this._clientLogger);
            LinkState state = await client.ReplaceSessionAsync(null, cancellationToken) switch
            {
                SessionOutcome.Open => LinkState.Open,
                SessionOutcome.LoginNeeded => LinkState.LoginNeeded,
                _ => LinkState.Unreachable,
            };
            this.Tell(new LinkStatus(state, state == LinkState.Open ? client : null), address);
            if (state == LinkState.Unreachable)
            {
                await Task.Delay(LiveRetry.Delay(attempts++), cancellationToken);
                continue;
            }

            attempts = 0;
            await this.WatchAsync(client, chosen is null, cancellationToken);
        }
    }

    /// <summary>
    /// Looks for the only LuxDSP of the network, and tells why there is none to link to
    /// </summary>
    /// <param name="cancellationToken">Stops the search</param>
    /// <returns>Its address, or <see langword="null"/></returns>
    private async Task<Uri?> FindAsync(CancellationToken cancellationToken)
    {
        List<DiscoveredServer> found = await this.SearchAsync(cancellationToken);

        if (found.Count == 1)
            return Root(found[0]);
        this.Tell(new LinkStatus(found.Count == 0 ? LinkState.NotFound : LinkState.Several), string.Join(", ", found));
        return null;
    }

    /// <summary>
    /// Tells when LuxDSP asks for a sign-in and, for one found on the network, waits until its players no longer arrive
    /// and the only one there has another address
    /// </summary>
    /// <param name="client">The LuxDSP</param>
    /// <param name="found">It was found on the network</param>
    /// <param name="cancellationToken">Stops the wait</param>
    /// <returns>A task that completes when the link is to be opened again</returns>
    private async Task WatchAsync(LuxDspClient client, bool found, CancellationToken cancellationToken)
    {
        while (true)
        {
            await Task.Delay(s_searchPause, cancellationToken);
            if (client.LoginNeeded)
                this.Tell(new LinkStatus(LinkState.LoginNeeded), client.Address);
            if (!found || this._live)
                continue;
            List<DiscoveredServer> servers = await this.SearchAsync(cancellationToken);
            if (servers.Count == 1 && Root(servers[0]) != client.Address)
                return;
        }
    }

    /// <summary>
    /// Searches the network once
    /// </summary>
    /// <param name="cancellationToken">Stops the search</param>
    /// <returns>The servers that answered</returns>
    private async Task<List<DiscoveredServer>> SearchAsync(CancellationToken cancellationToken)
    {
        List<DiscoveredServer> found = await Task.Run(
            () => this._search(() => cancellationToken.IsCancellationRequested, message => this._logger.LogDebug("{Message}", message)), cancellationToken);
        // A search cut short did not hear every server
        cancellationToken.ThrowIfCancellationRequested();
        return found;
    }

    /// <summary>
    /// The root of a server found
    /// </summary>
    /// <param name="server">The server</param>
    /// <returns>Its address</returns>
    private static Uri Root(DiscoveredServer server) => new Uri($"http://{server.Address}:{server.Answer.Port}/");

    /// <summary>
    /// Makes a status the current one, unless it already is
    /// </summary>
    /// <param name="status">The status</param>
    /// <param name="servers">The LuxDSP servers it is about, for the log</param>
    private void Tell(LinkStatus status, object? servers)
    {
        if (status == this.Current)
            return;
        this.Current = status;
        this._logger.LogInformation("link to LuxDSP: {State} {Servers}", status.State, servers);
        this.Changed?.Invoke();
    }

    #endregion

    #region Properties

    /// <summary>
    /// The link now
    /// </summary>
    public LinkStatus Current { get; private set; } = new LinkStatus(LinkState.Connecting);

    /// <inheritdoc/>
    public Uri? Chosen => this._settings.LuxDsp;

    /// <inheritdoc/>
    LinkState ILuxDspLink.State => this.Current.State;

    /// <inheritdoc/>
    MusicClient? ILuxDspLink.Client => this.Current.Client;

    /// <inheritdoc/>
    Uri? ILuxDspLink.Address => this.Current.Client?.Address;

    #endregion

    #region Events

    /// <inheritdoc/>
    public event Action? Changed;

    #endregion
}
