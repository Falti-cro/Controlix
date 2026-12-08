# Controlix

**Your Windows. Your controls.**

Controlix is a lightweight launcher for Windows settings and administration tools. It brings Control Panel applets, Settings URI destinations, MMC consoles, shell folders, and custom commands into one searchable place, with a favorites-first home page.

## First milestone

- WPF desktop application targeting .NET 8
- Favorites-first home page and searchable settings catalog
- Categorized destinations, using native Windows launch mechanisms
- Customizable favorites stored in the user's local application data
- GitHub Actions build on every push and pull request

## Build

Open `Controlix.sln` with Visual Studio 2022 or build from a Windows command prompt:

```powershell
dotnet restore Controlix.sln
dotnet build Controlix.sln -c Release
dotnet publish src/Controlix/Controlix.csproj -c Release -r win-x64 --self-contained true
```

The GitHub Actions workflow builds the application on a Windows runner and uploads the published output as an artifact.

## Safety and compatibility

Controlix launches Windows destinations; it does not silently change system settings. Some destinations are only available on certain Windows versions, editions, or hardware. Catalog entries should therefore be treated as launch targets, not guarantees that every machine exposes every page.

## License

No license has been selected yet.
