# Cargo Activity

Companion plugin for **Playnite** that renders an industrial "activity archive"
dashboard inside the Cargo theme family.

It reads the session history stored by the
[GameActivity](https://github.com/Lacro59/playnite-gameactivity-plugin) plugin and
turns it into a compact data panel:

- total playtime in the selected range
- active days / total days
- daily average (over active days)
- most active day
- current streak
- per-day bar chart with gap compression (`NO ACTIVITY`)
- weekly volumes (current vs previous week)
- peak distribution by hour of day
- footer with data source, range, last update and record count

Two scopes are available from the panel itself:

| Scope | Data |
|---|---|
| **GAME** | Sessions of the selected game |
| **LIBRARY** | Sessions of every game in the library |

The range can be switched between **7 / 30 / 90 days**. Both choices are stored
in `%APPDATA%\Playnite\ExtensionsData\CargoActivity\settings.json`.

## Requirements

- Playnite 10.x (Desktop mode)
- [GameActivity](https://github.com/Lacro59/playnite-gameactivity-plugin) installed
  and with session data (the block hides itself if the data folder is missing)
- The Cargo theme integration described below

## Install

1. Build the plugin (see below) or download the release.
2. Copy the `CargoActivity` folder into `%APPDATA%\Playnite\Extensions\`.
   The folder must contain `CargoActivity.dll`, `extension.yaml` and `icon.png`.
3. Copy `ArchivoBlack-Regular.ttf` into the theme folder and add the font key
   from `theme-integration/Cargo08.md`.
4. Add the `CargoActivity_Archive` content control to the theme (see below).
5. Restart Playnite.

## Theme integration (Cargo 08)

Inside the `Activity` tab of the game overview (both `GridViewGameOverview.xaml`
and `DetailsViewGameOverview.xaml`), add:

```xml
<ContentControl x:Name="CargoActivity_Archive" Margin="0,0,0,8" />
```

Add the font key to `Constants.xaml`:

```xml
<FontFamily x:Key="CargoActivityDisplayFont">./#Archivo Black</FontFamily>
```

The plugin registers the element as `CargoActivity_Archive`, so Playnite injects
the control automatically and keeps `GameContext` in sync with the selection.

## Build

Requirements: .NET SDK 6+ (or newer) and the `Microsoft.NETFramework.ReferenceAssemblies`
package (restored automatically).

```powershell
dotnet build CargoActivity/CargoActivity.csproj -c Release
```

The output is `CargoActivity/bin/Release/CargoActivity.dll`. The project targets
`.NET Framework 4.6.2`, which is what Playnite 10 expects.

The build references `Playnite.SDK.dll` from a local Playnite installation. If
your Playnite lives somewhere else, update the `HintPath` in the `.csproj`.

## Notes

- Read-only: the plugin never writes to GameActivity data.
- Sessions that cross midnight are split between both days.
- Local time is used for day boundaries; `DateSession` is parsed as UTC.
- Missing or malformed session files are ignored.
- The dashboard is static drawing only (no infinite animations).

## License

MIT. The bundled **Archivo Black** font is licensed under the SIL Open Font
License (see `theme-integration/ArchivoBlack-OFL.txt`).
