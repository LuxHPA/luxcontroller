// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Server.Link;

/// <summary>
/// The settings of LuxController, the same for every browser, as their file keeps them
/// </summary>
/// <param name="LuxDsp">The root of LuxDSP, or <see langword="null"/> for the one found on the network</param>
public sealed record LinkSettings(Uri? LuxDsp);
