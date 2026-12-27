// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using LuxHPA.Desktop;
using System.Net;

namespace LuxController.App;

/// <summary>
/// The entry point of the app
/// </summary>
public static class Program
{
    #region Public methods

    /// <summary>
    /// Runs the app, once per user: a second start brings the window of the running one forward and ends
    /// </summary>
    /// <param name="args">The arguments of the app, none</param>
    /// <returns>The exit code</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        DesktopProduct product = new DesktopProduct("LuxController", "luxcontroller", 8791) { HealthPath = "api/health" };
        ServerSettings settings = ServerSettings.FromEnvironment(product).With("LOCAL_PLAYER", "true");
        FileStream? instance = DesktopApp.TryHold(settings);
        if (instance is null)
        {
            RunningApp.Open(settings);
            return 0;
        }
        using (instance)
        {
            KeptWindow kept = KeptWindow.Read(settings.DataDirectory, product.Port);
            int port = FreePort(kept.Port);
            return AppBuilder.Configure(() => new ControllerApp(product, settings.On(new IPEndPoint(IPAddress.Loopback, port)), kept))
                .UsePlatformDetect()
                .With(new MacOSPlatformOptions { DisableDefaultApplicationMenuItems = true })
                .StartWithClassicDesktopLifetime(args, ShutdownMode.OnMainWindowClose);
        }
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The port of the pages: the one of the last start, or a free one while another program has it
    /// </summary>
    /// <param name="last">The port of the last start</param>
    /// <returns>The port</returns>
    private static int FreePort(int last)
    {
        if (!DesktopServer.IsTaken(new IPEndPoint(IPAddress.Loopback, last)))
            return last;
        using System.Net.Sockets.TcpListener probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    #endregion
}
