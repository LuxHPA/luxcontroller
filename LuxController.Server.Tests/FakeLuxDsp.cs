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
/// The part of LuxDSP LuxController uses, on the loopback interface: the sessions, the images, the music server and its
/// players. A server started again on the same address knows none of the sessions of the one before
/// </summary>
internal sealed class FakeLuxDsp : IAsyncDisposable
{
    #region Constants

    /// <summary>
    /// The ETag of every image
    /// </summary>
    public const string ImageTag = "\"0123456789abcdef\"";

    #endregion

    #region Static fields

    /// <summary>
    /// The player as LuxDSP plays on it
    /// </summary>
    private static readonly PlayerStatus s_status = new PlayerStatus(
        "luxplayer-1", "Kitchen", null, PlayerState.Active, null, null, new ConversionPresence(true, []),
        new PlayerInfo(new PlayerVersion("1.0.0"), new PlayerPlatform("linux", null, "x86_64", null), null, null), new PlayerAddresses("192.0.2.1:9", null),
        null, null, null, null, new SourcePresence(true, null, null), null, null, false, 0);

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
    private FakeLuxDsp(string address)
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
        this._app.MapGet("/api/setup", () =>
        {
            this.Openings++;
            return Results.Json(new SetupState(this.LoginRequired, false), ApiJsonContext.Relaxed.SetupState);
        });
        this._app.MapPost("/api/auth/login", (HttpContext context) =>
        {
            string session = $"{++this.Logins}";
            this.Sessions[session] = true;
            context.Response.Cookies.Append("session", session);
            return Results.Json(new AuthSession(true, session), ApiJsonContext.Relaxed.AuthSession);
        });
        this._app.MapGet("/api/images/{key}", (string key, int size, HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "private, max-age=86400";
            context.Response.Headers.ETag = ImageTag;
            return context.Request.Headers.IfNoneMatch == ImageTag
                ? Results.StatusCode(StatusCodes.Status304NotModified)
                : Results.Text($"{key} {size}", "image/png");
        });
        this._app.MapGet("/api/player", async () =>
        {
            this.Asks++;
            await this.Informing;
            return Results.Json(
                new ControlInfo(this.MusicServerName, ControlState.Connected, false, true, false, Radio: false),
                ApiJsonContext.Relaxed.ControlInfo);
        });
        this._app.MapPost("/api/player/{id}/command", async (string id, HttpContext context) =>
        {
            PlayerCommand? command = await context.Request.ReadFromJsonAsync(ApiJsonContext.Relaxed.PlayerCommand);
            await this.Commanding;
            this.Commands.Enqueue((id, command!));
        });
        this._app.MapHub<PlayersHub>("/hubs/live");
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Starts a server
    /// </summary>
    /// <param name="address">Where it listens; a free port by default</param>
    /// <param name="loginRequired">It asks for a sign-in</param>
    /// <returns>The server</returns>
    public static async Task<FakeLuxDsp> StartAsync(string address = "http://127.0.0.1:0", bool loginRequired = false)
    {
        FakeLuxDsp server = new FakeLuxDsp(address) { LoginRequired = loginRequired };
        await server._app.StartAsync();
        return server;
    }

    /// <summary>
    /// Sends the state of a player to every connection, as LuxDSP does to those that follow it
    /// </summary>
    /// <param name="playerId">The player</param>
    /// <param name="state">What it does</param>
    /// <param name="failed">The last track that failed</param>
    public Task SendAsync(string playerId, PlayState state, FailedTrack? failed = null) =>
        this.TellAsync("Player", Told(playerId, state, failed));

    /// <summary>
    /// Sends the state of the music server to every connection
    /// </summary>
    /// <param name="state">The state</param>
    /// <param name="settings">The revision of the settings that name the music server</param>
    /// <param name="source">The music server they name</param>
    public Task SendControlAsync(ControlState state, long settings = 0, SourceSettings? source = null) =>
        this.TellAsync("Changed", ControlPlane(state, settings, source));

    /// <summary>
    /// Sends the players of the music server to every connection
    /// </summary>
    /// <param name="players">The players</param>
    public Task SendPlayersAsync(params PlayerEntry[] players) => this.TellAsync("Players", players.ToList());

    /// <summary>
    /// The one player of LuxDSP
    /// </summary>
    /// <param name="id">Its id on the music server</param>
    /// <returns>The player</returns>
    public static PlayerEntry Kitchen(string id) => new PlayerEntry(id, "Kitchen", false, "luxplayer-1");

    /// <inheritdoc/>
    public ValueTask DisposeAsync() => this._app.DisposeAsync();

    #endregion

    #region Private methods

    /// <summary>
    /// Sends a message to every connection
    /// </summary>
    /// <param name="message">The name of the message</param>
    /// <param name="value">What it carries</param>
    private Task TellAsync(string message, object value) =>
        this._app.Services.GetRequiredService<IHubContext<PlayersHub>>().Clients.All.SendAsync(message, value, ++this.Revision);

    /// <summary>
    /// A control plane without players of its own
    /// </summary>
    /// <param name="state">The state of the music server</param>
    /// <param name="settings">The revision of the settings</param>
    /// <param name="source">The music server they name</param>
    /// <returns>The control plane</returns>
    private static ControlSnapshot ControlPlane(
        ControlState state, long settings = 0, SourceSettings? source = null) => new ControlSnapshot(
        [s_status], [],
        new RuntimeSettings(settings, source, 0,
            new EngineSettings { MultiThreaded = false, Backend = new EngineBackend.Cpu() }), 0, state);

    /// <summary>
    /// The state of a player without a track
    /// </summary>
    /// <param name="playerId">The player</param>
    /// <param name="state">What it does</param>
    /// <param name="failed">The last track that failed</param>
    /// <returns>The state</returns>
    private static PlayerSnapshot Told(string playerId, PlayState state, FailedTrack? failed = null) => new PlayerSnapshot(
        new ControlPlayer(playerId, playerId, state, [], false, RepeatMode.Off, RadioState.Off, new PlayerVolume(VolumeKind.Fixed, null, null, false)),
        null,
        new QueueSummary(0, null, null, "1"),
        Failed: failed);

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
    /// It asks for a sign-in, as through the proxy
    /// </summary>
    public bool LoginRequired { get; set; }

    /// <summary>
    /// The commands it took, each with its player
    /// </summary>
    public ConcurrentQueue<(string Player, PlayerCommand Command)> Commands { get; } =
        new ConcurrentQueue<(string Player, PlayerCommand Command)>();

    /// <summary>
    /// What the answer to a command waits for
    /// </summary>
    public Task Commanding { get; set; } = Task.CompletedTask;

    /// <summary>
    /// The name of the music server
    /// </summary>
    public string MusicServerName { get; set; } = "Music";

    /// <summary>
    /// The times a client asked to open a session, also those that ended at the sign-in
    /// </summary>
    public int Openings { get; private set; }

    /// <summary>
    /// The sessions opened
    /// </summary>
    public int Logins { get; private set; }

    /// <summary>
    /// The player each open connection follows; empty for none
    /// </summary>
    public ConcurrentDictionary<string, string> Followed { get; } = new ConcurrentDictionary<string, string>();

    /// <summary>
    /// What the answer to who asks the list of the players waits for
    /// </summary>
    public Task Listing { get; set; } = Task.CompletedTask;

    /// <summary>
    /// What the answer to who follows a player waits for
    /// </summary>
    public Task Following { get; set; } = Task.CompletedTask;

    /// <summary>
    /// What the answer to who asks what the music server offers waits for
    /// </summary>
    public Task Informing { get; set; } = Task.CompletedTask;

    /// <summary>
    /// The times it was asked what the music server offers
    /// </summary>
    public int Asks { get; private set; }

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
        /// The control plane
        /// </summary>
        /// <returns>Its state, with the music server connected</returns>
        public LiveSnapshot Snapshot() => new LiveSnapshot(ControlPlane(ControlState.Connected), ++server.Revision);

        /// <summary>
        /// Follows a player
        /// </summary>
        /// <param name="playerId">The player</param>
        /// <returns>Its state, stopped</returns>
        public async Task<PlayerLive> Follow(string playerId)
        {
            await server.Following;
            server.Followed[this.Context.ConnectionId] = playerId;
            return new PlayerLive(Told(playerId, PlayState.Stopped), ++server.Revision);
        }

        /// <summary>
        /// The players
        /// </summary>
        /// <returns>One player</returns>
        public async Task<PlayerListLive> Players()
        {
            await server.Listing;
            return new PlayerListLive([Kitchen("kitchen")], ++server.Revision);
        }
    }

    #endregion
}
