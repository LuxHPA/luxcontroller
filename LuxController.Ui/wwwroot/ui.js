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

/** The light a cover may give to the page behind the texts, and the least and the most of it that is shown. */
const BACKDROP_LIGHT = 0.22;
const BACKDROP_LEAST = 0.3;
const BACKDROP_MOST = 0.68;

/** The mean luminance of an image, from 0 to 1. */
function luminance(image) {
  const side = 32;
  const canvas = document.createElement('canvas');
  canvas.width = side;
  canvas.height = side;
  const context = canvas.getContext('2d');
  context.drawImage(image, 0, 0, side, side);
  const { data } = context.getImageData(0, 0, side, side);
  let sum = 0;
  for (let at = 0; at < data.length; at += 4) {
    sum += 0.2126 * data[at] + 0.7152 * data[at + 1] + 0.0722 * data[at + 2];
  }
  return sum / (side * side * 255);
}

/** Shows a cover behind the page, the weaker the lighter it is, so that the texts over it stay readable; a cover that cannot be read stays hidden. */
export async function showBackdrop(backdrop) {
  const image = backdrop.querySelector('img');
  try {
    await image.decode();
  } catch {
    return;
  }
  backdrop.style.setProperty('--strength', Math.min(BACKDROP_MOST, Math.max(BACKDROP_LEAST, BACKDROP_LIGHT / luminance(image))));
  backdrop.dataset.shown = '';
}
