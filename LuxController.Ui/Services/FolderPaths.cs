// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Design.Web.Components;

namespace LuxController.Ui.Services;

/// <summary>
/// The ways the folders of the catalogs were reached, as a folder does not tell what it is in
/// </summary>
public sealed class FolderPaths
{
    #region Fields

    /// <summary>
    /// The levels above each folder, by the address of the folder
    /// </summary>
    private readonly Dictionary<string, IReadOnlyList<PathLevel>> _paths = new Dictionary<string, IReadOnlyList<PathLevel>>();

    #endregion

    #region Public methods

    /// <summary>
    /// Remembers the way to a folder, and with it the way to each level above
    /// </summary>
    /// <param name="href">The address of the folder</param>
    /// <param name="above">The levels above it, from the first</param>
    public void Keep(string href, IReadOnlyList<PathLevel> above)
    {
        this._paths[href] = above;
        for (int level = 1; level < above.Count; level++)
            this._paths[above[level].Href] = above.Take(level).ToList();
    }

    /// <summary>
    /// The way to a folder
    /// </summary>
    /// <param name="href">The address of the folder</param>
    /// <returns>The levels above it, from the first; <see langword="null"/> for one not reached from another page</returns>
    public IReadOnlyList<PathLevel>? Above(string href) => this._paths.GetValueOrDefault(href);

    #endregion
}
