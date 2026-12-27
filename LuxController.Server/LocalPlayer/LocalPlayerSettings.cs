// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Server.LocalPlayer;

/// <summary>
/// The settings of the player of this computer, as their file keeps them
/// </summary>
/// <param name="Enabled">Whether the player runs</param>
public sealed record LocalPlayerSettings(bool Enabled);
