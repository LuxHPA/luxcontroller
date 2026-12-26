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

    #endregion
}
