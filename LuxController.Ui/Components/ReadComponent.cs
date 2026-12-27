// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;
using LuxHPA.Api.Client;
using Microsoft.AspNetCore.Components;

namespace LuxController.Ui.Components;

/// <summary>
/// A page of what is read all at once from the music server, as its shelves or what a search finds: it is read again for
/// another <see cref="Source"/> and when the playlists change, and what was read stays until then
/// </summary>
/// <typeparam name="T">What is read</typeparam>
public abstract class ReadComponent<T> : SessionComponent
    where T : class
{
    #region Fields

    /// <summary>
    /// What <see cref="Content"/> is read for
    /// </summary>
    private object? _source;

    /// <summary>
    /// Cancels a reading that gives way to another
    /// </summary>
    private CancellationTokenSource _reading = new CancellationTokenSource();

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public override void Dispose()
    {
        this.Commands.PlaylistsChanged -= this.OnPlaylistsChanged;
        this._reading.Cancel();
        base.Dispose();
    }

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        base.OnInitialized();
        this.Commands.PlaylistsChanged += this.OnPlaylistsChanged;
    }

    /// <inheritdoc/>
    protected override void OnParametersSet() => this.Follow();

    /// <inheritdoc/>
    protected override void OnSessionChanged()
    {
        base.OnSessionChanged();
        this.Follow();
    }

    /// <summary>
    /// Reads the content
    /// </summary>
    /// <param name="cancellation">Cancels the reading</param>
    /// <returns>The content</returns>
    protected abstract Task<T> ReadAsync(CancellationToken cancellation);

    /// <summary>
    /// Reads the content again
    /// </summary>
    /// <returns>A task that completes when it is drawn, or the failure is</returns>
    protected async Task ReloadAsync()
    {
        this._reading.Cancel();
        this._reading = new CancellationTokenSource();
        CancellationToken cancellation = this._reading.Token;

        this.Error = null;
        this.Loading = true;
        this.StateHasChanged();
        try
        {
            T content = await this.ReadAsync(cancellation);

            if (cancellation.IsCancellationRequested)
                return;
            this.Content = content;
        }
        catch (Exception error)
        {
            if (cancellation.IsCancellationRequested)
                return;
            if (!SessionClient.IsUnanswered(error))
                throw;
            this.Error = error;
        }
        this.Loading = false;
        this.StateHasChanged();
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Reads the content of another source; while there is none, what was read stays
    /// </summary>
    private void Follow()
    {
        if (this.Source is not object source || source.Equals(this._source))
            return;
        this._source = source;
        _ = this.ReadAgainAsync();
    }

    /// <summary>
    /// Reads the content again after a change of the playlists
    /// </summary>
    private void OnPlaylistsChanged()
    {
        if (this._source is not null)
            _ = this.ReadAgainAsync();
    }

    /// <summary>
    /// Reads the content again on behalf of nobody who waits for it: what goes wrong reaches the circuit from here
    /// </summary>
    /// <returns>A task that completes when the content is drawn, or the failure is</returns>
    private async Task ReadAgainAsync()
    {
        try
        {
            await this.ReloadAsync();
        }
        catch (Exception error)
        {
            await this.DispatchExceptionAsync(error);
        }
    }

    #endregion

    #region Properties

    /// <summary>
    /// What the content is read for, as the music server and the player; <see langword="null"/> while it cannot be read
    /// </summary>
    protected abstract object? Source { get; }

    /// <summary>
    /// The content; <see langword="null"/> until it is read
    /// </summary>
    protected T? Content { get; private set; }

    /// <summary>
    /// Why the content could not be read; <see langword="null"/> for no failure
    /// </summary>
    protected Exception? Error { get; private set; }

    /// <summary>
    /// The content is being read
    /// </summary>
    protected bool Loading { get; private set; }

    /// <summary>
    /// What the browser does on the music server
    /// </summary>
    [Inject]
    protected MusicCommands Commands { get; private set; } = default!;

    #endregion
}
