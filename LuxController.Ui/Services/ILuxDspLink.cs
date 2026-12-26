// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;

namespace LuxController.Ui.Services;

/// <summary>
/// The link of the server to its one LuxDSP, shared by every browser
/// </summary>
public interface ILuxDspLink
{
    #region Methods

    /// <summary>
    /// Keeps the address of LuxDSP in the settings and links to it
    /// </summary>
    /// <param name="address">The root of LuxDSP, or <see langword="null"/> for the one found on the network</param>
    void Choose(Uri? address);

    #endregion

    #region Properties

    /// <summary>
    /// How the server reaches LuxDSP
    /// </summary>
    LinkState State { get; }

    /// <summary>
    /// The API of LuxDSP, while the link is <see cref="LinkState.Open"/>
    /// </summary>
    MusicClient? Client { get; }

    /// <summary>
    /// The root of LuxDSP, while the link is <see cref="LinkState.Open"/>
    /// </summary>
    Uri? Address { get; }

    /// <summary>
    /// The address of the settings, or <see langword="null"/> for the LuxDSP found on the network
    /// </summary>
    Uri? Chosen { get; }

    #endregion

    #region Events

    /// <summary>
    /// The link changed. On the thread of the link
    /// </summary>
    event Action? Changed;

    #endregion
}
