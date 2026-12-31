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
/// What a browser does on its player and on the music server, one item or more at a time; the failures show in a snackbar,
/// with what the page does not show by itself
/// </summary>
/// <param name="session">What the browser commands</param>
/// <param name="toasts">Shows the outcomes</param>
/// <param name="texts">The texts</param>
public sealed class MusicCommands(BrowserSession session, Toasts toasts, IStringLocalizer<Strings> texts)
{
    #region Constants

    /// <summary>
    /// The key of the text of a command the player did not take
    /// </summary>
    public const string CommandFailure = "player.commandFailed";

    /// <summary>
    /// The key of the text of a playlist the music server did not change
    /// </summary>
    public const string PlaylistFailure = "player.playlistFailed";

    #endregion

    #region Public methods

    /// <summary>
    /// Sends a command to the player chosen
    /// </summary>
    /// <param name="command">The command</param>
    /// <param name="failure">The key of the text of a failure</param>
    /// <returns>Whether the player took the command; otherwise the failure is shown</returns>
    public Task<bool> SendAsync(PlayerCommand command, string failure = CommandFailure) =>
        this.RunOnPlayerAsync(failure, (client, player) => client.CommandAsync(player, command, CancellationToken.None));

    /// <summary>
    /// Plays items on the player chosen; those that go in the queue, which the page does not show, are confirmed
    /// </summary>
    /// <param name="items">The items, in their order</param>
    /// <param name="action">The way of playing them</param>
    /// <returns>A task that completes when the music server took them or the failure is shown</returns>
    public async Task PlayAsync(IReadOnlyList<MusicItem> items, ItemAction action)
    {
        bool played = await this.RunOnPlayerAsync(MusicActions.PlayFailedKey(action), (client, player) => client.PlayAsync(player, Refs(items), action, CancellationToken.None));

        if (played && MusicActions.PlayedKey(action) is string confirmation)
            await toasts.SuccessAsync(texts[confirmation]);
    }

    /// <summary>
    /// Plays an album or a playlist on the player chosen from one of its tracks on
    /// </summary>
    /// <param name="list">The album or the playlist</param>
    /// <param name="track">The place of the track</param>
    /// <returns>A task that completes when the music server took it or the failure is shown</returns>
    public Task PlayFromAsync(MusicItem list, int track) =>
        this.RunOnPlayerAsync(MusicActions.PlayFailedKey(ItemAction.PlayNow), (client, player) => client.PlayAsync(player, new ItemPlay(list.Ref, ItemAction.PlayNow, track), CancellationToken.None));

    /// <summary>
    /// Adds the tracks of items at the end of a playlist, and confirms it
    /// </summary>
    /// <param name="playlist">The playlist</param>
    /// <param name="items">The items, in their order</param>
    /// <returns>Whether the music server added them; otherwise the failure is shown</returns>
    public async Task<bool> AddToPlaylistAsync(Playlist playlist, IReadOnlyList<MusicItem> items)
    {
        bool added = await this.ChangePlaylistsAsync(client => client.AddToPlaylistAsync(playlist.Ref, Refs(items), CancellationToken.None));

        if (added)
            await toasts.SuccessAsync(texts["player.addedToPlaylist", playlist.Name]);
        return added;
    }

    /// <summary>
    /// Saves the queue of the player chosen as a playlist, and confirms it
    /// </summary>
    /// <param name="name">The name of the playlist</param>
    /// <returns>Whether the music server saved it; otherwise the failure is shown</returns>
    public async Task<bool> SaveQueueAsync(string name)
    {
        bool saved = await this.SendAsync(new PlayerCommand.SaveQueue(name));

        this.PlaylistsChanged?.Invoke();
        if (saved)
            await toasts.SuccessAsync(texts["player.queueSaved", name]);
        return saved;
    }

    /// <summary>
    /// Creates an empty playlist
    /// </summary>
    /// <param name="name">Its name</param>
    /// <returns>The playlist; <see langword="null"/> when the failure is shown</returns>
    public async Task<Playlist?> CreatePlaylistAsync(string name)
    {
        Playlist? created = null;

        await this.ChangePlaylistsAsync(async client => created = await client.CreatePlaylistAsync(name, CancellationToken.None));
        return created;
    }

    /// <summary>
    /// Renames or deletes a playlist
    /// </summary>
    /// <param name="playlist">The playlist</param>
    /// <param name="edit">The edit</param>
    /// <returns>Whether the music server did it; otherwise the failure is shown</returns>
    public Task<bool> EditPlaylistAsync(Playlist playlist, PlaylistEdit edit) =>
        this.ChangePlaylistsAsync(client => client.EditPlaylistAsync(playlist.Ref, edit, CancellationToken.None));

    /// <summary>
    /// Moves or removes tracks of a list
    /// </summary>
    /// <param name="list">How the list is edited</param>
    /// <param name="isCurrent">Tells whether the tracks are still where the page shows them</param>
    /// <param name="edit">The change</param>
    /// <returns>Whether the music server did it; otherwise the failure is shown</returns>
    public async Task<bool> EditTracksAsync(ListEdits list, Func<Task<bool>> isCurrent, Func<MusicClient, Task> edit)
    {
        bool current = false;
        bool done = await this.RunAsync(list.FailedKey, async client =>
        {
            current = await isCurrent();
            if (current)
                await edit(client);
        });

        if (done && !current)
            await this.ShowChangedAsync(list);
        return done && current;
    }

    /// <summary>
    /// Shows that an edit of a list was not made, as the list changed in the meantime
    /// </summary>
    /// <param name="list">How the list is edited</param>
    /// <returns>A task that completes when it is shown</returns>
    public Task ShowChangedAsync(ListEdits list) => toasts.ErrorAsync(texts[list.FailedKey], texts[list.ChangedKey]);

    /// <summary>
    /// Asks something to LuxDSP
    /// </summary>
    /// <param name="failure">The key of the text of a failure</param>
    /// <param name="work">What is asked</param>
    /// <returns>Whether LuxDSP did it; otherwise the failure is shown</returns>
    public async Task<bool> RunAsync(string failure, Func<MusicClient, Task> work)
    {
        try
        {
            await work(session.Reader);
            return true;
        }
        catch (Exception error)
        {
            if (!SessionClient.IsUnanswered(error))
                throw;
            await toasts.ErrorAsync(texts.Failure(texts[failure], error));
            return false;
        }
    }

    /// <summary>
    /// Shows that a part of a page could not be read, with the way to read it again
    /// </summary>
    /// <param name="error">The failure</param>
    /// <param name="retry">Reads it again</param>
    /// <param name="closed">Told when the failure is no longer shown, after the start of <paramref name="retry"/> when it is asked</param>
    /// <returns>A task that completes when the failure is shown</returns>
    public Task ReadFailedAsync(Exception error, Func<Task> retry, Action? closed = null) =>
        toasts.ErrorAsync(texts["player.browseFailed"], texts.Cause(error), new ToastAction(texts["common.retry"], retry, closed));

    /// <summary>
    /// Shows that the player chosen could not play a track
    /// </summary>
    /// <param name="title">The title of the track</param>
    public void ShowTrackFailure(string title) => _ = toasts.ErrorAsync(texts.TrackFailure(title));

    #endregion

    #region Private methods

    /// <summary>
    /// Asks something to LuxDSP for the player chosen, which can leave the list between the drawing of a command and its press
    /// </summary>
    /// <param name="failure">The key of the text of a failure</param>
    /// <param name="work">What is asked, for the id of the player on the music server</param>
    /// <returns>Whether LuxDSP did it; otherwise the failure is shown</returns>
    private async Task<bool> RunOnPlayerAsync(string failure, Func<MusicClient, string, Task> work)
    {
        if (session.MusicPlayerId is string player)
            return await this.RunAsync(failure, client => work(client, player));
        await toasts.ErrorAsync(texts[failure]);
        return false;
    }

    /// <summary>
    /// Changes the playlists, and tells the parts of the pages that show them; also after a failure, which can come when a
    /// part of the change is done
    /// </summary>
    /// <param name="work">The change</param>
    /// <returns>Whether the music server did it; otherwise the failure is shown</returns>
    private async Task<bool> ChangePlaylistsAsync(Func<MusicClient, Task> work)
    {
        bool done = await this.RunAsync(PlaylistFailure, work);

        this.PlaylistsChanged?.Invoke();
        return done;
    }

    /// <summary>
    /// The references of items
    /// </summary>
    /// <param name="items">The items</param>
    /// <returns>The references, in the same order</returns>
    private static List<string> Refs(IReadOnlyList<MusicItem> items) => items.Select(item => item.Ref).ToList();

    #endregion

    #region Events

    /// <summary>
    /// The browser changed the playlists of the music server
    /// </summary>
    public event Action? PlaylistsChanged;

    #endregion
}
