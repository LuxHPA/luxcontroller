// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

// The functions of the page LuxController uses besides those of the components.

/** The search field in the header of the page; undefined while the page has none that can be used. */
const searchField = () => document.querySelector('.page-header .search-field:not([inert]) input');

/** Keeps a value in a cookie for a year. */
export function keep(name, value) {
  document.cookie = `${name}=${encodeURIComponent(value)}; path=/; max-age=31536000; samesite=strict`;
}

/** The order kept for a list of the library; null before the first choice. */
export function order(list) {
  return localStorage.getItem(`librarySort.${list}`);
}

/** Keeps an order for a list of the library. */
export function keepOrder(list, name) {
  localStorage.setItem(`librarySort.${list}`, name);
}

/** The path of the folders to the page, kept in its entry of the history; null before it is. */
export function path() {
  return history.state?.path ?? null;
}

/** Keeps the path of the folders to the page. */
export function keepPath(levels) {
  history.replaceState({ ...history.state, path: levels }, '');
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
