// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Services;
using LuxHPA.Api;
using LuxHPA.Design.Icons;

namespace LuxController.Server.Tests;

/// <summary>
/// The lists read a page at a time
/// </summary>
public sealed class PagedItemsTests
{
    #region Public methods

    /// <summary>
    /// A list from its end gives each item once, in the inverse order, wherever it is read and whatever its length
    /// </summary>
    /// <param name="total">The items of the list</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(250)]
    public async Task ReadsAListFromItsEnd(int total)
    {
        List<string> list = Enumerable.Range(0, total).Select(index => $"{index}").ToList();
        PagedItems items = Items(list, true);
        List<string> read = new List<string>();

        for (int offset = 0; offset < Math.Max(1, total); offset += 30)
            read.AddRange((await items.ReadAsync(offset, 30, CancellationToken.None)).Select(item => item.Ref));

        Assert.Equal(list.AsEnumerable().Reverse(), read);
        Assert.Equal(total, items.Total);
    }

    /// <summary>
    /// Of a list someone else edited, only the places whose items did not move are still those read
    /// </summary>
    [Fact]
    public async Task KnowsAListChangedInTheMeantime()
    {
        List<string> list = Enumerable.Range(0, 250).Select(index => $"{index}").ToList();
        PagedItems items = Items(list, false);
        await items.ReadAsync(0, 250, CancellationToken.None);

        list.RemoveAt(120);
        list.Add("new");

        Assert.True(await items.IsCurrentAsync([3, 119], CancellationToken.None));
        Assert.False(await items.IsCurrentAsync([3, 120], CancellationToken.None));

        list.RemoveRange(100, 150);

        Assert.True(await items.IsCurrentAsync([99], CancellationToken.None));
        Assert.False(await items.IsCurrentAsync([249], CancellationToken.None));
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The items of a list
    /// </summary>
    /// <param name="list">The references of the items</param>
    /// <param name="fromEnd">The list is read from its end</param>
    /// <returns>The items</returns>
    private static PagedItems Items(List<string> list, bool fromEnd) => new PagedItems(
        (offset, count, _) => Task.FromResult(new Page<MusicItem>(offset, list.Count, list.Skip(offset).Take(count).Select(name => new MusicItem(name, name, null, LuxIcons.Album, [])).ToList())),
        fromEnd);

    #endregion
}
