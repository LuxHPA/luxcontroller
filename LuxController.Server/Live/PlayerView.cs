// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;

namespace LuxController.Server.Live;

/// <summary>
/// A player as LuxDSP told it last
/// </summary>
/// <param name="Snapshot">Its state; <see langword="null"/> before LuxDSP told it, and for a player the music server does not have</param>
/// <param name="ReceivedAt">When the state arrived, on the clock of <see cref="Environment.TickCount64"/></param>
/// <param name="Live">The state is followed now; otherwise the connection to LuxDSP is opening</param>
public sealed record PlayerView(PlayerSnapshot? Snapshot, long ReceivedAt, bool Live);
