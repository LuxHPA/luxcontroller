// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api;
using LuxHPA.Design.Lists;

namespace LuxController.Ui.Services;

/// <summary>
/// A list read a page at a time, only where it is looked at; the pages read stay until the list is left
/// </summary>
/// <param name="read">Reads items from an offset, at most as many as asked</param>
/// <param name="fromEnd">The list goes from its last item to its first</param>
public sealed class PagedItems(Func<int, int, CancellationToken, Task<Page<MusicItem>>> read, bool fromEnd = false)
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
                Page<MusicItem> answer = await this.ReadPageAsync(page, cancellation);
                known = answer.Items;
                this.Shifted |= fromEnd && this._pages.Count > 0 && answer.Total != this.Total;
                this._pages[page] = known;
                this.Total = answer.Total;
            }
            items.AddRange(known.Skip(offset - page * PageSize).Take(offset + count - Math.Max(offset, page * PageSize)));
            if ((page + 1) * PageSize >= this.Total)
                break;
        }
        return items;
    }

    /// <summary>
    /// The items already read among those at some places
    /// </summary>
    /// <param name="selection">The places</param>
    /// <returns>The items</returns>
    public IEnumerable<MusicItem> Known(ListSelection selection) =>
        this._pages.SelectMany(page => page.Value.Where((_, index) => selection.Contains(page.Key * PageSize + index)));

    /// <summary>
    /// Whether the list still has the items read at some places: whoever else edits it leaves its places to other items
    /// </summary>
    /// <param name="places">The places</param>
    /// <param name="cancellation">Cancels the reading</param>
    /// <returns>Whether it does</returns>
    public async Task<bool> IsCurrentAsync(IEnumerable<int> places, CancellationToken cancellation)
    {
        foreach (IGrouping<int, int> page in places.GroupBy(place => place / PageSize, place => place % PageSize).ToList())
        {
            if (!this._pages.TryGetValue(page.Key, out List<MusicItem>? known))
                continue;
            List<MusicItem> now = (await this.ReadPageAsync(page.Key, cancellation)).Items;
            if (page.Any(place => Identity(now.ElementAtOrDefault(place)) != Identity(known.ElementAtOrDefault(place))))
                return false;
        }
        return true;
    }

    #endregion

    #region Private methods

    /// <summary>
    /// What tells an item from another at the same place: in a queue the id can be the place alone, and a track without a
    /// reference has only its title
    /// </summary>
    /// <param name="item">The item; <see langword="null"/> past the end of the list</param>
    /// <returns>Its identity</returns>
    private static (string Ref, string? QueueId, string Title)? Identity(MusicItem? item) => item is null ? null : (item.Ref, item.QueueId, item.Title);

    /// <summary>
    /// Reads a page. From the end, its items are where the length of the list puts them, which the first reading asks and
    /// each answer confirms
    /// </summary>
    /// <param name="page">The place of the page</param>
    /// <param name="cancellation">Cancels the reading</param>
    /// <returns>The page</returns>
    private async Task<Page<MusicItem>> ReadPageAsync(int page, CancellationToken cancellation)
    {
        int offset = page * PageSize;

        if (!fromEnd)
            return await read(offset, PageSize, cancellation);

        int total = this.Total > 0 ? this.Total : (await read(0, 1, cancellation)).Total;
        while (true)
        {
            int end = Math.Max(0, total - offset);
            int first = Math.Max(0, end - PageSize);
            Page<MusicItem> answer = await read(first, Math.Max(1, end - first), cancellation);
            if (answer.Total == total || answer.Total == 0)
                return new Page<MusicItem>(offset, answer.Total, end == 0 ? [] : answer.Items.AsEnumerable().Reverse().ToList());
            total = answer.Total;
        }
    }

    #endregion

    #region Properties

    /// <summary>
    /// The items of the whole list, as the last page read told
    /// </summary>
    public int Total { get; private set; }

    /// <summary>
    /// The length of a list read from its end changed between two pages, which places them apart: the list is to
    /// be read again
    /// </summary>
    public bool Shifted { get; private set; }

    #endregion
}
