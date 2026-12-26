// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;

namespace LuxController.Ui.Services;

/// <summary>
/// The live state of LuxDSP the browsers share
/// </summary>
public interface IPlayerHub
{
    #region Methods

    /// <summary>
    /// Watches a player of the music server
    /// </summary>
    /// <param name="playerId">The id of the player on the music server</param>
    /// <param name="changed">Told each change of the player, on a thread of the connection</param>
    /// <returns>The player, watched until it is disposed</returns>
    IPlayerWatch Watch(string playerId, Action changed);

    #endregion

    #region Properties

    /// <summary>
    /// The players of the music server, as LuxDSP told them last
    /// </summary>
    IReadOnlyList<PlayerEntry> Players { get; }

    /// <summary>
    /// The state of the music server, as LuxDSP told it last; <see langword="null"/> before the first time
    /// </summary>
    ControlState? Control { get; }

    /// <summary>
    /// What the music server offers, while it is connected
    /// </summary>
    ControlInfo? Info { get; }

    /// <summary>
    /// The state is up to date; otherwise the connection to LuxDSP is opening
    /// </summary>
    bool Live { get; }

    #endregion

    #region Events

    /// <summary>
    /// A property changed. On a thread of the link or of the connection
    /// </summary>
    event Action? Changed;

    #endregion
}
