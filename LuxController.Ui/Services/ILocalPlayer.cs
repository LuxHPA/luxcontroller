// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Ui.Services;

/// <summary>
/// The player of the computer LuxController runs on, which the app for Windows and macOS has
/// </summary>
public interface ILocalPlayer
{
    #region Methods

    /// <summary>
    /// Turns the player on or off and keeps the choice
    /// </summary>
    /// <param name="enabled">Whether the player runs</param>
    void Enable(bool enabled);

    #endregion

    #region Properties

    /// <summary>
    /// Whether the player runs
    /// </summary>
    bool Enabled { get; }

    #endregion
}
