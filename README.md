# LuxController

The controller of [Lux High Precision Audio](https://luxhpa.github.io): it chooses the music and controls the players of
LuxDSP, from the browser of a computer. On Windows and macOS it is an app with its own window, which also plays on the
computer.

To download, install and use Lux, see [luxhpa.github.io](https://luxhpa.github.io). How to run `luxcontroller` is in
its manual page, [docs/luxcontroller.8](docs/luxcontroller.8) ([PDF](docs/luxcontroller.pdf)).

## Install

The packages for Debian, Fedora and FreeBSD and the Docker image `ghcr.io/luxhpa/luxcontroller`, started by
[docker-compose.yml](deploy/docker/docker-compose.yml), serve the pages at port 8791 of the computer. The apps for
Windows and macOS show them in their window and serve no other computer. LuxController finds LuxDSP on the network; the
settings choose another one.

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

The pages are at port 8791 of the computer, for the home network only: a request from a public address or through a
proxy is refused.

| Variable | Value |
|---|---|
| `LUXCONTROLLER_BIND` | Where the pages are served, `127.0.0.1:8791` by default |
| `LUXCONTROLLER_DATA_DIR` | The folder of the settings, `data` by default |
| `LUXCONTROLLER_LUXDSP` | The address of LuxDSP until the settings hold a choice, as `192.168.1.10:8790`; without it LuxController finds LuxDSP on the network |
| `LUXCONTROLLER_LOG_FILE` | A file the log also goes to |
| `LUXCONTROLLER_EXIT_ON_STDIN_CLOSE` | `true` stops the server when its standard input closes, as the app for Windows and macOS asks |
| `LUXCONTROLLER_LOCAL_PLAYER` | `true` adds the computer to the players of LuxDSP, on Windows and macOS, as the app asks |

The app, `LuxController.App`, starts the server it finds published in `server` next to its executable.

## License

GPL-3.0-or-later, see [LICENSE](LICENSE). The interface carries the Geist fonts, under the SIL Open Font License 1.1,
and the Lucide icons, under the ISC License, from `luxdesign`; the release archives have their licenses in
`doc/licenses`.
