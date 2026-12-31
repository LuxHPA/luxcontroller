// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Link;
using LuxController.Ui.Services;
using LuxHPA.Api.Live;

namespace LuxController.Server.Live;

/// <summary>
/// A player of the music server at least one browser watches, followed over a connection of its own: LuxDSP follows one
/// player for each connection. Its events come one at a time
/// </summary>
internal sealed class SharedPlayer : IAsyncDisposable
{
    #region Static fields

    /// <summary>
    /// How long LuxDSP has to tell the player followed, before it is asked again
    /// </summary>
    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(5);

    #endregion

    #region Fields

    /// <summary>
    /// The logs of the connections
    /// </summary>
    private readonly ILoggerFactory _loggers;

    /// <summary>
    /// Held while the state changes
    /// </summary>
    private readonly Lock _gate = new Lock();

    /// <summary>
    /// The connection that follows the player; <see langword="null"/> without a LuxDSP
    /// </summary>
    private LuxDspConnection? _connection;

    /// <summary>
    /// The title of the track that failed with the change being taken, told once <see cref="_gate"/> is free
    /// </summary>
    private string? _failed;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the player, followed from <see cref="Use"/> on
    /// </summary>
    /// <param name="id">The id of the player on the music server</param>
    /// <param name="loggers">The logs of the connections</param>
    public SharedPlayer(string id, ILoggerFactory loggers)
    {
        this.Id = id;
        this._loggers = loggers;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Follows the player on a LuxDSP in place of the one so far; <see cref="Tell"/> then tells the change
    /// </summary>
    /// <param name="client">The LuxDSP, or <see langword="null"/> for none</param>
    public void Use(LuxDspClient? client)
    {
        LuxDspConnection? previous = this._connection;

        lock (this._gate)
        {
            this._connection = client is null ? null : this.Follow(client);
            this.View = new PlayerView(null, 0, false);
        }
        this._connection?.Open();
        if (previous is not null)
            _ = previous.DisposeAsync().AsTask();
    }

    /// <summary>
    /// Tells the browsers that <see cref="View"/> changed
    /// </summary>
    public void Tell() => this.Changed?.Invoke();

    /// <inheritdoc/>
    public ValueTask DisposeAsync() => this._connection?.DisposeAsync() ?? ValueTask.CompletedTask;

    #endregion

    #region Private methods

    /// <summary>
    /// Creates the connection that follows the player each time it opens, asking again until LuxDSP answers
    /// </summary>
    /// <param name="client">The LuxDSP</param>
    /// <returns>The connection, still closed</returns>
    private LuxDspConnection Follow(LuxDspClient client)
    {
        LuxDspConnection connection = new LuxDspConnection(client, this._loggers.CreateLogger<LuxDspConnection>());
        FollowedPlayer player = new FollowedPlayer(
            connection, action => this.Take(connection, action), () => Environment.TickCount64, this._loggers.CreateLogger<FollowedPlayer>());
        TaskCompletionSource answered = new TaskCompletionSource();

        void Show() => this.View = new PlayerView(player.Current, player.ReceivedAt, true);

        player.Answered += () =>
        {
            Show();
            answered.TrySetResult();
        };
        player.TrackFailed += title => this._failed = title;
        connection.Opened += () =>
        {
            this.Take(connection, () => player.ReadAgain(reopened: true));
            _ = connection.ReadAsync(open =>
            {
                answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                this.Take(connection, () =>
                {
                    // An answer that came after the patience leaves nothing to ask
                    if (!player.Follow(this.Id, open))
                        answered.TrySetResult();
                });
                return answered.Task.WaitAsync(s_patience, open);
            });
        };
        connection.Interrupted += () => this.Take(connection, () => this.View = this.View with { Live = false });
        connection.PlayerChanged += live => this.Take(connection, () =>
        {
            if (player.Take(live, Environment.TickCount64))
                Show();
        });
        return connection;
    }

    /// <summary>
    /// Changes the state from an event of a connection, while it is the current one, and tells it when
    /// <see cref="View"/> is another one, with the track that failed
    /// </summary>
    /// <param name="connection">The connection</param>
    /// <param name="action">The change</param>
    private void Take(LuxDspConnection connection, Action action)
    {
        PlayerView before;
        string? failed;

        lock (this._gate)
        {
            if (this._connection != connection)
                return;
            before = this.View;
            action();
            if (ReferenceEquals(this.View, before))
                return;
            failed = this._failed;
            this._failed = null;
        }
        this.Tell();
        if (failed is not null)
            this.TrackFailed?.Invoke(failed);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The id of the player on the music server
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// The browsers that watch the player, counted by the <see cref="PlayerHub"/>
    /// </summary>
    public int Watchers { get; set; }

    /// <summary>
    /// The player as LuxDSP told it last
    /// </summary>
    public PlayerView View { get; private set; } = new PlayerView(null, 0, false);

    #endregion

    #region Events

    /// <summary>
    /// <see cref="View"/> changed
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// The player could not play a track, told with its title
    /// </summary>
    public event Action<string>? TrackFailed;

    #endregion
}
