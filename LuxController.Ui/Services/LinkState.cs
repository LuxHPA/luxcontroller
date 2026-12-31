// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Ui.Services;

/// <summary>
/// How this server reaches LuxDSP
/// </summary>
public enum LinkState
{
    /// <summary>
    /// LuxDSP is being looked for, or its session is opening
    /// </summary>
    Connecting,

    /// <summary>
    /// No LuxDSP answered on the network; the search goes on
    /// </summary>
    NotFound,

    /// <summary>
    /// More than one LuxDSP answered on the network: the settings choose one by its address; the search goes on
    /// </summary>
    Several,

    /// <summary>
    /// LuxDSP does not answer; the attempts go on
    /// </summary>
    Unreachable,

    /// <summary>
    /// The address leads to LuxDSP through a proxy, where it asks for a sign-in; the link waits for
    /// the settings to be saved again
    /// </summary>
    LoginNeeded,

    /// <summary>
    /// The session is open
    /// </summary>
    Open,
}
