# Cargo 08 integration

Two changes are needed in the theme: a content control inside the Activity tab
and the display font key.

## 1. Content control

In `Views/GridViewGameOverview.xaml` and `Views/DetailsViewGameOverview.xaml`,
inside the `GameActivityTabItem` block, right after `<StackPanel>`:

```xml
<ContentControl x:Name="CargoActivity_Archive" Margin="0,0,0,8" />
```

The existing GameActivity chart can stay below it. Playnite injects the plugin
control because the name is `CargoActivity_Archive` and the plugin registers
`SourceName = "CargoActivity"` with the element `Archive`.

## 2. Font

Copy `ArchivoBlack-Regular.ttf` into the theme root and add to `Constants.xaml`:

```xml
<FontFamily x:Key="CargoActivityDisplayFont">./#Archivo Black</FontFamily>
```

The plugin falls back to Segoe UI Black when the key is missing, so the block
still renders without the font.

## 3. Hide the original GameActivity chart

The existing chart can stay under the archive or be hidden with a theme
constant:

```xml
<sys:Boolean x:Key="CargoActivityShowChart">True</sys:Boolean>
```

```yaml
- CargoActivityShowChart: 'Show the original GameActivity chart under the activity archive'
```

Set it to `False` to leave only the archive in the Activity tab. The constant is
read through `DynamicResource`, so a theme reload applies it.

## 3. Result

The Activity tab shows:

- archive header with range and scope/range chips (`GAME` / `LIBRARY`, `7` / `30` / `90`)
- KPI row: total playtime, active days, daily average, most active day, streak
- per-day bar chart (dates and minutes rotated for narrow columns)
- weekly volumes and peak distribution
- footer with source, range, last update and record count

The block is read-only and has no animations.
