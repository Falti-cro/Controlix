# Controlix

**Your Windows. Your controls.**

Controlix is a lightweight launcher for Windows settings and administration tools. It brings Settings URI destinations, Control Panel applets, MMC consoles, shell folders, and Windows utilities into one searchable place, with a favorites-first home page.

## Catalog

The built-in catalog currently contains **344 destinations** spanning:

- Windows Settings pages (ms-settings:)
- Control Panel applets and control.exe targets
- Microsoft Management Console snap-ins (MSC)
- Windows executables and GUI-oriented administration commands
- Shell known folders and virtual namespace destinations

Availability varies by Windows version/build, edition, optional components, hardware, policy and installed applications. See [the destination catalog notes](docs/DESTINATION-CATALOG.md) for coverage, compatibility caveats and Microsoft references.

## Build

Controlix targets .NET 10 for Windows and uses WPF.

Restore and build with dotnet restore Controlix.sln and dotnet build Controlix.sln -c Release. Publish with dotnet publish src/Controlix/Controlix.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true.

The published application is framework-dependent: the target PC needs the .NET 10 Desktop Runtime. The GitHub Actions workflow builds on Windows and uploads the published output.

## Safety and compatibility

Controlix launches Windows destinations; it does not silently change system settings. Administrative tools are not implicitly elevated. Some destinations are only available on certain Windows versions, editions, hardware configurations or installed features.

## License

No license has been selected yet.
