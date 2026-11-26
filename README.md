# bdgs

Launcher and IW4x configuration files for the **BDGS [SAB]** IW4x (MW2) server.

## BDGS Launcher

Downloads every custom map used on the BDGS server, so you can join without waiting for in-game downloads.
See [BDGS Launcher/README.md](BDGS%20Launcher/README.md) for how to use it.

- **Download:** [BDGS Launcher.exe](https://github.com/paralyzer007/bdgs/raw/main/BDGS%20Launcher/BDGS%20Launcher.exe)
- **SHA-256** of version 2.0: `d17c205be4ada38062a7b74ec763e63e196f773ebfeb1218d435b24dad557d8c`
  (check it in PowerShell: `Get-FileHash ".\BDGS Launcher.exe"`)
- Some antivirus programs flag new, unsigned programs that download files. The full source code is in
  [BDGS Launcher/BDGSLauncher.cs](BDGS%20Launcher/BDGSLauncher.cs), and the .exe is built from it by
  GitHub Actions ([build log](https://github.com/paralyzer007/bdgs/actions)).

## Code signing policy

See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md).

## License

[MIT](LICENSE)
