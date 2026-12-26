# LuxController

The web controller of [Lux High Precision Audio](https://luxhpa.github.io): from the browser of a computer it chooses
the music and controls the players of LuxDSP.

To download, install and use Lux, see [luxhpa.github.io](https://luxhpa.github.io).

## Build

The projects reference `luxapi`, the client of LuxDSP, `luxprotocol`, the search of LuxDSP on the network, and
`luxdesign`, the design system of the interface, by relative path, so the four repositories are cloned side by side.
The build needs the .NET 10 SDK.

```sh
for repo in luxcontroller luxapi luxprotocol luxdesign; do git clone https://github.com/LuxHPA/$repo.git; done
dotnet build luxcontroller/LuxController.slnx -c Release
dotnet test luxcontroller/LuxController.slnx
```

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

## License

GPL-3.0-or-later, see [LICENSE](LICENSE). The interface carries the Geist fonts, under the SIL Open Font License 1.1,
and the Lucide icons, under the ISC License, from `luxdesign`.
