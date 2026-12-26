// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;

namespace LuxController.Server.Link;

/// <summary>
/// The link to LuxDSP at a moment
/// </summary>
/// <param name="State">How this server reaches LuxDSP</param>
/// <param name="Client">The LuxDSP of the link, while it is <see cref="LinkState.Open"/></param>
public sealed record LinkStatus(LinkState State, LuxDspClient? Client = null);
