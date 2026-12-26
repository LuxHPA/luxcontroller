// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Link;
using LuxHPA.Api;

namespace LuxController.Server.Live;

/// <summary>
/// The live state of LuxDSP the browsers share: one connection for the list of the players, and one for each player at
/// least one browser watches. All of them move to another LuxDSP with the <see cref="LuxDspLink"/>
/// </summary>
public sealed class PlayerHub : IHostedService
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

    /// <summary>
    /// Watches a player of the music server over the connection of the browsers that watch it already, or a new one
    /// </summary>
    /// <param name="playerId">The id of the player on the music server</param>
    /// <param name="changed">Told each change of the player, on a thread of the connection</param>
    /// <returns>The player, watched until it is disposed</returns>
    public PlayerWatch Watch(string playerId, Action changed)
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
            return new PlayerWatch(this, player, changed);
        }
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
    /// Creates the connection of the list
    /// </summary>
    /// <param name="client">The LuxDSP</param>
    /// <returns>The connection, still closed</returns>
    private LuxDspConnection Listen(LuxDspClient client)
    {
        LuxDspConnection connection = new LuxDspConnection(client, this._loggers.CreateLogger<LuxDspConnection>());
        connection.PlayersChanged += players => this.Take(connection, players);
        connection.Opened += () => _ = this.ReadAsync(connection);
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
    /// Reads the list on a connection that opened; a failure waits for the next opening
    /// </summary>
    /// <param name="connection">The connection</param>
    /// <returns>A task that completes with the reading</returns>
    private async Task ReadAsync(LuxDspConnection connection)
    {
        lock (this._gate)
        {
            if (connection != this._list)
                return;
            // A LuxDSP that restarted counts its revisions from 1 again
            this._revision = 0;
        }
        try
        {
            this.Take(connection, await connection.PlayersAsync(connection.Stopping));
        }
        catch (Exception error)
        {
            if (connection.Stopping.IsCancellationRequested)
                return;
            this._logger.LogWarning(error, "players of LuxDSP not read");
        }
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

    #endregion

    #region Properties

    /// <summary>
    /// The players of the music server, as LuxDSP told them last
    /// </summary>
    public IReadOnlyList<PlayerEntry> Players { get; private set; } = [];

    /// <summary>
    /// <see cref="Players"/> is up to date; otherwise the connection to LuxDSP is opening
    /// </summary>
    public bool Live { get; private set; }

    #endregion

    #region Events

    /// <summary>
    /// <see cref="Players"/> or <see cref="Live"/> changed. On a thread of the link or of the connection
    /// </summary>
    public event Action? Changed;

    #endregion
}
