// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Link;
using LuxController.Ui.Services;
using LuxHPA.Api;

namespace LuxController.Server.Live;

/// <summary>
/// The live state of LuxDSP the browsers share: one connection for the music server and the list of its
/// players, and one for each player at least one browser watches. All of them move to another LuxDSP with the <see cref="LuxDspLink"/>
/// </summary>
public sealed class PlayerHub : IHostedService, IPlayerHub
{
    #region Fields

    /// <summary>
    /// The link to LuxDSP
    /// </summary>
    private readonly LuxDspLink _link;

    /// <summary>
    /// The logs of the connections
    /// </summary>
    private readonly ILoggerFactory _loggers;

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger<PlayerHub> _logger;

    /// <summary>
    /// Held while the connections and the list change
    /// </summary>
    private readonly Lock _gate = new Lock();

    /// <summary>
    /// The players watched, by id
    /// </summary>
    private readonly Dictionary<string, SharedPlayer> _watched = new Dictionary<string, SharedPlayer>();

    /// <summary>
    /// The LuxDSP of the connections; <see langword="null"/> for none
    /// </summary>
    private LuxDspClient? _client;

    /// <summary>
    /// The connection of the list; <see langword="null"/> without a LuxDSP
    /// </summary>
    private LuxDspConnection? _list;

    /// <summary>
    /// The revision of <see cref="Players"/>
    /// </summary>
    private ulong _revision;

    /// <summary>
    /// The revision of <see cref="Control"/>
    /// </summary>
    private ulong _controlRevision;

    /// <summary>
    /// The revision of the settings of LuxDSP that name the music server of <see cref="Control"/>
    /// </summary>
    private long _settingsRevision;

    /// <summary>
    /// The revision of <see cref="Statuses"/>
    /// </summary>
    private ulong _statusRevision;

    /// <summary>
    /// The browsers that watch <see cref="Statuses"/>
    /// </summary>
    private int _statusWatchers;

    /// <summary>
    /// <see cref="Info"/> is read, or being read
    /// </summary>
    private bool _informed;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the hub, without connections until the link opens
    /// </summary>
    /// <param name="link">The link to LuxDSP</param>
    /// <param name="loggers">The logs of the connections</param>
    /// <param name="logger">The log</param>
    public PlayerHub(LuxDspLink link, ILoggerFactory loggers, ILogger<PlayerHub> logger)
    {
        this._link = link;
        this._loggers = loggers;
        this._logger = logger;
    }

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        this._link.Changed += this.OnLinkChanged;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        List<IAsyncDisposable> connections;

        this._link.Changed -= this.OnLinkChanged;
        lock (this._gate)
        {
            connections = [.. this._watched.Values];
            if (this._list is not null)
                connections.Add(this._list);
        }
        await Task.WhenAll(connections.Select(connection => connection.DisposeAsync().AsTask()));
    }

    /// <inheritdoc/>
    public IPlayerWatch Watch(string playerId, Action changed, Action<string> trackFailed)
    {
        lock (this._gate)
        {
            if (!this._watched.TryGetValue(playerId, out SharedPlayer? player))
            {
                player = new SharedPlayer(playerId, this._loggers);
                player.Use(this._client);
                this._watched.Add(playerId, player);
            }
            player.Watchers++;
            return new PlayerWatch(this, player, changed, trackFailed);
        }
    }

    /// <inheritdoc/>
    public IDisposable WatchStatuses(Action changed)
    {
        lock (this._gate)
        {
            this.StatusesChanged += changed;
            if (++this._statusWatchers == 1)
            {
                this._statusRevision = 0;
                this._list?.ReadWholeControl(true);
                // A connection that is opening reads them when it is open
                if (this.Live)
                    _ = this.ReadStatusesAsync(this._list!, this._client!);
            }
        }
        return new StatusWatch(this, changed);
    }

    #endregion

    #region Internal methods

    /// <summary>
    /// Takes back a player from a browser; the last one closes its connection
    /// </summary>
    /// <param name="player">The player</param>
    internal void Release(SharedPlayer player)
    {
        lock (this._gate)
        {
            if (--player.Watchers > 0)
                return;
            this._watched.Remove(player.Id);
        }
        _ = player.DisposeAsync().AsTask();
    }

    /// <summary>
    /// Stops telling the statuses to a browser; the last one leaves the connection with the state of the music server alone
    /// </summary>
    /// <param name="changed">What the browser was told with</param>
    internal void ReleaseStatuses(Action changed)
    {
        lock (this._gate)
        {
            this.StatusesChanged -= changed;
            if (--this._statusWatchers > 0)
                return;
            this._list?.ReadWholeControl(false);
            this.Statuses = [];
        }
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Moves the connections to the LuxDSP of the link, or closes them without one
    /// </summary>
    private void OnLinkChanged()
    {
        LuxDspClient? client = this._link.Current.Client;
        LuxDspConnection? previous;
        List<SharedPlayer> moved;

        lock (this._gate)
        {
            if (client == this._client)
                return;
            this._client = client;
            previous = this._list;
            this._list = client is null ? null : this.Listen(client);
            this._list?.Open();
            this.Players = [];
            this.Control = null;
            this.Info = null;
            this.Statuses = [];
            this.Live = false;
            moved = [.. this._watched.Values];
            foreach (SharedPlayer player in moved)
                player.Use(client);
        }
        this._link.TellLive(false);
        if (previous is not null)
            _ = previous.DisposeAsync().AsTask();
        this.Changed?.Invoke();
        foreach (SharedPlayer player in moved)
            player.Tell();
    }

    /// <summary>
    /// Creates the connection of the music server and the list
    /// </summary>
    /// <param name="client">The LuxDSP</param>
    /// <returns>The connection, still closed</returns>
    private LuxDspConnection Listen(LuxDspClient client)
    {
        LuxDspConnection connection = new LuxDspConnection(client, this._loggers.CreateLogger<LuxDspConnection>());
        connection.ControlStateSeen += (header, revision) =>
            this.TakeControl(connection, client, header.Control, header.Settings.Revision, revision);
        connection.Changed += (control, revision) => this.TakeWhole(connection, client, control, revision);
        connection.ReadWholeControl(this._statusWatchers > 0);
        connection.PlayersChanged += players => this.Take(connection, players);
        connection.Opened += () => _ = this.ReadAsync(connection, client);
        connection.Interrupted += () =>
        {
            lock (this._gate)
            {
                if (connection != this._list)
                    return;
                this.Live = false;
            }
            this._link.TellLive(false);
            this.Changed?.Invoke();
        };
        return connection;
    }

    /// <summary>
    /// Reads the state of the music server and the list on a connection that opened; a failure waits for the next opening
    /// </summary>
    /// <param name="connection">The connection</param>
    /// <param name="client">The LuxDSP of the connection</param>
    /// <returns>A task that completes with the reading</returns>
    private async Task ReadAsync(LuxDspConnection connection, LuxDspClient client)
    {
        lock (this._gate)
        {
            if (connection != this._list)
                return;
            // A LuxDSP that restarted counts its revisions from 1 again
            this._revision = 0;
            this._controlRevision = 0;
            this._statusRevision = 0;
            this._informed = false;
        }
        try
        {
            LiveSnapshot control = await connection.SnapshotAsync(connection.Stopping);
            this.TakeWhole(connection, client, control.Snapshot, control.Revision);
            this.Take(connection, await connection.PlayersAsync(connection.Stopping));
            lock (this._gate)
            {
                if (connection != this._list || this._statusWatchers == 0 || this._statusRevision > 0)
                    return;
            }
            // A browser that came after the snapshot found the connection still opening
            await this.ReadStatusesAsync(connection, client);
        }
        catch (Exception error)
        {
            if (connection.Stopping.IsCancellationRequested)
                return;
            this._logger.LogWarning(error, "state of LuxDSP not read");
        }
    }

    /// <summary>
    /// Reads the statuses on an open connection for the first browser that watches them; after a failure the next change
    /// brings them
    /// </summary>
    /// <param name="connection">The connection</param>
    /// <param name="client">The LuxDSP of the connection</param>
    /// <returns>A task that completes with the reading</returns>
    private async Task ReadStatusesAsync(LuxDspConnection connection, LuxDspClient client)
    {
        try
        {
            LiveSnapshot control = await connection.SnapshotAsync(connection.Stopping);
            this.TakeWhole(connection, client, control.Snapshot, control.Revision);
        }
        catch (Exception error)
        {
            if (connection.Stopping.IsCancellationRequested)
                return;
            this._logger.LogWarning(error, "players of LuxDSP not read");
        }
    }

    /// <summary>
    /// Takes the statuses, when they are watched and newer than those seen, and the state of the music server with them
    /// </summary>
    /// <param name="connection">The connection they came from</param>
    /// <param name="client">The LuxDSP of the connection</param>
    /// <param name="control">The statuses with the state</param>
    /// <param name="revision">Their revision</param>
    private void TakeWhole(LuxDspConnection connection, LuxDspClient client, ControlSnapshot control, ulong revision)
    {
        bool taken;

        this.TakeControl(connection, client, control.Control, control.Settings.Revision, revision);
        lock (this._gate)
        {
            taken = connection == this._list && this._statusWatchers > 0 && revision > this._statusRevision;
            if (taken)
            {
                this._statusRevision = revision;
                this.Statuses = control.Players;
            }
        }
        if (taken)
            this.StatusesChanged?.Invoke();
    }

    /// <summary>
    /// Takes a list newer than the one seen
    /// </summary>
    /// <param name="connection">The connection it came from</param>
    /// <param name="players">The list with its revision</param>
    private void Take(LuxDspConnection connection, PlayerListLive players)
    {
        lock (this._gate)
        {
            if (connection != this._list || players.Revision <= this._revision)
                return;
            this._revision = players.Revision;
            this.Players = players.Players;
            this.Live = true;
        }
        this._link.TellLive(true);
        this.Changed?.Invoke();
    }

    /// <summary>
    /// Takes a state of the music server newer than the one seen, and asks a music server that connected, or that new
    /// settings may have named, what it offers
    /// </summary>
    /// <param name="connection">The connection it came from</param>
    /// <param name="client">The LuxDSP of the connection</param>
    /// <param name="control">The state</param>
    /// <param name="settings">The revision of the settings that name the music server</param>
    /// <param name="revision">The revision of the state</param>
    private void TakeControl(
        LuxDspConnection connection, LuxDspClient client, ControlState control, long settings, ulong revision)
    {
        bool asks;

        lock (this._gate)
        {
            if (connection != this._list || revision <= this._controlRevision)
                return;
            this._controlRevision = revision;
            asks = control == ControlState.Connected && (settings != this._settingsRevision || !this._informed);
            this._settingsRevision = settings;
            if (control == this.Control && !asks)
                return;
            this.Control = control;
            this._informed = asks;
            if (!asks)
                this.Info = null;
        }
        if (asks)
            _ = this.AskInfoAsync(connection, client, settings);
        this.Changed?.Invoke();
    }

    /// <summary>
    /// Asks what the music server offers, which the last answer tells until the new one; after a failure the next state
    /// asks again
    /// </summary>
    /// <param name="connection">The connection that told the state</param>
    /// <param name="client">The LuxDSP of the connection</param>
    /// <param name="settings">The revision of the settings that name the music server</param>
    /// <returns>A task that completes with the answer</returns>
    private async Task AskInfoAsync(LuxDspConnection connection, LuxDspClient client, long settings)
    {
        ControlInfo? info = null;

        try
        {
            info = await client.InfoAsync(connection.Stopping);
        }
        catch (Exception error)
        {
            if (connection.Stopping.IsCancellationRequested)
                return;
            this._logger.LogWarning(error, "music server of LuxDSP not read");
        }
        lock (this._gate)
        {
            if (connection != this._list || settings != this._settingsRevision
                || this.Control != ControlState.Connected)
                return;
            this._informed = info is not null;
            this.Info = info ?? this.Info;
        }
        this.Changed?.Invoke();
    }

    #endregion

    #region Properties

    /// <inheritdoc/>
    public IReadOnlyList<PlayerEntry> Players { get; private set; } = [];

    /// <inheritdoc/>
    public ControlState? Control { get; private set; }

    /// <inheritdoc/>
    public ControlInfo? Info { get; private set; }

    /// <inheritdoc/>
    public IReadOnlyList<PlayerStatus> Statuses { get; private set; } = [];

    /// <inheritdoc/>
    public bool Live { get; private set; }

    #endregion

    #region Events

    /// <inheritdoc/>
    public event Action? Changed;

    /// <summary>
    /// <see cref="Statuses"/> changed
    /// </summary>
    private event Action? StatusesChanged;

    #endregion
}
