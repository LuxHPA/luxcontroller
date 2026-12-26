// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;
using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxController.Server.Link;

/// <summary>
/// The API of the LuxDSP at an address, over the one session every browser shares. LuxDSP opens it without a password to
/// the home network; a session it no longer takes is replaced by a new one, opened once for the requests refused together
/// </summary>
public sealed class LuxDspClient : MusicClient
{
    #region Fields

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Lets one opening of the session at a time
    /// </summary>
    private readonly SemaphoreSlim _opening = new SemaphoreSlim(1, 1);

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the client of an address, without a session
    /// </summary>
    /// <param name="address">The root of LuxDSP</param>
    /// <param name="logger">The log</param>
    public LuxDspClient(Uri address, ILogger<LuxDspClient> logger)
        : this(address, new CookieContainer(), logger)
    {
    }

    /// <summary>
    /// Creates the client of an address over the cookies that will hold its session
    /// </summary>
    /// <param name="address">The root of LuxDSP</param>
    /// <param name="cookies">The cookies</param>
    /// <param name="logger">The log</param>
    private LuxDspClient(Uri address, CookieContainer cookies, ILogger logger)
        : base(
            new HttpClient(new SocketsHttpHandler { CookieContainer = cookies }) { BaseAddress = address, Timeout = TimeSpan.FromSeconds(30) },
            Json.Options)
    {
        this.Address = address;
        this.Cookies = cookies;
        this._logger = logger;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Whether a request failed because LuxDSP is out of reach, or answers as something else does
    /// </summary>
    /// <param name="error">The failure</param>
    /// <returns>True for a LuxDSP that does not answer</returns>
    public static bool IsUnanswered(Exception error) => error is HttpRequestException or ApiException or TaskCanceledException;

    /// <summary>
    /// Opens a session in place of a refused one, unless another one is open already
    /// </summary>
    /// <param name="refused">The session LuxDSP refused; <see langword="null"/> for the first</param>
    /// <param name="cancellationToken">Stops the opening</param>
    /// <returns><see cref="LinkState.Open"/>, or why no session is open</returns>
    public async Task<LinkState> OpenAsync(AuthSession? refused, CancellationToken cancellationToken)
    {
        try
        {
            return await this.RenewAsync(refused, cancellationToken) ? LinkState.Open : LinkState.LoginNeeded;
        }
        catch (Exception error)
        {
            if (!IsUnanswered(error) || cancellationToken.IsCancellationRequested)
                throw;
            this._logger.LogDebug("session of LuxDSP not opened: {Error}", error.Message);
            return LinkState.Unreachable;
        }
    }

    /// <summary>
    /// Asks for an image of the music server
    /// </summary>
    /// <param name="key">The key of the image</param>
    /// <param name="size">The side in pixels of the square the image is scaled to fit</param>
    /// <param name="held">The <c>If-None-Match</c> of the copy the browser holds, if any</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The answer, whatever its status, with the image still to read; the caller disposes it</returns>
    public async Task<HttpResponseMessage> ImageAsync(string key, int size, string? held, CancellationToken cancellationToken)
    {
        AuthSession? session = this.Session;
        HttpResponseMessage answer = await this.RequestImageAsync(key, size, held, cancellationToken);

        if (answer.StatusCode != HttpStatusCode.Unauthorized)
            return answer;
        answer.Dispose();
        await this.RenewAsync(session, cancellationToken);
        return await this.RequestImageAsync(key, size, held, cancellationToken);
    }

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override async Task<bool> RenewAsync(AuthSession? refused, CancellationToken cancellationToken)
    {
        await this._opening.WaitAsync(cancellationToken);
        try
        {
            if (this.Session is not null && !ReferenceEquals(this.Session, refused))
                return true;

            // Through a proxy LuxDSP counts a login without a password among the wrong ones, which close its remote access
            SetupState setup = await this.ReadAsync(await this.Http.GetAsync("api/setup", cancellationToken), Json.SetupState, cancellationToken);
            if (setup.LoginRequired)
                return false;
            this.Session = await this.RequestSessionAsync("api/auth/login", new LoginRequest(string.Empty), cancellationToken);
            return true;
        }
        finally
        {
            this._opening.Release();
        }
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Sends the request of an image once
    /// </summary>
    /// <param name="key">The key of the image</param>
    /// <param name="size">The side in pixels of the square the image is scaled to fit</param>
    /// <param name="held">The <c>If-None-Match</c> of the copy the browser holds, if any</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The answer, with the image still to read</returns>
    private async Task<HttpResponseMessage> RequestImageAsync(string key, int size, string? held, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new HttpRequestMessage(
            HttpMethod.Get, FormattableString.Invariant($"api/images/{Uri.EscapeDataString(key)}?size={size}"));

        if (held is not null)
            request.Headers.TryAddWithoutValidation("If-None-Match", held);
        return await this.Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The JSON of the API, with the members this version does not know skipped, so that a newer LuxDSP stays readable
    /// </summary>
    public static ApiJsonContext Json { get; } = new ApiJsonContext(
        new JsonSerializerOptions(ApiJsonContext.Relaxed.Options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip });

    /// <summary>
    /// The root of LuxDSP
    /// </summary>
    public Uri Address { get; }

    /// <summary>
    /// The cookies of LuxDSP, the one of the session among them
    /// </summary>
    public CookieContainer Cookies { get; }

    /// <summary>
    /// The session open now; <see langword="null"/> before the first
    /// </summary>
    public AuthSession? CurrentSession => this.Session;

    #endregion
}
