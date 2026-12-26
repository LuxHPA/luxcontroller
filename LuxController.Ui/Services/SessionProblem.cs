// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Ui.Services;

/// <summary>
/// Why a browser cannot command its player
/// </summary>
public enum SessionProblem
{
    /// <summary>
    /// Nothing is in the way
    /// </summary>
    None,

    /// <summary>
    /// The state of LuxDSP is still to arrive
    /// </summary>
    Connecting,

    /// <summary>
    /// No LuxDSP answered on the network
    /// </summary>
    NotFound,

    /// <summary>
    /// More than one LuxDSP answered on the network
    /// </summary>
    Several,

    /// <summary>
    /// LuxDSP does not answer
    /// </summary>
    Unreachable,

    /// <summary>
    /// LuxDSP asks for a sign-in
    /// </summary>
    LoginNeeded,

    /// <summary>
    /// LuxDSP has no music server
    /// </summary>
    NoControl,

    /// <summary>
    /// The music server refused the credentials of LuxDSP
    /// </summary>
    CredentialsRejected,

    /// <summary>
    /// LuxDSP does not reach the music server
    /// </summary>
    ControlUnreachable,

    /// <summary>
    /// The music server does not list the player chosen
    /// </summary>
    PlayerMissing,
}
