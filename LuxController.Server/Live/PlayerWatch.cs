// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Server.Live;

/// <summary>
/// A browser that watches a player, until it is disposed
/// </summary>
public sealed class PlayerWatch : IDisposable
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

    #endregion

    #region Constructor

    /// <summary>
    /// Starts to watch a player
    /// </summary>
    /// <param name="hub">The hub that gives the player</param>
    /// <param name="player">The player</param>
    /// <param name="changed">Told each change of the player</param>
    internal PlayerWatch(PlayerHub hub, SharedPlayer player, Action changed)
    {
        this._hub = hub;
        this._player = player;
        this._changed = changed;
        player.Changed += changed;
    }

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public void Dispose()
    {
        this._player.Changed -= this._changed;
        this._hub.Release(this._player);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The player as LuxDSP told it last
    /// </summary>
    public PlayerView Current => this._player.View;

    #endregion
}
