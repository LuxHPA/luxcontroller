// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;
using LuxHPA.Api.Presentation;
using LuxHPA.Design.Icons;

namespace LuxController.Ui.Services;

/// <summary>
/// An item of the music server as the pages show it, on a cover or in a row
/// </summary>
/// <param name="Ref">Its reference on the music server</param>
/// <param name="Title">Its title</param>
/// <param name="Href">The address of its page; <see langword="null"/> for what has none, as a track</param>
/// <param name="Icon">What stands in its image while there is none</param>
/// <param name="Actions">The actions of its menu, in their order</param>
public sealed record MusicItem(string Ref, string Title, string? Href, LuxIcon Icon, IReadOnlyList<MusicAction> Actions)
{
    #region Properties

    /// <summary>
    /// The line under the title, as the artist or the number of tracks
    /// </summary>
    public string? Subtitle { get; init; }

    /// <summary>
    /// The key of its image
    /// </summary>
    public string? ImageKey { get; init; }

    /// <summary>
    /// Its image is of a person or a group
    /// </summary>
    public bool Person { get; init; }

    /// <summary>
    /// The format of the album; <see langword="null"/> for none, and while the music server is still to ask
    /// </summary>
    public string? Format { get; init; }

    /// <summary>
    /// The format of the album is still to ask to the music server
    /// </summary>
    public bool LacksFormat { get; init; }

    /// <summary>
    /// The album it is, for the actions of an album
    /// </summary>
    public Album? Album { get; init; }

    /// <summary>
    /// The track it is, for the actions of a track and the columns of a table
    /// </summary>
    public Track? Track { get; init; }

    /// <summary>
    /// The id that plays the queue of the player from it, for an item of the queue
    /// </summary>
    public string? QueueId { get; init; }

    /// <summary>
    /// It is the title of the items after it, which neither opens nor plays
    /// </summary>
    public bool Heading { get; init; }

    /// <summary>
    /// The playlist it is, for the actions of a playlist
    /// </summary>
    public Playlist? Playlist { get; init; }

    #endregion
}
