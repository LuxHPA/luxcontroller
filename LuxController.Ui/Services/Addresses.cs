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
    private const double CoverSide = 200;

    #endregion

    #region Public methods

    /// <summary>
    /// The page of an album
    /// </summary>
    /// <param name="albumRef">The reference of the album on the music server</param>
    /// <returns>The address</returns>
    public static string Album(string albumRef) => $"album/{Uri.EscapeDataString(albumRef)}";

    /// <summary>
    /// The page of an artist
    /// </summary>
    /// <param name="artistRef">The reference of the artist on the music server</param>
    /// <returns>The address</returns>
    public static string Artist(string artistRef) => $"artist/{Uri.EscapeDataString(artistRef)}";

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
    public static string Playlist(string playlistRef) => $"playlist/{Uri.EscapeDataString(playlistRef)}";

    /// <summary>
    /// The page of what a search finds
    /// </summary>
    /// <param name="text">The text searched</param>
    /// <returns>The address</returns>
    public static string Search(string text) => $"search?q={Uri.EscapeDataString(text)}";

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
}
