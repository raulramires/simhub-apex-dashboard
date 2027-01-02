# Apex for SimHub

These instructions apply to the whole repository. Read [README.md](README.md) for user-facing behavior and [Updates/README.md](Updates/README.md) before publishing. Run commands from the repository root. Check `git status -sb` first and preserve unrelated changes.

**After every implementation or fix, update this file** with relevant changes to behavior, constraints, build steps and regression checks. Correct outdated guidance in place. Keep this a working guide and put user-facing release notes in README.md.

## Where to make changes

Each family targets **SIMDT DT8 (1280 × 400)** and **Waykron 7 (1024 × 600)**. Keep shared behavior consistent across the pair. Check both layouts independently, even when a bug was reported on only one display. Limit device-specific fixes to the affected layout.

| Area | Source and outputs |
| --- | --- |
| Road | Edit the native layouts under `Apex DT8/` and `Apex Waykron 7/`. Keep the matching dashboard JSON, metadata, resources, previews and package in sync. |
| Oval | Edit `Oval/build.py` for artwork and layout and `Oval/telemetry.js` for bindings. Preserve the `// @` section markers the generator reads. Rebuild both dashboards before generating plugin previews with `Oval/preview.py`. |
| Rally | Edit `Rally/build.py` and `Rally/Styles.json`. The generator uses the road standby templates. The plugin also embeds the styles. |
| Apex Dashboard plugin | `Apex-Fuel/` retains the original project name. See `ApexFuel.cs` for telemetry and fuel, `Profile.cs` for preferences, `Results.cs` for race results, `Rally.cs` for stage timing and `Updates.cs` for the updater. The WPF interface lives in `Panel.xaml`, `Panel.cs` and `Preview.cs`. |
| Setup | `Installer/Setup.cs` handles copying, rollback and retention. `Update.cs` handles update selection and preservation of installed data. `UpdateForm.cs` handles the update UI and restart flow. |
| Distribution | `packages/` contains the six public `.simhubdash` archives and `Apex-Setup.exe`. `Updates/catalog.json` is the signed feed. |

Make lasting changes in the generators for Oval and Rally. Review generated diffs for accidental changes to the other device, IDs, versions and artwork. Avoid reformatting entire dashboard JSON files for a small edit.

Keep the dashboard folder, title and file names stable. A `.simhubdash` is a ZIP with paths like `Apex DT8/Apex DT8.djson`. Preserve the exact `.djson.ressources` spelling and include matching sidecars. Check archive contents against the source folder before building Setup.

## Design and telemetry

- Preserve the existing design and functionality unless the task changes them. For preview-only requests, keep mockups separate from production layouts and packages.
- Use the bundled Apex Display family at Bold weight for all six layouts, dial artwork and matching previews. Preserve Segoe UI Symbol for the road warning triangle. Check alignment at native resolution with narrow and wide digits, reverse, neutral, long times, missing values and active alerts. Keep the original themes as defaults and leave physical LED control to the separate LED software.
- Prefer native SimHub components and bindings. Keep per-frame work small. Read shared telemetry once, reuse derived values, and keep file access, network calls, image generation and WPF work out of the telemetry loop. Preserve fast RPM updates. Measure overhead with comparable inputs and distinguish measured results from estimates.
- Handle unavailable telemetry, game changes, session resets, pit transitions and replay seeks. Keep supported standalone behavior when the plugin is missing. Preserve existing property names, setting types, option order and defaults. `Apex-Fuel/compile.ps1` reads theme and flag options from road DT8 settings at indices 0 and 3.
- **Road and fuel** — Round estimated race laps upward and preserve fractional fuel range. Use valid laps for consumption, with five by default. Keep history specific to car and track layout. Reserve affects TO ADD only. Verify missing times, personal and grid bests, pit warnings, settings alerts and idle results where relevant.
- **Oval** — Use flat native-resolution dial artwork. Match regular and FCY gauge size, range, redline, shift marker and gear centering. Check automatic thresholds and manual overrides, top gear, pit access, speed guidance without a limiter and brake bias alerts. Fuel stays in litres in both unit systems.
- **Rally** — Keep palette and RPM layout independently selectable. Check EA SPORTS WRC and DiRT Rally 2.0 timing separately. Preserve the finish time when telemetry resets to zero, handle late connections and clear stale state on restart. A time jump alone does not establish the cause of a penalty.

## Alignment and readability

Track visual work in [the visual audit](docs/visual-improvements.md), separate from the project improvement backlog. Keep the audit IDs stable. Keep updated previews separate from installed dashboards.

- Phase 3A Road uses neutral gray for unavailable delta and control values. Keep zero valid and update colors and alternate value sizing from the shared ApexControls payload. Test transitions between unavailable, alternate and native controls.
- Oval uses white captions on red STOP and low-fuel panels and restores theme labels afterward. Check the Waykron pit badge against the dial and incidents. Test 100.0 pit speed, 1000 / 1000 and 1000/~1500 using measured font widths. The estimate separator packs more digits into the same character count.
- Waykron Rally uses size 240 for GO in Original, standalone fallback and Segmented. Keep numeric countdown sizes independent. Verify all layout branches with SimHub NCalc.

- Apex Display Bold uses fixed-width digits (608 units per 1,000 em), balanced gear glyphs and proportional letters and punctuation. Use natural advances and centered gear fields. Avoid per-character Left bindings, UseMonospacedText and CharWidth overrides. SimHub cannot bind CharWidth dynamically. Test field sizes with actual glyph widths.
- Road uses one complete brake bias string in the appropriate popup size. Check 5.2%, 53.2% and 100.0%, long driver names, three-digit numbers, wetness and temperature labels on both devices.
- Check Oval AIR/TRACK, TO GO, STINT and bottom labels in green and FCY, especially estimated four-digit laps, pit access beside incidents and 100.0 pit speed on Waykron. Keep the vertical gear alignment independent of horizontal centering.
- Rally Center Out uses a centered black ShadowBlur binding on time, speed and gear/start for contrast. Use blur 8 for gear and cue and 4 for timer and speed. Other layouts use zero blur. Preserve centered, bounded text fields to limit WPF shadow cost. Test split widths of 250 and 310 px, long splits, amber countdown, green GO, and a fixed finish time position before and after the marshal warning clears. Reserve the bottom strip in both finish states and toggle only the warning. The WPF preview approximates the edge with a stroke.
- Keep Installer/Exo2-Bold.ttf as the upstream source. See Fonts/README.md for dependencies and licensing. Rebuild the font only for typeface changes. Refresh all dependent layouts, raster artwork and plugin previews when changing metrics.

- Phase 3B keeps Road popups at 832 × 174 and 688 × 264. Only BB stacks BRAKE and BIAS over the colored label area. Keep the setting and value visible together. Test other controls and the extended value separately.
- Keep surface qualifiers inside the conditions group above speed and refresh at 1 Hz. Preserve the DT8 strip gaps and variable-width alternate settings. Both families use white LOW FUEL (L) on #BB2025. Oval PIT EXIT replaces the box caption only when the shared pit state reports exit. Regenerate the embedded Oval previews when changing captions.

- Keep $type first on every new SimHub item. Test both the SimHub screen loader and the plugin preview. Non-text geometry needs a numeric zero size in Preview.ps1. Keep inline alignment in Preview.cs synchronized with the DT8 strip.

## Build and test

Use Windows with PowerShell 7, SimHub at `C:\Program Files (x86)\SimHub`, the .NET Framework compiler, Node.js and Python with Pillow. Keep C# compatible with the Framework compiler used by the scripts. Run the relevant checks below and inspect native command exit codes. Use Windows PowerShell 5.1 for `TestUpdate.ps1`.

### Road and plugin

```powershell
node Apex-Fuel/test-alignment.cjs
node Apex-Fuel/test-dashboard.cjs
node Apex-Fuel/test-conditions.cjs
node Apex-Fuel/test-race.cjs
node Apex-Fuel/test-results.cjs
./Apex-Fuel/TestProfile.ps1
```

The profile test compiles the plugin into a temporary folder. For a standalone build, give `./Apex-Fuel/compile.ps1` a temporary `-OutputPath`. Keep loose `ApexFuel.Plugin.dll` files out of Git.

### Generated dashboards

Run the generator only for the family being changed. For verification alone, run the tests against the existing outputs.

```powershell
python Fonts/test_font.py
python Fonts/package_road.py
python Oval/build.py
python Oval/preview.py
./Oval/Test.ps1

python Rally/build.py
./Rally/Test.ps1
```

Use the original private 22,762-frame Daytona recording for `Oval/replay.cjs`. Its assertions are specific to that recording. With `$recording` set to its path, run the following commands.

```powershell
$samples = Join-Path $env:TEMP ("Apex-" + [guid]::NewGuid() + ".ndjson")
python Oval/extract.py $recording $samples
node Oval/replay.cjs $samples
```

State which checks ran and what remains unverified. Distinguish synthetic tests, replay checks, rendered previews and physical display testing.

### Setup without changing the published binary

```powershell
$candidate = Join-Path $env:TEMP ("Apex-Setup-" + [guid]::NewGuid() + ".exe")
./Installer/build.ps1 -OutputPath $candidate
./Installer/Test.ps1 -SetupPath $candidate
powershell.exe -NoProfile -File ./Installer/TestUpdate.ps1 -SetupPath $candidate
./Installer/TestFlow.ps1
```

Use disposable installations for destructive and rollback tests. The flow test simulates shutdown and restart. Leave live SimHub files, settings, device assignments, fuel history and backups intact during development. Prefer delivery through the plugin updater when possible.

## Update behavior to preserve

Setup embeds Fonts/ApexDisplay-Bold.ttf. Keep the manual font option selected by default. Automatic installs, including dashboard-only updates, verify the per-user font before backup cleanup. Preserve content checks, repair and rollback of selected files if registration fails. Test with temporary folders and simulated registration. Check real font discovery separately when deploying through the plugin.

- Automatic checks run in the background when idle. Manual checks and review work during a game or replay. Keep downloads blocked until the game ends and replay mode is off. Require user confirmation before installation.
- Update only selected, installed, older components. Preserve dashboard IDs and compatible user settings. Request a normal SimHub exit, abort on timeout, roll back failed replacements and restart after success. Dashboard-only updates follow the same restart flow.
- After successful updates, retain the three newest recognized Setup backups across all components, including the current backup. Skip pruning on failure. Leave unrelated folders, custom files and links alone. Cleanup belongs in Setup and must never invalidate a successful update.

## Public releases

Use `./Updates/Deploy.ps1` for a local dry run. Follow [Updates/README.md](Updates/README.md) for staged stable publishing with explicit authorization. Use `-VerifyLive` to retry a published release. The script handles the build, signing, separate dashboard commits, atomic push and verification steps below.

1. Publish only when requested. Keep public defaults `DRIVER NAME`, `00` and `checkered`. Keep personal profiles, recordings, extracted telemetry, local backups and private signing material out of Git. Retain the project, flag and font licenses.
2. Version changed components independently. Match dashboard `DashboardVersion` in the layout, metadata and package. Update both plugin assembly version attributes in `Apex-Fuel/Updates.cs` for plugin releases. Setup inherits the plugin version. Installer-only changes take effect on the next component update and do not trigger a separate notification.
3. Refresh affected packages, previews, screenshots and README instructions. Keep individual dashboard version commits separate and follow existing tag patterns when tagging releases. Review `git diff --check` and the staged paths.
4. Follow [Publishing updates](Updates/README.md). Build the release with `./Installer/build.ps1` and repeat the Setup tests against its default output. Sign the tested binary's catalog using `./Updates/Sign.ps1 -Notes '...'`. Stable signing clears the beta entry. Keep the private key on the release machine. Never edit the signed payload by hand.
5. Run `./Apex-Fuel/TestProfile.ps1 -TestUpdates` and verify the installer SHA-256 matches the signed entry. Rebuilding changes the binary and requires signing again. Push the matching installer, packages, source, docs and catalog together to `main`.
6. Verify the remote commit and run `$env:APEX_LIVE_FEED='1'` followed by `./Apex-Fuel/TestProfile.ps1 -TestUpdates` in a fresh PowerShell session. If GitHub caches lag, retry after propagation. Report any verification still pending.
