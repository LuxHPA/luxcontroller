// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

// The functions of the page LuxController uses besides those of the components.

/** The search field in the header of the page; undefined while the page has none that can be used. */
const searchField = () => document.querySelector('.page-header .search-field:not([inert]) input');

/** Keeps a value in a cookie for a year. */
export function keep(name, value) {
  document.cookie = `${name}=${encodeURIComponent(value)}; path=/; max-age=31536000; samesite=strict`;
}

/** Opens the list of the players in the bar of the track. */
export function openPlayers() {
  document.querySelector('.player-button [aria-haspopup="menu"]').click();
}

/** Puts the cursor after the text of the search field. */
export function continueSearch() {
  const field = searchField();
  field?.focus();
  field?.setSelectionRange(field.value.length, field.value.length);
}

/** Selects the text of the search field, to search for something else. */
export function searchAgain() {
  searchField()?.select();
}
