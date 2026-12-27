# SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
# SPDX-License-Identifier: GPL-3.0-or-later

# What the server of LuxController for Windows and macOS adds, sourced by the packaging scripts of luxdesign: the player
# of the computer, whose native output library builds on the system it is for.

# Prepares the build of the output library, which luxplayer describes in deploy/output-library.sh, and adds its options
# to those of the publish.
# add_options <rid>
add_options() {
  local library
  case "$1" in
    win-* | osx-*)
      for library in luxplayer luxoutput; do
        [ -d "$repo/../$library" ] || fail "missing repository next to $repo: $library"
      done
      # shellcheck source=/dev/null
      . "$repo/../luxplayer/deploy/output-library.sh"
      prepare_output "$1"
      options+=("${output_options[@]}")
      ;;
  esac
}

# Puts the licenses of the output library with the others.
# add_extras <work> <rid> <publish>
add_extras() {
  case "$2" in
    win-* | osx-*) add_output_licenses "$2" "$3/doc/licenses" ;;
  esac
}
