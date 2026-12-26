// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

// The place of what scrolls in the pages, kept in the entry of the history: back, forward and a reload find each list
// where it was left. A list has its height only once the server told how long it is, so its place is taken again until
// it is reached, or until the user moves.

const SCROLLER = '[data-scroller]';

/** The milliseconds of stillness after which a place is kept: the browsers refuse to change the history more often. */
const PAUSE = 200;

/** The milliseconds a list has to reach its place, on a slow server. */
const PATIENCE = 10000;

/** The places to go back to, by the part of the page of their list. */
let places = {};
let keeping = 0;

/** The part of the page a list is in: beside another list, or the only one. */
function partOf(scroller) {
  return scroller.closest('.pane-list, .pane-detail')?.className ?? 'page';
}

/** Keeps where the lists are now. */
function keep() {
  clearTimeout(keeping);
  const now = [...document.querySelectorAll(SCROLLER)].map((scroller) => [partOf(scroller), scroller.scrollTop]);
  if (now.length) {
    history.replaceState({ ...history.state, places: Object.fromEntries(now) }, '');
  }
}

/** Takes the places of the entry the browser arrives at. */
function arrive() {
  clearTimeout(keeping);
  places = { ...history.state?.places };
}

/** Brings a list to its place. */
function restore(scroller) {
  const part = partOf(scroller);
  const place = places[part];
  delete places[part];
  if (!place) {
    return;
  }
  const until = performance.now() + PATIENCE;
  let left = false;
  const leave = () => {
    left = true;
  };
  const moves = ['wheel', 'pointerdown', 'keydown'];
  const reach = () => {
    if (!left && scroller.isConnected && performance.now() < until) {
      scroller.scrollTop = place;
      if (Math.abs(scroller.scrollTop - place) > 1) {
        requestAnimationFrame(reach);
        return;
      }
    }
    moves.forEach((move) => removeEventListener(move, leave, true));
  };
  moves.forEach((move) => addEventListener(move, leave, true));
  reach();
}

/** Follows the lists of the pages. */
export function followPlaces() {
  arrive();
  addEventListener('popstate', arrive);
  addEventListener('pagehide', keep);
  // A link leaves the page, and what the user does now is not the return of before
  addEventListener('click', keep, true);
  ['wheel', 'pointerdown', 'keydown'].forEach((move) => addEventListener(move, () => {
    places = {};
  }, true));
  document.addEventListener('scroll', (event) => {
    if (event.target instanceof Element && event.target.matches(SCROLLER)) {
      clearTimeout(keeping);
      keeping = setTimeout(keep, PAUSE);
    }
  }, true);
  new MutationObserver((records) => records.forEach((record) => record.addedNodes.forEach((node) => {
    if (node instanceof Element) {
      (node.matches(SCROLLER) ? [node] : node.querySelectorAll(SCROLLER)).forEach(restore);
    }
  }))).observe(document.body, { childList: true, subtree: true });
  document.querySelectorAll(SCROLLER).forEach(restore);
}
