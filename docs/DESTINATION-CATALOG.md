# Windows destination catalog notes

Controlix starts with a deliberately conservative starter catalog. Destinations use one of four launch forms:

- **URI**: Windows Settings URI, such as `ms-settings:display`
- **CPL**: Control Panel applet, such as `appwiz.cpl`
- **MSC**: Microsoft Management Console snap-in, such as `devmgmt.msc`
- **Shell**: Shell namespace command, such as `shell:startup`
- **Command**: Executable or Control Panel command

## Important implementation notes

1. Windows Settings URI availability changes between Windows releases and can depend on edition or installed features.
2. Some destinations may redirect to a different Settings page on newer Windows versions.
3. Launching administrative consoles does not imply elevation. Windows may request credentials or deny access for protected operations.
4. The catalog should eventually store minimum/maximum Windows build, aliases, keywords, and a validation status.
5. The app should never execute arbitrary catalog commands received from an untrusted source. Custom entries are a user-controlled feature and must be clearly separated from built-in entries.

The current catalog is an initial set of common destinations, not a claim that every Windows setting has been enumerated.
