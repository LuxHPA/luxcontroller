// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Presentation;

namespace LuxController.Ui.Services;

/// <summary>
/// A shelf of Home
/// </summary>
/// <param name="Section">What it shows</param>
/// <param name="Items">Its items</param>
public sealed record HomeShelf(LibrarySection Section, List<MusicItem> Items);
