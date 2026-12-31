// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;
using LuxHPA.Api.Client;
using LuxHPA.Api.Live;
using Microsoft.AspNetCore.Http.Connections.Client;

namespace LuxController.Server.Link;

/// <summary>
/// A connection to the live hub of a LuxDSP over the session of its client. When LuxDSP refuses the session, the
/// connection opens again on a new one
/// </summary>
public sealed class LuxDspConnection : LiveConnection, IAsyncDisposable
{
    #region Fields

    /// <summary>
    /// The LuxDSP of the connection
    /// </summary>
    private readonly LuxDspClient _client;

    /// <summary>
    /// Stops the connection and its attempts
    /// </summary>
    private readonly CancellationTokenSource _stop = new CancellationTokenSource();

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Stops the readings on the connection once it drops or opens again
    /// </summary>
    private CancellationTokenSource _opening = new CancellationTokenSource();

    /// <summary>
    /// The session the connection opened with
    /// </summary>
    private AuthSession? _session;

    /// <summary>
    /// The refusals in a row, each of which waits longer
    /// </summary>
    private long _refusals;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the connection, still closed
    /// </summary>
    /// <param name="client">The LuxDSP of the connection</param>
    /// <param name="logger">The log</param>
    public LuxDspConnection(LuxDspClient client, ILogger<LuxDspConnection> logger)
        : base(LiveJsonContext.Messages, logger)
    {
        this._client = client;
        this._logger = logger;
        this.Opened += () =>
        {
            this._refusals = 0;
            this._opening.Cancel();
            this._opening = CancellationTokenSource.CreateLinkedTokenSource(this.Stopping);
        };
        this.Interrupted += () => this._opening.Cancel();
        this.Refused += () => _ = this.ReopenAsync();
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Opens the connection in the background, and keeps it open until it is disposed
    /// </summary>
    public void Open() => _ = this.StartAsync(this.Stopping);

    /// <summary>
    /// Reads something of LuxDSP on the connection open now, again after each failure, until it is read or the
    /// connection drops: the next opening then reads anew
    /// </summary>
    /// <param name="read">The reading, which stops with the token</param>
    /// <returns>A task that completes when it is read or the connection dropped</returns>
    public async Task ReadAsync(Func<CancellationToken, Task> read)
    {
        CancellationToken open = this._opening.Token;

        for (long attempts = 0; !open.IsCancellationRequested; attempts++)
        {
            try
            {
                await read(open);
                return;
            }
            catch (Exception error)
            {
                if (open.IsCancellationRequested)
                    return;
                this._logger.LogWarning(error, "state of LuxDSP not read");
            }
            await Task.Delay(LiveRetry.Delay(attempts), open).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await this._stop.CancelAsync();
        await this.StopAsync();
    }

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override ValueTask<Action<HttpConnectionOptions>> AccessAsync()
    {
        this._session = this._client.CurrentSession;
        return ValueTask.FromResult<Action<HttpConnectionOptions>>(options => options.Cookies = this._client.Cookies);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Opens the connection again once a session takes the place of the refused one
    /// </summary>
    /// <returns>A task that completes when the connection opened, or was refused again</returns>
    private async Task ReopenAsync()
    {
        long attempts = this._refusals++;

        do
            await Task.Delay(LiveRetry.Delay(attempts++), this.Stopping);
        while (await this._client.ReplaceSessionAsync(this._session, this.Stopping) != SessionOutcome.Open);
        await this.StartAsync(this.Stopping);
    }

    #endregion

    #region Properties

    /// <summary>
    /// Fires when the connection is disposed
    /// </summary>
    public CancellationToken Stopping => this._stop.Token;

    /// <inheritdoc/>
    protected override Uri Address => this._client.Address;

    #endregion
}
