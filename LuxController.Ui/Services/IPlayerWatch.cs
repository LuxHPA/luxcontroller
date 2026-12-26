// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Ui.Services;

/// <summary>
/// A player a browser watches, until it is disposed
/// </summary>
public interface IPlayerWatch : IDisposable
{
    #region Properties

    /// <summary>
    /// The player as LuxDSP told it last
    /// </summary>
    PlayerView Current { get; }

    #endregion
}
