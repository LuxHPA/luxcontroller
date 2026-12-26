# SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
# SPDX-License-Identifier: GPL-3.0-or-later

# LuxController for linux/amd64 and linux/arm64, built from this repository and the
# library repositories cloned next to it. Build from the folder that holds the clones:
#   docker build --platform linux/amd64,linux/arm64 --build-arg VERSION=<version> -f luxcontroller/deploy/docker/Dockerfile -t ghcr.io/luxhpa/luxcontroller .

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build

ARG VERSION=0.1.0
ARG TARGETARCH

WORKDIR /src
COPY luxcontroller luxcontroller
COPY luxapi luxapi
COPY luxprotocol luxprotocol
COPY luxdesign luxdesign

# The program goes in /out and its documents and licenses in /doc, as in the release archives.
RUN bash luxdesign/packaging/container.sh luxcontroller /src "$TARGETARCH" "$VERSION"

FROM debian:13-slim

ARG VERSION=0.1.0

LABEL org.opencontainers.image.title="LuxController" \
      org.opencontainers.image.source="https://github.com/LuxHPA/luxcontroller" \
      org.opencontainers.image.licenses="GPL-3.0-or-later" \
      org.opencontainers.image.version="${VERSION}"

# The self-contained .NET server needs OpenSSL, the CA certificates and ICU, with which it formats the pages.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libssl3t64 libicu76 ca-certificates \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /out/ /opt/luxcontroller/
# The image has no man, so the man page stays with the PDF in the documentation folder.
COPY --from=build /doc/ /usr/share/doc/luxcontroller/

ENV LUXCONTROLLER_BIND=0.0.0.0:8791 \
    LUXCONTROLLER_DATA_DIR=/data

EXPOSE 8791
WORKDIR /data
ENTRYPOINT ["/opt/luxcontroller/luxcontroller"]
