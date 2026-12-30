// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;

namespace LuxController.Server.Live;

/// <summary>
/// A browser that watches a player, until it is disposed
/// </summary>
internal sealed class PlayerWatch : IPlayerWatch
{
    #region Fields

    /// <summary>
    /// The hub the player is given back to
    /// </summary>
    private readonly PlayerHub _hub;

    /// <summary>
    /// The player, shared with the other browsers that watch it
    /// </summary>
    private readonly SharedPlayer _player;

    /// <summary>
    /// Told each change of the player
    /// </summary>
    private readonly Action _changed;

    /// <summary>
    /// Told the title of each track the player could not play
    /// </summary>
    private readonly Action<string> _trackFailed;

    #endregion

    #region Constructor

    /// <summary>
    /// Starts to watch a player
    /// </summary>
    /// <param name="hub">The hub that gives the player</param>
    /// <param name="player">The player</param>
    /// <param name="changed">Told each change of the player</param>
    /// <param name="trackFailed">Told the title of each track the player could not play</param>
    public PlayerWatch(PlayerHub hub, SharedPlayer player, Action changed, Action<string> trackFailed)
    {
        this._hub = hub;
        this._player = player;
        this._changed = changed;
        this._trackFailed = trackFailed;
        player.Changed += changed;
        player.TrackFailed += trackFailed;
    }

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public void Dispose()
    {
        this._player.Changed -= this._changed;
        this._player.TrackFailed -= this._trackFailed;
        this._hub.Release(this._player);
    }

    #endregion

    #region Properties

    /// <inheritdoc/>
    public PlayerView Current => this._player.View;

    #endregion
}
