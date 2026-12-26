// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Protocol.Discovery;

namespace LuxController.Server.Link;

/// <summary>
/// Looks for the LuxDSP servers of the network, as <see cref="DiscoverySearch"/> does
/// </summary>
/// <param name="stopping">Whether the search ends before its time</param>
/// <param name="trace">Takes the requests that failed and the answers left out, for the log</param>
/// <returns>The servers that answered</returns>
public delegate List<DiscoveredServer> ServerSearch(Func<bool> stopping, Action<string> trace);
