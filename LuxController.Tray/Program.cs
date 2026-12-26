// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Tray;

namespace LuxController.Tray;

/// <summary>
/// The entry point of the tray app
/// </summary>
public static class Program
{
    #region Public methods

    /// <summary>
    /// Runs the tray app of LuxController
    /// </summary>
    /// <param name="args">The arguments of the app, none</param>
    /// <returns>The exit code</returns>
    [STAThread]
    public static int Main(string[] args) =>
        TrayProgram.Run(new TrayProduct("LuxController", "luxcontroller", 8791) { HealthPath = "api/health" }, args);

    #endregion
}
