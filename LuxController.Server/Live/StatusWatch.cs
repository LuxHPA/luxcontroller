// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Server.Live;

/// <summary>
/// A browser that watches the statuses of the players of LuxDSP, until it is disposed
/// </summary>
/// <param name="hub">The hub that reads the statuses</param>
/// <param name="changed">Told each change of the statuses</param>
internal sealed class StatusWatch(PlayerHub hub, Action changed) : IDisposable
{
    #region Public methods

    /// <inheritdoc/>
    public void Dispose() => hub.ReleaseStatuses(changed);

    #endregion
}
