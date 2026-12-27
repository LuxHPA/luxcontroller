// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Desktop;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace LuxController.App;

/// <summary>
/// How a second start reaches the app that runs: it connects to its pipe, which says no more than that
/// </summary>
public static class RunningApp
{
    #region Constants

    /// <summary>
    /// <c>ASFW_ANY</c>, every process
    /// </summary>
    private const int ANY_PROCESS = -1;

    #endregion

    #region Static fields

    /// <summary>
    /// The time the running app has to answer, past which the second start ends all the same
    /// </summary>
    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(2);

    #endregion

    #region Public methods

    /// <summary>
    /// Asks the running app to bring its window forward
    /// </summary>
    /// <param name="settings">The data folder they share</param>
    public static void Open(ServerSettings settings)
    {
        // Windows lets a process come forward only when the one the user just started allows it
        if (OperatingSystem.IsWindows())
            AllowSetForegroundWindow(ANY_PROCESS);
        using NamedPipeClientStream pipe = new NamedPipeClientStream(".", Name(settings), PipeDirection.Out, PipeOptions.CurrentUserOnly);
        try
        {
            pipe.Connect(s_patience);
        }
        catch (TimeoutException)
        {
            // The running app is ending
        }
    }

    /// <summary>
    /// Waits for the second starts as long as the app runs
    /// </summary>
    /// <param name="settings">The data folder they share</param>
    /// <param name="opened">Called at each second start</param>
    public static async Task ListenAsync(ServerSettings settings, Action opened)
    {
        while (true)
        {
            await using NamedPipeServerStream pipe = new NamedPipeServerStream(
                Name(settings), PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await pipe.WaitForConnectionAsync();
            opened();
        }
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The name of the pipe, one for each data folder and short enough for the socket it is on macOS
    /// </summary>
    /// <param name="settings">The data folder</param>
    /// <returns>The name</returns>
    private static string Name(ServerSettings settings) =>
        $"{DesktopApp.Command}-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(settings.DataDirectory))), 0, 8)}";

    /// <summary>
    /// <c>AllowSetForegroundWindow</c>
    /// </summary>
    /// <param name="processId">The process allowed, or <see cref="ANY_PROCESS"/></param>
    /// <returns>Whether the system allowed it</returns>
    [SupportedOSPlatform("windows")]
    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);

    #endregion
}
