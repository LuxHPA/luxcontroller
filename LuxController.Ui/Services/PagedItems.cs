// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;

namespace LuxController.Ui.Services;

/// <summary>
/// A list read a page at a time, only where it is looked at; the pages read stay until the list is left
/// </summary>
/// <param name="read">Reads items from an offset, at most as many as asked</param>
public sealed class PagedItems(Func<int, int, CancellationToken, Task<Page<MusicItem>>> read)
{
    #region Constants

    /// <summary>
    /// The items of a page
    /// </summary>
    private const int PageSize = 100;

    #endregion

    #region Fields

    /// <summary>
    /// The pages read, by their place
    /// </summary>
    private readonly Dictionary<int, List<MusicItem>> _pages = new Dictionary<int, List<MusicItem>>();

    #endregion

    #region Public methods

    /// <summary>
    /// The items of a part of the list, reading the pages that are missing
    /// </summary>
    /// <param name="offset">The index of the first item</param>
    /// <param name="count">The items at most</param>
    /// <param name="cancellation">Cancels the reading</param>
    /// <returns>The items; fewer at the end of the list</returns>
    public async Task<List<MusicItem>> ReadAsync(int offset, int count, CancellationToken cancellation)
    {
        List<MusicItem> items = new List<MusicItem>();

        for (int page = offset / PageSize; page * PageSize < offset + count; page++)
        {
            if (!this._pages.TryGetValue(page, out List<MusicItem>? known))
            {
                Page<MusicItem> answer = await read(page * PageSize, PageSize, cancellation);
                known = answer.Items;
                this._pages[page] = known;
                this.Total = answer.Total;
            }
            items.AddRange(known.Skip(offset - page * PageSize).Take(offset + count - Math.Max(offset, page * PageSize)));
            if ((page + 1) * PageSize >= this.Total)
                break;
        }
        return items;
    }

    #endregion

    #region Properties

    /// <summary>
    /// The items of the whole list, as the last page read told
    /// </summary>
    public int Total { get; private set; }

    #endregion
}
