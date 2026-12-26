// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Layout;
using LuxController.Ui.Services;
using Microsoft.AspNetCore.Components;

namespace LuxController.Ui.Components;

/// <summary>
/// An item on a cover or in a row, which has the light while a track of its album plays
/// </summary>
public abstract class ItemComponent : SessionComponent
{
    #region Protected methods

    /// <inheritdoc/>
    protected override void OnParametersSet() => this.Playing = this.Plays;

    /// <inheritdoc/>
    protected override void OnSessionChanged()
    {
        // The state of the player comes often, and a page has many items
        if (this.Plays == this.Playing)
            return;
        this.Playing = this.Plays;
        this.StateHasChanged();
    }

    #endregion

    #region Properties

    /// <summary>
    /// The track that plays is of the album, as drawn
    /// </summary>
    protected bool Playing { get; private set; }

    /// <summary>
    /// Whether the track of the player is of the album now
    /// </summary>
    private bool Plays => this.Item.Album is not null && this.Session.Player?.Snapshot?.NowPlaying?.AlbumRef == this.Item.Ref;

    /// <summary>
    /// The item
    /// </summary>
    [Parameter, EditorRequired]
    public MusicItem Item { get; set; } = default!;

    /// <summary>
    /// Reads the items selected, when it is one of more than one
    /// </summary>
    [Parameter]
    public Func<Task<List<MusicItem>>>? Selection { get; set; }

    /// <summary>
    /// The layout, which carries the actions out
    /// </summary>
    [CascadingParameter]
    public MainLayout Layout { get; set; } = default!;

    #endregion
}
