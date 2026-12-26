// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

// The initializer of this library: Blazor runs it once when the pages start.

import { followPlaces } from './places.js';
import { searchAgain } from './ui.js';

followPlaces();

/** What takes the keys for itself: the fields, the commands, and whatever the Tab key reaches. */
const COMMANDS = 'a, button, input, textarea, select, dialog, [popover], [contenteditable], [tabindex]:not([tabindex="-1"])';

// The keys of every page: Space plays and pauses, Ctrl+K or Cmd+K goes to the search field.
document.addEventListener('keydown', (event) => {
  if (event.defaultPrevented || event.altKey || event.shiftKey) {
    return;
  }
  const control = event.ctrlKey || event.metaKey;
  if (control && event.key.toLowerCase() === 'k') {
    event.preventDefault();
    searchAgain();
  } else if (!control && event.key === ' ' && !event.target.closest(COMMANDS)) {
    event.preventDefault();
    if (!event.repeat) {
      document.querySelector('button.bar-play:enabled')?.click();
    }
  }
});
