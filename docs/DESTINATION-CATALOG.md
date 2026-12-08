# Windows destination catalog

Controlix's built-in catalog is a broad index of native Windows destinations. It covers these launch families:

- **Settings URI** — ms-settings: pages documented by Microsoft.
- **Control Panel** — CPL applets and control.exe canonical-name or legacy commands.
- **MMC** — MSC snap-ins, including optional RSAT/server administration tools.
- **Executables and commands** — Windows diagnostic, configuration, accessibility, networking and administration tools.
- **Shell namespace** — shell: known folders and virtual namespace destinations.

The application currently contains the original starter destinations plus 220 additional catalog records. Useful aliases are deliberately retained where Windows exposes the same page through different launch mechanisms.

## Coverage and limits

"All possible Windows destinations" cannot be represented as one fixed, universal list. The set differs by Windows version/build, edition/SKU, installed optional features, RSAT components, hardware, language packs, enterprise policy, installed third-party applications and user profile. Windows also contains undocumented/private URI routes and internal executable entry points that are not a stable public contract.

This catalog aims to be comprehensive for **documented and commonly used built-in end-user and administrator destinations**, not a guarantee that every item exists on every PC.

- Microsoft documents the ms-settings: URI scheme and explicitly warns that page availability varies by Windows version and SKU.
- Some documented URIs are deprecated, removed, redirected, or only work with specific hardware or enrollment state. They remain listed where useful for legacy systems, with that limitation in the description.
- MMC snap-ins such as Local Users and Groups, Local Security Policy and Group Policy Editor are edition-dependent. RSAT/server snap-ins require the corresponding optional tools or server roles.
- Some executable names are optional components or may be removed in later Windows releases.
- shell: names resolve through the Windows Shell namespace and may be redirected by folder configuration, OneDrive, policy or user profile.
- Some commands open a general parent page rather than a dedicated subpage; Windows 11 may consolidate legacy Control Panel surfaces into Settings.
- Some entries need parameters to target an individual device, app package or audio endpoint. The catalog contains the generic entry where possible; it does not fabricate machine-specific identifiers.
- Administrative tools are launched without implicit elevation. UAC and account permissions remain under Windows control.

## Launch handling

The launcher uses ShellExecute (UseShellExecute = true) so Windows resolves registered URI schemes, shell namespace commands, CPL applets, MSC consoles and executable names. Commands that contain arguments are split into executable and argument portions; Controlix does not elevate them automatically.

## Microsoft reference material

1. [Launch Windows Settings — ms-settings URI reference](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings) — official URI catalogue covering Accounts, Apps, Devices, Accessibility, Gaming, Network, Personalization, Privacy, Search, Sound, System, Time and language, and Update.
2. [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names) — canonical Control Panel names, GUIDs, modules and supported OS versions; includes historical/deprecated items and explicit availability caveats.
3. [Launch the default Windows app for a URI](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-default-app) — built-in URI scheme handling.
4. [Windows Commands](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/windows-commands) — official command-line reference. It documents command-line tools, not all of which are interactive destinations, so Controlix intentionally includes GUI-facing utilities rather than every scripting verb or destructive command.
5. [Windows Shell](https://learn.microsoft.com/en-us/windows/win32/shell) — Shell namespace and virtual objects.

## Catalog maintenance

When adding an entry:

1. Prefer a Microsoft-documented URI, canonical Control Panel name, or well-established built-in launch command.
2. Verify the exact target on supported Windows versions when a Windows test machine is available.
3. Record version, SKU, hardware, feature and policy restrictions in the description or metadata.
4. Do not treat an undocumented/private URI as a supported public interface.
5. Do not add destructive command-line verbs (for example disk formatting, registry deletion, service removal or shutdown) as one-click destinations.
6. Keep custom user commands separate from trusted built-in entries.

The catalog is an index of launch targets, not a promise that every target is present on every Windows installation.


## Direct Settings subpages

Every published Settings URI is represented as its own searchable catalog item wherever Microsoft documents a distinct URI. Users do not need to navigate through a parent category first. For example:

- Network & Internet: `ms-settings:network-status`
- Advanced network settings: `ms-settings:network-advancedsettings`
- Ethernet: `ms-settings:network-ethernet`
- Wi-Fi: `ms-settings:network-wifi`
- VPN: `ms-settings:network-vpn`
- Proxy: `ms-settings:network-proxy`

Some visible sections inside Settings do not have a dedicated URI. Microsoft's reference explicitly notes that Advanced display on Windows 11 is a subsection of Display rather than a separate URI page. In those cases Controlix can launch the closest published direct URI, but cannot claim to jump directly to an undocumented internal subsection.

The catalog also includes parameterized routes (for example app-specific features and audio endpoint properties) as generic entries. A specific app package family name, camera symbolic link, audio endpoint ID or interface ID must be supplied to target an individual device or app. These values are machine-specific and are not hard-coded.

The Microsoft URI reference was checked against the documentation updated 2026-11-02. It documents both current routes and legacy/deprecated routes; Controlix keeps compatibility caveats in each affected entry.


## Per-destination icon assets

Each destination has an independent icon asset slot. Add a transparent PNG named exactly after its catalog ID:

`src/Controlix/Assets/Icons/<destination-id>.png`

Recommended artwork: square canvas, transparent background, centered symbol, 64×64 or 128×128 pixels. Controlix loads the matching image when present and falls back to its built-in glyph when it is absent or invalid. The project copies icon assets to build and publish output automatically.

This allows the catalog to move from generic category glyphs to individually designed icons incrementally, without changing the tile layout or launcher logic. No custom icon pack is included yet; the asset pipeline is ready for it.


## Home screen mascot artwork

The mascot illustration is stored at repository-level `Assets/Controlix-Mascot.png`. The WPF project links it into the published application's `Assets` folder, and the favorites home screen loads it as a dedicated mascot tile.
