// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxController.Ui.Services;

/// <summary>
/// What a browser keeps in its cookies for its next visit
/// </summary>
/// <param name="PlayerId">The id on LuxDSP of the last player it commanded; <see langword="null"/> on the first visit</param>
/// <param name="PlayerName">The name of that player, shown while LuxDSP does not list it</param>
/// <param name="PlaylistsOpen">The playlists are open in the navigation</param>
public sealed record KeptChoices(string? PlayerId, string? PlayerName, bool PlaylistsOpen)
{
    #region Constants

    /// <summary>
    /// The cookie of <see cref="PlayerId"/>
    /// </summary>
    internal const string PlayerIdCookie = "luxcontroller_player";

    /// <summary>
    /// The cookie of <see cref="PlayerName"/>
    /// </summary>
    internal const string PlayerNameCookie = "luxcontroller_player_name";

    /// <summary>
    /// The cookie of <see cref="PlaylistsOpen"/>
    /// </summary>
    internal const string PlaylistsCookie = "luxcontroller_playlists";

    /// <summary>
    /// The value of <see cref="PlaylistsCookie"/> while they are open
    /// </summary>
    internal const string OpenValue = "open";

    #endregion

    #region Public methods

    /// <summary>
    /// Reads the cookies of a browser
    /// </summary>
    /// <param name="cookie">The value of a cookie by its name, or <see langword="null"/></param>
    /// <returns>What they keep</returns>
    public static KeptChoices Read(Func<string, string?> cookie) =>
        new KeptChoices(cookie(PlayerIdCookie), cookie(PlayerNameCookie), cookie(PlaylistsCookie) == OpenValue);

    #endregion
}
