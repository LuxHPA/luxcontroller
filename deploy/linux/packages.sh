#!/usr/bin/env bash

# SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
# SPDX-License-Identifier: GPL-3.0-or-later

# Builds the deb and rpm packages of LuxController from the two Linux archives of deploy/package.sh in <release>, with
# packaging/linux/packages.sh of luxdesign, and writes them there: luxcontroller-amd64.deb, luxcontroller-arm64.deb,
# luxcontroller-x86_64.rpm, luxcontroller-aarch64.rpm.
#
# Usage: deploy/linux/packages.sh <sources> <work> <release> <version>
#   sources  the folder with the clones of luxcontroller and luxdesign
#   work     the folder of the extracted archives
#   release  the folder of the release files
#   version  the release version, N.N.N
set -euo pipefail

exec bash "$1/luxdesign/packaging/linux/packages.sh" luxcontroller "$@"
