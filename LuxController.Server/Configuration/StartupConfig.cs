// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Web.Hosting;
using System.Net;

namespace LuxController.Server.Configuration;

/// <summary>
/// Server configuration fixed at startup, read from the <c>LUXCONTROLLER_*</c> environment variables
/// </summary>
public sealed class StartupConfig
{
    #region Public methods

    /// <summary>
    /// Reads the configuration; an invalid value stops the start with the reason
    /// </summary>
    /// <returns>The configuration</returns>
    /// <exception cref="InvalidOperationException">A variable holds an invalid value</exception>
    public static StartupConfig FromEnvironment()
    {
        string? luxDsp = Environment.GetEnvironmentVariable("LUXCONTROLLER_LUXDSP");

        return new StartupConfig
        {
            Bind = EnvironmentVariables.Socket("LUXCONTROLLER_BIND", "127.0.0.1:8791"),
            DataDirectory = Environment.GetEnvironmentVariable("LUXCONTROLLER_DATA_DIR") ?? "data",
            LuxDsp = luxDsp is null ? null : LuxDspAddress.Parse(luxDsp)?.Root
                ?? throw new InvalidOperationException("LUXCONTROLLER_LUXDSP must be a host and a port such as 192.168.1.10:8790"),
            ExitOnStdinClose = EnvironmentVariables.Switch("LUXCONTROLLER_EXIT_ON_STDIN_CLOSE"),
            LocalPlayer = EnvironmentVariables.Switch("LUXCONTROLLER_LOCAL_PLAYER"),
        };
    }

    #endregion

    #region Properties

    /// <summary>
    /// Where the pages are served
    /// </summary>
    public required IPEndPoint Bind { get; init; }

    /// <summary>
    /// The folder of the settings and of the keys of the cookies
    /// </summary>
    public required string DataDirectory { get; init; }

    /// <summary>
    /// The address of LuxDSP until the settings hold a choice, or <see langword="null"/> for the one found on the network
    /// </summary>
    public required Uri? LuxDsp { get; init; }

    /// <summary>
    /// Stops the server when its standard input closes, as the app that starts it as a child process asks
    /// </summary>
    public bool ExitOnStdinClose { get; init; }

    /// <summary>
    /// Runs the player of this computer, as the app for Windows and macOS asks
    /// </summary>
    public bool LocalPlayer { get; init; }

    #endregion
}
