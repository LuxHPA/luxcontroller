// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Design.Lists;

namespace LuxController.Ui.Services;

/// <summary>
/// How the tracks of a list are moved and removed, for a playlist or for the queue
/// </summary>
/// <param name="FailedKey">The key of the text of a change the music server did not make</param>
/// <param name="ChangedKey">The key of the text of a list someone else changed in the meantime</param>
/// <param name="Move">Moves tracks, one move after the other</param>
/// <param name="Remove">Removes the tracks at some places</param>
public sealed record ListEdits(string FailedKey, string ChangedKey, Func<MusicClient, IReadOnlyList<RowMove>, Task> Move, Func<MusicClient, IReadOnlyList<int>, Task> Remove);
