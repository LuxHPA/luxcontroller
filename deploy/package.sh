#!/usr/bin/env bash

# SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
# SPDX-License-Identifier: GPL-3.0-or-later

# Builds the release files of LuxController in <release>, with packaging/archives.sh and packaging/checksums.sh of
# luxdesign:
#   luxcontroller-<platform>.zip   for each runtime identifier given: the server, and doc/ with the man page, its PDF
#                                  and the licenses;
#   SHA256SUMS                     the checksums of every other file in <release>.
#
# A platform publishes where its SDK runs: freebsd.15-x64 on FreeBSD with the SDK of the ports, linux-x64 and
# linux-arm64 with the Microsoft SDK on any host. The servers of Windows and macOS hold the player of the computer, whose
# output library deploy/output-library.sh of luxplayer builds: osx-arm64 and osx-x64 on an Apple Silicon Mac, win-x64 and
# win-arm64 on a Windows of that processor. Every file of <release>, the ones built elsewhere and copied there included, enters
# SHA256SUMS: a last run without runtime identifiers writes SHA256SUMS only.
#
# Usage: deploy/package.sh <sources> <work> <release> <version> [rid...]
#   sources  the folder with the clones of luxcontroller, luxapi, luxprotocol and luxdesign side by side, and for
#            Windows and macOS those of luxplayer and luxoutput
#   work     the folder of the builds
#   release  the folder of the release files
#   version  the release version, N.N.N, which is also its tag
#   rid      linux-x64 linux-arm64 osx-x64 osx-arm64 win-x64 win-arm64 freebsd.15-x64
# Environment, on Windows:
#   ASIO_SDK_ROOT  the Steinberg ASIO SDK folder, the one holding common/asio.h
set -euo pipefail

if [ $# -lt 4 ]; then
  echo "usage: $0 <sources> <work> <release> <version> [rid...]" >&2
  exit 2
fi

packaging="$1/luxdesign/packaging"
bash "$packaging/archives.sh" luxcontroller "$@"
bash "$packaging/checksums.sh" "$3"
