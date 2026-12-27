// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Ui.Services;

/// <summary>
/// The addresses of the pages and of the images, relative to the pages
/// </summary>
public static class Addresses
{
    #region Constants

    /// <summary>
    /// The page of the player
    /// </summary>
    public const string Player = "player";

    /// <summary>
    /// The page of the player with its queue open
    /// </summary>
    public const string Queue = "player?queue";

    /// <summary>
    /// The page of the favorite albums
    /// </summary>
    public const string FavoriteAlbums = "favorite-albums";

    /// <summary>
    /// The side a cover of a grid, of a shelf or of a detail is asked in: one size for all, so that the browser reads
    /// each image once
    /// </summary>
    public const double CoverSide = 200;

    #endregion

    #region Static fields

    /// <summary>
    /// The lists of the library, in the order of their tabs
    /// </summary>
    public static readonly IReadOnlyList<string> Library = ["artists", "albums", "tracks", "genres", "favorites", "added", "played"];

    /// <summary>
    /// The first parts of the addresses of the pages of the library: its lists, and what is reached outside them
    /// </summary>
    public static readonly IReadOnlyCollection<string> InLibrary = [.. Library, "artist", "genre", FavoriteAlbums];

    #endregion

    #region Public methods

    /// <summary>
    /// The page of an album
    /// </summary>
    /// <param name="albumRef">The reference of the album on the music server</param>
    /// <returns>The address</returns>
    public static string Album(string albumRef) => $"albums/{Uri.EscapeDataString(albumRef)}";

    /// <summary>
    /// The page of an album, or the search for its title when the music server does not tell which one it is
    /// </summary>
    /// <param name="albumRef">The reference of the album on the music server; <see langword="null"/> for none</param>
    /// <param name="title">Its title</param>
    /// <returns>The address</returns>
    public static string Album(string? albumRef, string title) => albumRef is null ? Search(title) : Album(albumRef);

    /// <summary>
    /// The page of the whole of a shelf of an album
    /// </summary>
    /// <param name="albumRef">The reference of the album on the music server</param>
    /// <param name="list">What the shelf shows, as <see cref="LuxHPA.Api.Presentation.AlbumShelf.List"/> names it</param>
    /// <returns>The address</returns>
    public static string AlbumShelf(string albumRef, string list) => $"albums/{list}/{Uri.EscapeDataString(albumRef)}";

    /// <summary>
    /// The page of an artist
    /// </summary>
    /// <param name="artistRef">The reference of the artist on the music server</param>
    /// <returns>The address</returns>
    public static string Artist(string artistRef) => $"artist/{Uri.EscapeDataString(artistRef)}";

    /// <summary>
    /// The page of an artist, or the search for the name when the music server does not tell which one it is
    /// </summary>
    /// <param name="artistRef">The reference of the artist on the music server; <see langword="null"/> for none</param>
    /// <param name="name">The name of the artist</param>
    /// <returns>The address</returns>
    public static string Artist(string? artistRef, string name) => artistRef is null ? Search(name) : Artist(artistRef);

    /// <summary>
    /// The page of a genre
    /// </summary>
    /// <param name="genreRef">The reference of the genre on the music server</param>
    /// <returns>The address</returns>
    public static string Genre(string genreRef) => $"genre/{Uri.EscapeDataString(genreRef)}";

    /// <summary>
    /// The page of a playlist
    /// </summary>
    /// <param name="playlistRef">The reference of the playlist on the music server</param>
    /// <returns>The address</returns>
    public static string Playlist(string playlistRef) => $"playlists/{Uri.EscapeDataString(playlistRef)}";

    /// <summary>
    /// The page of an online service
    /// </summary>
    /// <param name="serviceRef">The reference of the service on the music server</param>
    /// <param name="name">Its name, which the music server tells only in the list of the services</param>
    /// <returns>The address</returns>
    public static string Service(string serviceRef, string? name) => $"services/{Uri.EscapeDataString(serviceRef)}{Named(name)}";

    /// <summary>
    /// The page of a folder
    /// </summary>
    /// <param name="root">The place of the navigation it is in: <c>favorites</c>, <c>services</c> or <c>radio</c></param>
    /// <param name="folderRef">The reference of the folder on the music server</param>
    /// <param name="name">Its name, which the music server tells only in the folder above</param>
    /// <returns>The address</returns>
    public static string Folder(string root, string folderRef, string? name) => $"{root}/folders/{Uri.EscapeDataString(folderRef)}{Named(name)}";

    /// <summary>
    /// The page of what a search finds
    /// </summary>
    /// <param name="text">The text searched</param>
    /// <returns>The address</returns>
    public static string Search(string text) => $"search?q={Uri.EscapeDataString(text)}";

    /// <summary>
    /// The page of the whole of a group of what a search finds
    /// </summary>
    /// <param name="group">The group, as the API names the lists of the library</param>
    /// <param name="text">The text searched</param>
    /// <returns>The address</returns>
    public static string SearchGroup(string group, string text) => $"search/{group}?q={Uri.EscapeDataString(text)}";

    /// <summary>
    /// An image of the music server
    /// </summary>
    /// <param name="key">The key of the image</param>
    /// <param name="side">The side of the square it is drawn in, in pixels of the page; the image has twice as many, for dense screens</param>
    /// <returns>The address</returns>
    public static string Image(string key, double side) => FormattableString.Invariant($"images/{Uri.EscapeDataString(key)}?size={side * 2:0}");

    /// <summary>
    /// The images of an item as a <see cref="LuxHPA.Design.Web.Components.Cover"/> takes them
    /// </summary>
    /// <param name="key">The key of its image; <see langword="null"/> for an item without one</param>
    /// <param name="side">The side of the square it is drawn in, in pixels of the page</param>
    /// <returns>The addresses</returns>
    public static IReadOnlyList<string> Images(string? key, double side = CoverSide) => key is null ? [] : [Image(key, side)];

    #endregion

    #region Private methods

    /// <summary>
    /// The part of an address with the name of its page
    /// </summary>
    /// <param name="name">The name; <see langword="null"/> for an address without it</param>
    /// <returns>The part</returns>
    private static string Named(string? name) => name is null ? string.Empty : $"?name={Uri.EscapeDataString(name)}";

    #endregion
}
