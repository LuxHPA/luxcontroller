// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;
using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using System.Net;

namespace LuxController.Server.Link;

/// <summary>
/// The API of the LuxDSP at an address, over the one session every browser shares
/// </summary>
public sealed class LuxDspClient : SessionClient
{
    #region Fields

    /// <summary>
    /// LuxDSP asked for a sign-in
    /// </summary>
    private volatile bool _loginNeeded;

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
            ApiJsonContext.Tolerant.Options,
            logger)
    {
        this.Address = address;
        this.Cookies = cookies;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Asks for an image of the music server
    /// </summary>
    /// <param name="key">The key of the image</param>
    /// <param name="size">The side in pixels of the square the image is scaled to fit</param>
    /// <param name="held">The <c>If-None-Match</c> of the copy the browser holds, if any</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The answer, whatever its status, with the image still to read; the caller disposes it</returns>
    public Task<HttpResponseMessage> ImageAsync(string key, int size, string? held, CancellationToken cancellationToken)
    {
        return this.SendRenewingAsync(() =>
        {
            HttpRequestMessage request = new HttpRequestMessage(
                HttpMethod.Get, FormattableString.Invariant($"api/images/{Uri.EscapeDataString(key)}?size={size}"));

            if (held is not null)
                request.Headers.TryAddWithoutValidation("If-None-Match", held);
            return request;
        }, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override Task<AuthSession?> OpenRemoteAsync(Uri address, CancellationToken cancellationToken)
    {
        this._loginNeeded = true;
        return base.OpenRemoteAsync(address, cancellationToken);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The root of LuxDSP
    /// </summary>
    public Uri Address { get; }

    /// <summary>
    /// The cookies of LuxDSP, the one of the session among them
    /// </summary>
    public CookieContainer Cookies { get; }

    /// <summary>
    /// LuxDSP asked for a sign-in, at the first session or in place of one it no longer takes
    /// </summary>
    public bool LoginNeeded => this._loginNeeded;

    /// <summary>
    /// The session open now; <see langword="null"/> before the first
    /// </summary>
    public AuthSession? CurrentSession => this.Session;

    #endregion
}
