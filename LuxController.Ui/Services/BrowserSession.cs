// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Localization;
using LuxHPA.Api;
using LuxHPA.Api.Client;
using LuxHPA.Api.Presentation;
using LuxHPA.Design.Web.Services;
using Microsoft.Extensions.Localization;

namespace LuxController.Ui.Services;

/// <summary>
/// What a browser commands: its player, chosen among those of the music server and kept for the next visit, and what is in
/// the way. Its members are used, and its events come, on the dispatcher of the pages
/// </summary>
public sealed class BrowserSession : IDisposable
{
    #region Fields

    /// <summary>
    /// The link to LuxDSP
    /// </summary>
    private readonly ILuxDspLink _link;

    /// <summary>
    /// The live state of LuxDSP
    /// </summary>
    private readonly IPlayerHub _hub;

    /// <summary>
    /// Keeps the choices in the browser
    /// </summary>
    private readonly ControllerScript _script;

    /// <summary>
    /// The texts
    /// </summary>
    private readonly IStringLocalizer<Strings> _texts;

    /// <summary>
    /// Runs an action on the dispatcher of the pages
    /// </summary>
    private Func<Action, Task> _dispatch = default!;

    /// <summary>
    /// The language and the formats of the browser
    /// </summary>
    private BrowserCulture _culture = default!;

    /// <summary>
    /// The player watched; <see langword="null"/> for none
    /// </summary>
    private IPlayerWatch? _watch;

    /// <summary>
    /// The circuit ended; a change can still be on its way to the dispatcher
    /// </summary>
    private bool _disposed;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the session of a circuit
    /// </summary>
    /// <param name="link">The link to LuxDSP</param>
    /// <param name="hub">The live state of LuxDSP</param>
    /// <param name="script">Keeps the choices in the browser</param>
    /// <param name="texts">The texts</param>
    public BrowserSession(ILuxDspLink link, IPlayerHub hub, ControllerScript script, IStringLocalizer<Strings> texts)
    {
        this._link = link;
        this._hub = hub;
        this._script = script;
        this._texts = texts;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Starts from the choices the browser kept
    /// </summary>
    /// <param name="kept">The choices</param>
    /// <param name="dispatch">Runs an action on the dispatcher of the pages</param>
    public void Start(KeptChoices kept, Func<Action, Task> dispatch)
    {
        this._dispatch = dispatch;
        this._culture = new BrowserCulture();
        this.PlayerId = kept.PlayerId;
        this.PlayerName = kept.PlayerName;
        this.Library = kept.Library;
        this._link.Changed += this.OnChanged;
        this._hub.Changed += this.OnChanged;
        this.Refresh();
    }

    /// <summary>
    /// Commands a player from now on, and at the next visit
    /// </summary>
    /// <param name="player">The player</param>
    /// <returns>A task that completes when the browser keeps the choice</returns>
    public async Task ChooseAsync(PlayerEntry player)
    {
        this.PlayerId = player.LuxDspPlayerId;
        this.PlayerName = player.Name;
        this.Refresh();
        await this._script.KeepAsync(KeptChoices.PlayerIdCookie, player.LuxDspPlayerId);
        await this._script.KeepAsync(KeptChoices.PlayerNameCookie, player.Name);
    }

    /// <summary>
    /// Remembers the list of the library open, now and at the next visit
    /// </summary>
    /// <param name="list">Its address</param>
    /// <returns>A task that completes when the browser keeps it</returns>
    public Task OpenLibraryAsync(string list)
    {
        if (list == this.Library)
            return Task.CompletedTask;
        this.Library = list;
        this.Changed?.Invoke();
        return this._script.KeepAsync(KeptChoices.LibraryCookie, list);
    }

    /// <summary>
    /// Reads <see cref="Status"/>
    /// </summary>
    /// <param name="changed">Told each change of the statuses, on the dispatcher of the pages</param>
    /// <returns>What stops the reading when it is disposed</returns>
    public IDisposable WatchStatus(Action changed) => this._hub.WatchStatuses(() => this.Post(changed));

    /// <inheritdoc/>
    public void Dispose()
    {
        this._disposed = true;
        this._link.Changed -= this.OnChanged;
        this._hub.Changed -= this.OnChanged;
        this._watch?.Dispose();
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Takes a change of the link, of the hub or of the player watched
    /// </summary>
    private void OnChanged() => this.Post(this.Refresh);

    /// <summary>
    /// Takes the failure of a track of the player watched
    /// </summary>
    /// <param name="title">The title of the track</param>
    private void OnTrackFailed(string title) => this.Post(() => this.TrackFailed?.Invoke(title));

    /// <summary>
    /// Takes a change from the thread it happened on, which knows nothing of the language of the browser
    /// </summary>
    /// <param name="take">What takes it, on the dispatcher of the pages</param>
    private void Post(Action take) => this._dispatch(() => this._culture.Run(take));

    /// <summary>
    /// Finds the player chosen on the music server, which can give it another id, and watches it. While LuxDSP does not
    /// answer the last player stays watched
    /// </summary>
    private void Refresh()
    {
        if (this._disposed)
            return;

        PlayerEntry? listed = this._hub.Players.FirstOrDefault(player => player.LuxDspPlayerId == this.PlayerId);

        if (listed is not null)
            this.PlayerName = listed.Name;
        if (listed?.Id != this.MusicPlayerId && (listed is not null || this._hub.Live))
        {
            this._watch?.Dispose();
            this.MusicPlayerId = listed?.Id;
            this._watch = listed is null ? null : this._hub.Watch(listed.Id, this.OnChanged, this.OnTrackFailed);
        }
        this.Changed?.Invoke();
    }

    #endregion

    #region Properties

    /// <summary>
    /// The id on LuxDSP of the player chosen; <see langword="null"/> before the first choice
    /// </summary>
    public string? PlayerId { get; private set; }

    /// <summary>
    /// The name of the player chosen
    /// </summary>
    public string? PlayerName { get; private set; }

    /// <summary>
    /// The id of the player chosen on the music server; <see langword="null"/> while it is not listed
    /// </summary>
    public string? MusicPlayerId { get; private set; }

    /// <summary>
    /// The address of the last list of the library opened
    /// </summary>
    public string Library { get; private set; } = Addresses.Library[0];

    /// <summary>
    /// The player chosen, as LuxDSP told it last; <see langword="null"/> while it is not listed
    /// </summary>
    public PlayerView? Player => this._watch?.Current;

    /// <summary>
    /// The player chosen as LuxDSP plays on it, with its signal path; <see langword="null"/> while nothing reads it or it is
    /// not connected
    /// </summary>
    public PlayerStatus? Status => this._hub.Statuses.FirstOrDefault(player => player.Id == this.PlayerId);

    /// <summary>
    /// The players of the music server
    /// </summary>
    public IReadOnlyList<PlayerEntry> Players => this._hub.Players;

    /// <summary>
    /// What the music server offers, while it is connected
    /// </summary>
    public ControlInfo? Info => this._hub.Info;

    /// <summary>
    /// The API of LuxDSP, while the link is open
    /// </summary>
    public MusicClient? Client => this._link.Client;

    /// <summary>
    /// The API of LuxDSP for a reading, which fails as one LuxDSP did not answer while the link is not open
    /// </summary>
    /// <exception cref="HttpRequestException">The link is not open</exception>
    public MusicClient Reader => this.Client ?? throw new HttpRequestException("The link to LuxDSP is not open");

    /// <summary>
    /// The root of LuxDSP, while the link is open
    /// </summary>
    public Uri? LuxDsp => this._link.Address;

    /// <summary>
    /// The state of LuxDSP has arrived, though it can be the last one before an interruption
    /// </summary>
    public bool Linked => this._hub.Control is not null;

    /// <summary>
    /// LuxDSP stopped answering and is being reached again: what is shown is its last state
    /// </summary>
    public bool Reconnecting => this.Linked && (!this._hub.Live || this.Player is { Snapshot: not null, Live: false });

    /// <summary>
    /// What is in the way
    /// </summary>
    public SessionProblem Problem => this._hub.Control switch
    {
        ControlState.Connected when this.PlayerId is null || this.MusicPlayerId is not null => SessionProblem.None,
        ControlState.Connected => this.Info is null ? SessionProblem.Connecting : SessionProblem.PlayerMissing,
        ControlState.Connecting => SessionProblem.Connecting,
        ControlState.None => SessionProblem.NoControl,
        ControlState.CredentialsRejected => SessionProblem.CredentialsRejected,
        ControlState.Unreachable => SessionProblem.ControlUnreachable,
        _ => this._link.State switch
        {
            LinkState.NotFound => SessionProblem.NotFound,
            LinkState.Several => SessionProblem.Several,
            LinkState.Unreachable => SessionProblem.Unreachable,
            LinkState.LoginNeeded => SessionProblem.LoginNeeded,
            _ => SessionProblem.Connecting,
        },
    };

    /// <summary>
    /// <see cref="Problem"/> in words; <see langword="null"/> when nothing is in the way
    /// </summary>
    public string? Cause => this.Problem switch
    {
        SessionProblem.None => null,
        SessionProblem.NotFound => this._texts["problems.notFound"].Value,
        SessionProblem.Several => this._texts["problems.several"].Value,
        SessionProblem.Unreachable => this._texts["server.unreachable"].Value,
        SessionProblem.LoginNeeded => this._texts["problems.loginNeeded"].Value,
        SessionProblem.NoControl => this._texts.Cause(ControlState.None),
        SessionProblem.CredentialsRejected => this._texts.Cause(ControlState.CredentialsRejected),
        SessionProblem.ControlUnreachable => this._texts.Cause(ControlState.Unreachable),
        SessionProblem.PlayerMissing => this._texts["server.targetMissing", this.PlayerName!, this.Info!.MusicServerName].Value,
        _ when this._hub.Control == ControlState.Connecting => this._texts.Cause(ControlState.Connecting),
        _ => this._texts["server.connecting"].Value,
    };

    #endregion

    #region Events

    /// <summary>
    /// A property changed
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// The player chosen could not play a track, told with its title
    /// </summary>
    public event Action<string>? TrackFailed;

    #endregion
}
