// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Design.Web.Components;
using LuxHPA.Design.Web.Services;
using Microsoft.AspNetCore.Components;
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
    /// The order the browser keeps for a list of the library
    /// </summary>
    /// <param name="list">The list, as the API names it</param>
    /// <returns>The name of the order; <see langword="null"/> before the first choice</returns>
    public Task<string?> OrderAsync(string list) => this.AskAsync<string?>("order", list);

    /// <summary>
    /// Keeps an order for a list of the library
    /// </summary>
    /// <param name="list">The list, as the API names it</param>
    /// <param name="order">The name of the order</param>
    /// <returns>A task that completes when the browser keeps it</returns>
    public Task KeepOrderAsync(string list, string order) => this.RunAsync("keepOrder", list, order);

    /// <summary>
    /// The path of the folders to the page, which its entry of the history keeps
    /// </summary>
    /// <returns>The levels above the page; <see langword="null"/> before they are kept</returns>
    public Task<PathLevel[]?> PathAsync() => this.AskAsync<PathLevel[]?>("path");

    /// <summary>
    /// Keeps the path of the folders to the page in its entry of the history
    /// </summary>
    /// <param name="path">The levels above the page</param>
    /// <returns>A task that completes when the browser keeps it</returns>
    public Task KeepPathAsync(IReadOnlyList<PathLevel> path) => this.RunAsync("keepPath", path);

    /// <summary>
    /// Puts the cursor after the text of the search field of the page
    /// </summary>
    /// <returns>A task that completes when the field has the focus</returns>
    public Task ContinueSearchAsync() => this.RunAsync("continueSearch");

    /// <summary>
    /// Shows a cover behind the page, the weaker the lighter it is
    /// </summary>
    /// <param name="backdrop">The element with the image of the cover</param>
    /// <returns>A task that completes when it shows, or its image could not be read</returns>
    public Task ShowBackdropAsync(ElementReference backdrop) => this.RunAsync("showBackdrop", backdrop);

    #endregion
}
