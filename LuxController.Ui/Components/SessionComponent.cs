// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;
using Microsoft.AspNetCore.Components;

namespace LuxController.Ui.Components;

/// <summary>
/// A part of the pages drawn again when what the browser commands changes
/// </summary>
public abstract class SessionComponent : ComponentBase, IDisposable
{
    #region Public methods

    /// <inheritdoc/>
    public virtual void Dispose()
    {
        this.Session.Changed -= this.OnSessionChanged;
        GC.SuppressFinalize(this);
    }

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override void OnInitialized() => this.Session.Changed += this.OnSessionChanged;

    /// <summary>
    /// Takes a change of the session
    /// </summary>
    protected virtual void OnSessionChanged() => this.StateHasChanged();

    #endregion

    #region Properties

    /// <summary>
    /// What the browser commands
    /// </summary>
    [Inject]
    protected BrowserSession Session { get; private set; } = default!;

    #endregion
}
