// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Design.Web.Services;
using Microsoft.JSInterop;

namespace LuxController.Ui.Services;

/// <summary>
/// The functions of the page LuxController uses besides those of the components, from the module <c>ui.js</c> of this
/// library
/// </summary>
public sealed class ControllerScript : PageModule
{
    #region Constructor

    /// <summary>
    /// Creates the script of a circuit
    /// </summary>
    /// <param name="js">The JavaScript runtime of the page</param>
    public ControllerScript(IJSRuntime js)
        : base(js, "./_content/LuxController.Ui/ui.js")
    {
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Keeps a value in a cookie of the browser for a year
    /// </summary>
    /// <param name="name">The name of the cookie</param>
    /// <param name="value">The value</param>
    /// <returns>A task that completes when the browser keeps it</returns>
    public Task KeepAsync(string name, string value) => this.RunAsync("keep", name, value);

    /// <summary>
    /// Opens the list of the players in the bar of the track
    /// </summary>
    /// <returns>A task that completes when the list is open</returns>
    public Task OpenPlayersAsync() => this.RunAsync("openPlayers");

    /// <summary>
    /// Puts the cursor after the text of the search field of the page
    /// </summary>
    /// <returns>A task that completes when the field has the focus</returns>
    public Task ContinueSearchAsync() => this.RunAsync("continueSearch");

    #endregion
}
