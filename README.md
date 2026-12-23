# GFN KeepAlive

Small Windows desktop utility that prevents GeForce NOW idle disconnects by sending subtle, curved relative mouse movements when toggled with `F8`.

![GFN KeepAlive UI](docs/screenshot.png)

## Download

Grab the prebuilt single-file executable directly without cloning the repo:

- [release/GFNKeepAlive.exe](release/GFNKeepAlive.exe) (Windows x64, requires [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0))

## How it works

1. Launch `GFNKeepAlive.exe` (you can hide it to the system tray).
2. Focus GeForce NOW (desktop app or browser session at `play.geforcenow.com`).
3. Press **`F8`** to start or stop.

By default, pressing `F8` only activates while GeForce NOW is the foreground window. Switching away with `Alt+Tab` pauses movement immediately and resumes once you focus GeForce NOW again. Pressing `F8` from any window stops it.

### Details

- **Relative input only:** Uses Win32 `SendInput` (`MOUSEEVENTF_MOVE`) with sub-pixel fractional accumulation, so it registers in both cursor menus and 3D games with locked mouse input. No clicks or keyboard inputs are ever sent.
- **Bounded curved motion:** Generates randomized cubic Bezier arcs with quintic ease-in/ease-out timing and irregular pauses, while softly pulling back toward the starting point so the cursor or camera does not drift off.
- **Three presets:** `Subtle`, `Natural` (default), and `Lively`.
- **Audio confirmation:** Optional short synthesized chime on toggle so you know the state changed while in fullscreen.
- **Zero external dependencies:** Pure .NET WinForms + Win32 P/Invoke. Settings are stored in `%LOCALAPPDATA%\GFNKeepAlive\settings.json`.

## Building from source

Requires Windows 10/11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build GFNKeepAlive.sln -c Release
```

The built executable is placed in `src\GFNKeepAlive\bin\Release\net10.0-windows\GFNKeepAlive.exe`.

To publish a single-file executable:

```powershell
dotnet publish src\GFNKeepAlive\GFNKeepAlive.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o release
```

## Notes

- **Elevated windows:** Windows UIPI blocks `SendInput` from non-elevated apps into elevated ones. If you run GeForce NOW as Administrator, run `GFNKeepAlive.exe` as Administrator as well.
- **Game terms of service:** This tool only prevents idle session timeouts locally. Avoid using automated input in competitive multiplayer titles whose anti-cheat or rules prohibit input simulation.

## License

MIT — see [LICENSE](LICENSE).
