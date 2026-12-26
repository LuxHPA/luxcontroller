// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;
using LuxHPA.Api.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace LuxController.Server.Tests;

/// <summary>
/// The part of LuxDSP LuxController uses, on the loopback interface: the sessions, the images and the players of the
/// live hub. A server started again on the same address knows none of the sessions of the one before
/// </summary>
internal sealed class FakeLuxDsp : IAsyncDisposable
{
    #region Constants

    /// <summary>
    /// The ETag of every image
    /// </summary>
    public const string ImageTag = "\"0123456789abcdef\"";

    #endregion

    #region Fields

    /// <summary>
    /// The host
    /// </summary>
    private readonly WebApplication _app;

    #endregion

    #region Constructor

    /// <summary>
    /// Builds the server
    /// </summary>
    /// <param name="address">Where it listens</param>
    /// <param name="loginRequired">It asks for a sign-in</param>
    private FakeLuxDsp(string address, bool loginRequired)
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls(address);
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(this);
        builder.Services.AddSignalR().AddJsonProtocol(json => json.PayloadSerializerOptions = ApiJsonContext.Relaxed.Options);
        this._app = builder.Build();
        this._app.Use((context, next) =>
        {
            string path = context.Request.Path;
            if (path is "/api/setup" or "/api/auth/login" || (context.Request.Cookies["session"] is string session && this.Sessions.ContainsKey(session)))
                return next(context);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        });
        // The member no version knows stands for those of a newer LuxDSP
        this._app.MapGet("/api/setup", () => Results.Json(new { login_required = loginRequired, wizard_required = false, newer = 1 }));
        this._app.MapPost("/api/auth/login", (HttpContext context) =>
        {
            string session = $"{++this.Logins}";
            this.Sessions[session] = true;
            context.Response.Cookies.Append("session", session);
            return Results.Json(new AuthSession(true, session), ApiJsonContext.Relaxed.AuthSession);
        });
        this._app.MapGet("/api/player", () => Results.Json(
            new ControlInfo("LMS", ControlState.Connected, false, true, false), ApiJsonContext.Relaxed.ControlInfo));
        this._app.MapGet("/api/images/{key}", (string key, int size, HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "private, max-age=86400";
            context.Response.Headers.ETag = ImageTag;
            return context.Request.Headers.IfNoneMatch == ImageTag
                ? Results.StatusCode(StatusCodes.Status304NotModified)
                : Results.Text($"{key} {size}", "image/png");
        });
        this._app.MapHub<PlayersHub>("/hubs/live");
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Starts a server
    /// </summary>
    /// <param name="address">Where it listens; a free port by default</param>
    /// <param name="loginRequired">It asks for a sign-in, as LuxDSP does through a proxy</param>
    /// <returns>The server</returns>
    public static async Task<FakeLuxDsp> StartAsync(string address = "http://127.0.0.1:0", bool loginRequired = false)
    {
        FakeLuxDsp server = new FakeLuxDsp(address, loginRequired);
        await server._app.StartAsync();
        return server;
    }

    /// <summary>
    /// Sends the state of a player to every connection, as LuxDSP does to those that follow it
    /// </summary>
    /// <param name="playerId">The player</param>
    /// <param name="state">What it does</param>
    public Task SendAsync(string playerId, PlayState state) =>
        this._app.Services.GetRequiredService<IHubContext<PlayersHub>>().Clients.All.SendAsync("Player", Snapshot(playerId, state), ++this.Revision);

    /// <inheritdoc/>
    public ValueTask DisposeAsync() => this._app.DisposeAsync();

    #endregion

    #region Private methods

    /// <summary>
    /// The state of a player without a track
    /// </summary>
    /// <param name="playerId">The player</param>
    /// <param name="state">What it does</param>
    /// <returns>The state</returns>
    private static PlayerSnapshot Snapshot(string playerId, PlayState state) => new PlayerSnapshot(
        new ControlPlayer(playerId, playerId, state, [], false, RepeatMode.Off, RadioState.Off, new PlayerVolume(VolumeKind.Fixed, null, null, false)),
        null,
        new QueueSummary(0, null, null, "1"));

    #endregion

    #region Properties

    /// <summary>
    /// The root of the server
    /// </summary>
    public Uri Address => new Uri(this._app.Urls.Single());

    /// <summary>
    /// The sessions it takes
    /// </summary>
    public ConcurrentDictionary<string, bool> Sessions { get; } = new ConcurrentDictionary<string, bool>();

    /// <summary>
    /// The sessions opened
    /// </summary>
    public int Logins { get; private set; }

    /// <summary>
    /// The player each open connection follows; empty for none
    /// </summary>
    public ConcurrentDictionary<string, string> Followed { get; } = new ConcurrentDictionary<string, string>();

    /// <summary>
    /// The last revision
    /// </summary>
    public ulong Revision { get; private set; }

    #endregion

    #region Nested classes

    /// <summary>
    /// The players of the live hub
    /// </summary>
    /// <param name="server">The server</param>
    private sealed class PlayersHub(FakeLuxDsp server) : Hub
    {
        /// <inheritdoc/>
        public override Task OnConnectedAsync()
        {
            server.Followed[this.Context.ConnectionId] = string.Empty;
            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public override Task OnDisconnectedAsync(Exception? exception)
        {
            server.Followed.TryRemove(this.Context.ConnectionId, out _);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Follows a player
        /// </summary>
        /// <param name="playerId">The player</param>
        /// <returns>Its state, stopped</returns>
        public PlayerLive Follow(string playerId)
        {
            server.Followed[this.Context.ConnectionId] = playerId;
            return new PlayerLive(Snapshot(playerId, PlayState.Stopped), ++server.Revision);
        }

        /// <summary>
        /// The players
        /// </summary>
        /// <returns>One player</returns>
        public PlayerListLive Players() => new PlayerListLive([new PlayerEntry("kitchen", "Kitchen", false, "luxplayer-1")], ++server.Revision);
    }

    #endregion
}
