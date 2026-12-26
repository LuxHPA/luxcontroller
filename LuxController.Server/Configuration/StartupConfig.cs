// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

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
            LuxDsp = luxDsp is null ? null : ReadAddress(luxDsp)
                ?? throw new InvalidOperationException("LUXCONTROLLER_LUXDSP must be a host and a port such as 192.168.1.10:8790"),
        };
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The root of the LuxDSP at a host and a port
    /// </summary>
    /// <param name="text">The host, a name or an IP address, and the port</param>
    /// <returns>The address, or <see langword="null"/> when the text is not one</returns>
    private static Uri? ReadAddress(string text) =>
        Uri.TryCreate($"http://{text}/", UriKind.Absolute, out Uri? address)
            && string.Equals(address.GetComponents(UriComponents.HostAndPort, UriFormat.UriEscaped), text, StringComparison.OrdinalIgnoreCase)
                ? address
                : null;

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

    #endregion
}
