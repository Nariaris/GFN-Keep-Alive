# Contributing

Bug fixes, UI improvements, and cleaner GFN window detection rules are welcome.

## Development setup

1. Install the .NET 10 SDK on Windows 10/11.
2. Clone the repository and run:
   ```powershell
   dotnet build GFNKeepAlive.sln
   ```

## Guidelines

- Keep the project free of unnecessary NuGet dependencies.
- Follow the formatting rules in `.editorconfig`.
- Never add keylogging, click simulation, or network telemetry.
- Keep pull requests focused on a single change and include a brief note on how you tested it.
