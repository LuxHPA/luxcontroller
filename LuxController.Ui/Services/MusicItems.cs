// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Localization;
using LuxHPA.Api;
using LuxHPA.Api.Presentation;
using LuxHPA.Design.Icons;
using LuxHPA.Design.Web.Components;
using Microsoft.Extensions.Localization;

namespace LuxController.Ui.Services;

/// <summary>
/// Makes the items the pages show, with what the music server offers for each
/// </summary>
/// <param name="session">What the browser commands</param>
/// <param name="formats">The labels of numbers</param>
/// <param name="texts">The texts</param>
public sealed class MusicItems(BrowserSession session, Formats formats, IStringLocalizer<Strings> texts)
{
    #region Public methods

    /// <summary>
    /// The item of an artist
    /// </summary>
    /// <param name="artist">The artist</param>
    /// <returns>The item</returns>
    public MusicItem Of(Artist artist) => new MusicItem(artist.Ref, artist.Name, Addresses.Artist(artist.Ref), LuxIcons.Artist, MusicActions.Of(artist, session.Info))
    {
        ImageKey = artist.ImageKey,
        Person = true,
    };

    /// <summary>
    /// The item of an album
    /// </summary>
    /// <param name="album">The album</param>
    /// <returns>The item</returns>
    public MusicItem Of(Album album) => new MusicItem(album.Ref, album.Title, Addresses.Album(album.Ref), LuxIcons.Album, MusicActions.Of(album, session.Info))
    {
        Subtitle = album.Artist,
        ImageKey = album.ImageKey,
        Format = formats.AlbumLabel(album),
        LacksFormat = album.LacksFormat(session.Info),
        Album = album,
    };

    /// <summary>
    /// The item of a genre
    /// </summary>
    /// <param name="genre">The genre</param>
    /// <returns>The item</returns>
    public MusicItem Of(Genre genre) => new MusicItem(genre.Ref, genre.Name, Addresses.Genre(genre.Ref), LuxIcons.Genre, MusicActions.Of(genre, session.Info));

    /// <summary>
    /// The item of a playlist
    /// </summary>
    /// <param name="playlist">The playlist</param>
    /// <returns>The item</returns>
    public MusicItem Of(Playlist playlist) => new MusicItem(playlist.Ref, playlist.Name, Addresses.Playlist(playlist.Ref), LuxIcons.Playlist, MusicActions.Of(playlist, session.Info))
    {
        Subtitle = playlist.TrackCount is int tracks ? formats.TracksLabel(tracks) : null,
        ImageKey = playlist.ImageKey,
        Playlist = playlist,
    };

    /// <summary>
    /// A page of items
    /// </summary>
    /// <param name="page">The page as LuxDSP gave it</param>
    /// <param name="item">Makes an item</param>
    /// <typeparam name="T">What LuxDSP gave</typeparam>
    /// <returns>The page</returns>
    public static Page<MusicItem> Of<T>(Page<T> page, Func<T, MusicItem> item) => new Page<MusicItem>(page.Offset, page.Total, page.Items.ConvertAll(new Converter<T, MusicItem>(item)));

    /// <summary>
    /// What follows the pointer while items are dragged
    /// </summary>
    /// <param name="items">The item the drag started from and, when there is, another one dragged with it</param>
    /// <param name="count">How many they are</param>
    /// <returns>The label</returns>
    public DragLabel Carry(IReadOnlyList<MusicItem> items, int count) =>
        new DragLabel(items[0].Title, count == 1 ? items[0].Subtitle ?? string.Empty : texts["list.dragged", count], items.SelectMany(item => Addresses.Images(item.ImageKey)).ToList());

    #endregion
}
