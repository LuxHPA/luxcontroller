// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

// LuxController server
//
// The web controller of the players of LuxDSP: its pages run in this server, one circuit per page the browsers opened,
// and reach LuxDSP over one session

using LuxController.Server;
using LuxController.Server.Configuration;
using LuxHPA.Protocol.Discovery;

try
{
    await ControllerHost.Build(ControllerHost.CreateBuilder(args, StartupConfig.FromEnvironment(), DiscoverySearch.Ask)).RunAsync();
    return 0;
}
catch (Exception error)
{
    await Console.Error.WriteLineAsync($"Error: {error.Message}");
    return 1;
}
