# Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

This policy covers **BDGS Launcher.exe** (folder `BDGS Launcher/`), the map downloader for the BDGS IW4x game server.

## How releases are built

- The .exe is built from the source code in this repository by GitHub Actions
  ([.github/workflows/build-launcher.yml](.github/workflows/build-launcher.yml)), never on a personal PC.
- Only builds made that way are sent for signing, and every signing request is approved by hand.

## Team roles

| Role | Members |
|---|---|
| Committers and reviewers | [paralyzer007](https://github.com/paralyzer007) |
| Approvers | [paralyzer007](https://github.com/paralyzer007) |

All team members use multi-factor authentication for GitHub and SignPath.

## Privacy policy

BDGS Launcher does not collect, store or send any personal information.
It only downloads the list of server maps and the map files from the BDGS download server
(`https://iw4x-fastdl.ahmed-shahjada.workers.dev/`) and saves them in the `usermaps` folder of the IW4x installation.
Apart from that, this program will not transfer any information to other networked systems unless specifically requested by the user.

## Uninstall

Nothing is installed. Delete `BDGS Launcher.exe` (and, if you want, the downloaded maps in `usermaps`).
