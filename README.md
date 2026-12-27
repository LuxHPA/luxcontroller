# LuxController

The controller of [Lux High Precision Audio](https://luxhpa.github.io): browse your music and
control the players connected to LuxDSP from a web browser. On Windows and macOS it is a desktop app, which is also a
player.

For downloads and the user guide, see [luxhpa.github.io](https://luxhpa.github.io). To run `luxcontroller`, see its
manual page, [docs/luxcontroller.8](docs/luxcontroller.8) ([PDF](docs/luxcontroller.pdf)).

## Install

The Debian, Fedora and FreeBSD packages and the Docker image `ghcr.io/luxhpa/luxcontroller`, which you can start with
[docker-compose.yml](deploy/docker/docker-compose.yml), serve the web interface on port 8791. The Windows and macOS apps
show it in their own window. LuxController finds LuxDSP on the network; you can choose a different one in the settings.

## Build

The projects reference `luxapi`, the client of LuxDSP, `luxprotocol`, the search of LuxDSP on the network, and
`luxdesign`, the design system of the interface, by relative path, so the repositories are cloned side by side. The
build needs the .NET 10 SDK. On Windows and macOS the server also holds the player of the computer, from `luxplayer` and
its audio output `luxoutput`, which needs Rust with `cargo`.

```sh
for repo in luxcontroller luxapi luxprotocol luxdesign luxplayer luxoutput; do git clone https://github.com/LuxHPA/$repo.git; done
dotnet build luxcontroller/LuxController.slnx -c Release
dotnet test luxcontroller/LuxController.slnx
```

`luxdesign/packaging/manual.sh luxcontroller luxcontroller.8` renders the manual page into the PDF; it needs groff and
Ghostscript. The scripts in [deploy](deploy) build the release files, each with its usage at its top; those of a
platform run on it, as [package.sh](deploy/package.sh) says.

## Run

```sh
LUXCONTROLLER_BIND=0.0.0.0:8791 dotnet run --project luxcontroller/LuxController.Server
```

The web interface is on port 8791, for the home network only: requests from a public address or through a proxy are
refused.

| Variable | Value |
|---|---|
| `LUXCONTROLLER_BIND` | The address and port to listen on, `127.0.0.1:8791` by default |
| `LUXCONTROLLER_DATA_DIR` | The settings folder, `data` by default |
| `LUXCONTROLLER_LUXDSP` | The LuxDSP to use until you choose one in the settings, such as `192.168.1.10:8790`; by default, the one found on the network |
| `LUXCONTROLLER_LOG_FILE` | An additional log file |
| `LUXCONTROLLER_EXIT_ON_STDIN_CLOSE` | `true` stops the server when its standard input closes; set by the Windows and macOS app |
| `LUXCONTROLLER_LOCAL_PLAYER` | `true` makes the computer a LuxDSP player on Windows and macOS; set by the app |

The app, `LuxController.App`, starts the published server from the `server` folder next to its executable.

## License

GPL-3.0-or-later, see [LICENSE](LICENSE). The interface includes the Geist fonts (SIL Open Font License 1.1) and
the Lucide icons (ISC License) from `luxdesign`. The release archives include these licenses in `doc/licenses`.
