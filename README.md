# Apex for SimHub

Choose a road, oval or rally dashboard for the **SIMDT DT8** or **Waykron 7**. The iRacing layouts show timing, fuel strategy, car settings and pit guidance. Apex Rally shows stage time, gear and speed with full-screen shift lights.

**[Download Apex Setup for Windows](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex-Setup.exe)** · [Apex Oval](#apex-oval) · [Install](#installation) · [Customize](#customization) · [Apex Dashboard plugin](#what-the-apex-dashboard-plugin-does) · [Features](#features) · [Updates](#updates-and-backups) · [Troubleshooting](#troubleshooting)

All six dashboards use **Apex Display Bold**, a custom version of Exo 2 with fixed-width digits. Lap times stay steady as digits change, and gear numbers, N and R share a centered field. Road has clearer conditions and brake bias readouts. Oval has larger secondary labels, and Rally adds a dark edge to text over the Center Out RPM display.

## Dashboard updates

| Dashboard | DT8 | Waykron 7 | Changes |
| --- | --- | --- | --- |
| Road | 1.39.3 | 1.22.3 | Wider brake bias alerts, clearer surface descriptions and neutral colors for missing values |
| Oval | 1.1.6 | 1.1.7 | Centered PIT EXIT, clearer STOP and fuel warnings, and more room for long lap counts and pit speeds |
| Rally | 1.3.2 | 1.3.3 | Stronger Center Out shadows, compact splits, amber countdown, green GO and a revised finish screen |

Road and Oval now show **LOW FUEL (L)** in white on red below 10 litres. To update an existing installation, open **Apex Dashboard → Updates → Check now** in SimHub.

## Screenshots

### SIMDT DT8 · 1280 × 400

![DT8 race screen with lap times at left, gear and speed in the center, fuel at right and car settings below](Apex%20DT8/Apex%20DT8.djson.01.png)

### Waykron 7 · 1024 × 600

![Waykron 7 race screen showing a green live delta, predicted lap, incidents and fuel to add](Apex%20Waykron%207/Apex%20Waykron%207.djson.01.png)

<details>
<summary>Standby screens with the default driver profile</summary>

### SIMDT DT8

![DT8 standby screen with number 00, driver name, checkered flag and local clock](Apex%20DT8/Apex%20DT8.djson.00.png)

### Waykron 7

![Waykron 7 standby screen with the same customizable driver profile and local clock](Apex%20Waykron%207/Apex%20Waykron%207.djson.00.png)

</details>

The previews use sample telemetry. On both displays, **TIME LEFT** is the session clock and **LAPS LEFT** is the estimated range of the fuel in the tank.

### Apex Oval

**Apex Oval for iRacing** puts an analog tachometer, gear and speed in the center. Air and track temperatures flank the dial. Timing and gaps stay on the left, with fuel, litres to add, average consumption and laps left on the right.

**DT8 v1.1.6** and **Waykron 7 v1.1.7** use Apex Display for both regular and caution views. The Waykron lap count scales down for longer estimates. The gear size, RPM scale and shift cues are unchanged.

The flat dial background helps reduce color banding on USB displays. The artwork matches each display’s native layout, with a 384 px dial on DT8 and a 466 px dial on Waykron 7.

Under full-course yellow, **FCY** appears in the upper left of the yellow panel. The gauge keeps its size, RPM range, redline and shift cues. Pit access and incident count appear in the upper right.

![Apex Oval DT8 with the analog tachometer, engine temperatures and fuel strategy](Apex%20Oval%20DT8/Apex%20Oval%20DT8.djson.01.png)

![Apex Oval Waykron 7 with the digital RPM readout in the bottom row](Apex%20Oval%20Waykron%207/Apex%20Oval%20Waykron%207.djson.01.png)

| Full-course yellow and pit access | Pit speed and distance to the box |
| --- | --- |
| ![Waykron 7 showing a full-course yellow with the pits closed](docs/images/oval-caution.png) | ![Waykron 7 warning the driver to slow down on a closed pit road](docs/images/oval-pit.png) |

#### Install and configure Oval

1. Exit SimHub, including the tray icon. Run [Apex Setup](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex-Setup.exe) and select **Apex Oval DT8** or **Apex Oval Waykron 7** and **Apex Dashboard**. Clear any other dashboards you want to leave untouched.
2. Start SimHub and enable the plugin. Under **Devices**, select the matching Apex Oval dashboard. You can also preview it in Dash Studio.
3. Open **Apex Dashboard → Oval**. Use the **DT8** and **Waykron 7** preview buttons to compare sample race screens before saving. The preview uses sample data in metric units. Select Original Apex, Carbon & Papaya, Arctic Blue, British Racing Green or Endurance White. Both Oval screens share this choice independently of road and Rally settings.
4. Choose metric or imperial units and click **Save changes**. Fuel stays in litres. The **Fuel strategy** tab controls rolling consumption, history, reserve and low-fuel warnings.

![Apex Dashboard plugin showing Oval controls](docs/images/oval-settings.png)

| Oval control | How it works |
| --- | --- |
| Redline RPM | Use **0** for the car’s redline. The dial selects a 9,000 or 10,000 RPM scale automatically. |
| Shift cue RPM | **0** follows the car’s shift-light thresholds when available. The marker indicates the recommended shift point. A manual value sets both the marker and the SHIFT cue. Top gear suppresses SHIFT and retains the redline warning. |
| Pit speed limit | **0** reads the track limit. A manual value replaces it in the selected units. Clear overrides when switching tracks or cars. |
| Target buffer | The target sits below the limit by this amount. The default is 2 mph (about 3.22 km/h). The guide displays speed and warnings only. The driver controls the car. |

**Race information.** Lap-limited races show elapsed time. Timed races show time left. The dashboard tracks stint laps, incidents, position, pace laps, restart signals and pit access when supplied by iRacing. Yellow flags fill the center. On pit road, a yellow border keeps the caution visible alongside speed guidance.

**Pit stops.** Follow the target marker and the speed difference. A short WAS OVER reminder follows an overspeed. STOP appears for a confirmed stall or a low-speed arrival within one metre of the box. PIT EXIT replaces the distance on departure.

**Car settings.** Water temperature, oil temperature, oil pressure and brake bias appear along the bottom. Waykron 7 also displays RPM at the dashboard frame rate. A live brake-bias change shows a red popup for two seconds. Pit guidance and engine or shift alerts take priority. When live bias is unavailable, supported cars can display the front bias from the car setup.

### Apex Rally

![Apex Rally on Waykron 7 at low RPM, 80%, 90% and redline](docs/images/rally-shift.png)

![Apex Rally on DT8 at redline](Apex%20Rally%20DT8/Apex%20Rally%20DT8.djson.01.png)

The top timer shows stage time in minutes, seconds and hundredths. Gear fills the center and speed in km/h sits below it.

#### DiRT Rally 2.0 finish screen · v1.3

When DiRT reports a completed stage, **STAGE COMPLETE** replaces the gear and speed with a large finish time. You can open the dashboard after crossing the line and still recover the time while the game supplies the completed-stage data.

| SIMDT DT8 | Waykron 7 |
| --- | --- |
| ![DT8 finish time with marshal reminder](docs/images/rally-finish-dt8.png) | ![Waykron 7 finish time with marshal reminder](docs/images/rally-finish-waykron7.png) |

**STOP BY MARSHAL** appears on an amber strip while the car is moving. The finish time recenters when the reminder clears. The reminder clears when speed reaches 1 km/h or less, or when the telemetry clock and speed stop changing for 400 ms. Follow the in-game marshal instructions.

Apex shows the finish time supplied by telemetry and accepts later corrections. If the result is missing, it can hold the last timed sample near the line or show `--:--.--` until a time arrives. The game’s official result can differ. Apex never adds an estimated penalty.

#### RPM lights

The standalone dashboards use the **Original** palette and layout. Lights build inward at **75%, 80%, 85%, 90% and 95%** of redline. The final step triggers at redline or on the SimHub shift signal. Check the car’s redline RPM if the outer bands stay dark.

#### Customize the shift lights

1. Install **Apex Dashboard 1.3.10** and **Apex Rally DT8 1.3.2** or **Waykron 7 1.3.3** for your display. Enable game telemetry in SimHub.
2. Open **Apex Dashboard → Rally**. Choose a **Color palette** and **RPM layout** independently. Both default to **Original**.
3. Select **DT8** or **Waykron 7** in **RPM preview** and move the slider from 70% to 100%. The display selector changes only the preview.
4. Click **Save changes**. Both rally dashboards share these settings. The iRacing color theme stays separate.

![Rally settings with Glacier and Segmented at 90% RPM on DT8](docs/images/rally-settings.png)

Mix any of the six palettes (**Original**, **Glacier**, **Forest**, **Sunset**, **Night Stage** and **Apex Lime**) with any layout for 36 combinations.

| RPM layout | How the lights build |
| --- | --- |
| Original | Bands move inward from both sides. |
| Center Out | Bands expand from the gear toward the edges. |
| Twin Towers | Two vertical bars rise from the bottom. |
| Segmented | Five separated blocks per side light up toward the center. |
| Top Rail | Lights converge from both ends of a strip above the timer. |
| Frame | Lights follow the edges around the gear. |

**Shift alert** defaults to **Classic**. At redline, Original lights the center band. The other layouts fill the screen with the final palette color. **Full red** overrides that color, and **Flash** alternates red and black every 300 ms. The preview pauses the flash on red.

#### Stage starts and splits

- **Countdown and GO** uses the stage clock in EA SPORTS WRC and DiRT Rally 2.0. Map the **RallyCountdown** action under **Controls and events** and press it at the co-driver’s five-second call. The games can hold the timer at zero before launch, so the countdown needs this manual cue. GO appears automatically during the first 0.65 seconds of a clean stage start, even without a mapped button. A jump directly to a penalty time suppresses GO and the elapsed time keeps the penalty. Follow the in-game start signal.
- **Split differences** replace the timer for three seconds in a compact panel that keeps the RPM bands visible. Green means faster, yellow means slower, and white means tied. WRC compares the previous sector time at matching stage gates. DiRT compares elapsed time at each 1 km checkpoint, using interpolation between samples. These are Apex comparisons, independent of the leaderboard.
- Your first pass records references for the stage and car as identified by telemetry. The plugin keeps up to 2,048 best splits in memory until SimHub exits or the cache fills. Replays use separate references. Missing split data leaves the stage timer visible.

## Installation

### Windows installer

1. Install [SimHub](https://www.simhubdash.com/download-2/) and exit it completely, including the system tray icon.
2. Download and open [Apex Setup](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex-Setup.exe). This unsigned installer works offline. Its [source code](Installer/Setup.cs) is included.
3. Check the SimHub folder. Use **Browse** to select the folder containing `SimHubWPF.exe` if needed.
4. Select the dashboards you want. Leave **Apex Dashboard** selected for a shared driver profile, color theme, Oval and Rally controls and fuel settings. Leave **Apex Display Bold** selected to install the font for your Windows account.
5. Click **Install selected**. Start SimHub, enable **Apex Dashboard** when prompted and select your game.
6. Open **Dash Studio** to preview the dashboard. In **Devices**, open your display’s configuration and choose the matching Apex dashboard. Setup leaves existing device assignments in place.

### Manual installation

Already have SimHub and prefer to import a single dashboard? Download the matching package and double-click it to [import it into Dash Studio](https://github.com/SHWotever/SimHub/wiki/Dash-Studio). Install [Apex Display Bold](https://github.com/raulramires/simhub-apex-dashboard/raw/main/Fonts/ApexDisplay-Bold.ttf) and restart SimHub.

| Display | Resolution | Standalone download |
| --- | --- | --- |
| SIMDT DT8 | 1280 × 400 | [Apex DT8](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20DT8.simhubdash) |
| Waykron 7 | 1024 × 600 | [Apex Waykron 7](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20Waykron%207.simhubdash) |
| SIMDT DT8 | 1280 × 400 | [Apex Rally DT8](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20Rally%20DT8.simhubdash) |
| SIMDT DT8 | 1280 × 400 | [Apex Oval DT8](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20Oval%20DT8.simhubdash) |
| Waykron 7 | 1024 × 600 | [Apex Rally Waykron 7](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20Rally%20Waykron%207.simhubdash) |
| Waykron 7 | 1024 × 600 | [Apex Oval Waykron 7](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20Oval%20Waykron%207.simhubdash) |

Standalone iRacing packages calculate fuel consumption from the current session. To add persistence later, close SimHub and run Apex Setup with only **Apex Dashboard** selected.

## Customization

Open **Apex Dashboard** in the SimHub sidebar. Version **1.3.10** refreshes the Road, Oval and Rally previews.

![Apex Dashboard showing the driver profile, DT8 standby preview and five color palettes](docs/images/plugin.png)

| Tab | What you can do |
| --- | --- |
| **Driver & theme** | Enter a name and number, pick a flag and try all five palettes. Switch between DT8 and Waykron 7, then between Standby and Race. The preview uses sample times and results. |
| **Fuel strategy** | Set the averaging window, history, warning and reserve. The example shows how the reserve changes **TO ADD**. |
| **Rally** | [Customize shift lights](#customize-the-shift-lights), preview RPM levels and toggle the countdown or split differences. |
| **Oval** | [Configure the tachometer, units, color theme and pit guide](#install-and-configure-oval). |
| **Updates** | See installed versions, check for updates and review available releases before installing. |

Choose **Save changes** to apply edits across the first four tabs. **Reset changes** restores your last saved settings. Update preferences save immediately.

If you upgraded from Apex Fuel, the plugin keeps the same DLL and history file. If the new sidebar entry is hidden, open **Additional plugins** and enable **Apex Dashboard** in the main menu. Upgrade the dashboard packages too. Shared settings require DT8 v1.34 or Waykron 7 v1.17 or later.

To use separate profiles, turn off **Share profile and theme** and save. You can then change each dashboard’s own settings in **Dash Studio**. This also works without the plugin.

| Setting | What to enter or select | Default |
| --- | --- | --- |
| **Driver name** | Up to 32 characters. Longer names use a smaller font. | DRIVER NAME |
| **Number** | One to three digits. Leading zeros are preserved, including `007`. | 00 |
| **Nationality** | Choose from 249 country and territory flags, or use the checkered flag. | Checkered flag |
| **Color theme** | Original Apex, Carbon & Papaya, Arctic Blue, British Racing Green or Endurance White | Original Apex |

The name, number and flag appear on standby alongside the local clock. The theme applies to standby and the iRacing race screen. Warning colors stay consistent across themes. For layout edits, open the dashboard in the Dash Studio editor and save a separate copy before updating Apex.

### Fuel settings in the sidebar

| Setting | Default | Effect |
| --- | --- | --- |
| Keep fuel history | On | Turn off to start a session-only average. Existing history stays on disk. |
| Rolling average | 5 laps | Choose 1–10 valid laps. The label follows your selection, such as 3L AVG. |
| Low fuel warning | 10 L | Set to 0 to disable the warning. |
| Extra fuel reserve | 0 L | Add a reserve to the estimated fuel requirement before subtracting fuel on board. |

Profile settings are saved locally in `PluginsData/Common/ApexDashboard.json` inside SimHub. The fuel settings apply to both displays even when the driver profiles are separate.

## What the Apex Dashboard plugin does

**Apex Dashboard** lets you manage both the DT8 and Waykron 7 from one panel in SimHub. It includes [Oval controls](#apex-oval), [Rally controls](#apex-rally) and the fuel calculator previously called Apex Fuel. If you’re upgrading, your saved fuel history carries over.

### Last iRacing result

With the updated Apex Dashboard plugin and Apex DT8 v1.37 or Waykron 7 v1.20, the standby screen shows the track, overall finish, completed laps, best lap and incidents below the clock. Gold, silver and bronze mark the podium. Other finishes use the theme accent and DNF is red.

Keep SimHub running through the checkered flag. Apex uses player telemetry and updates the result as scoring settles. A retirement needs confirmation from the results. Leaving early without a recorded finish keeps the previous result. Practice, qualifying, spectator sessions and replays do not replace it.

Apex saves one result locally in `PluginsData/Common/ApexLastRace.json`. The screen shows **WAITING FOR TELEMETRY** until the first recorded race or when the plugin is unavailable. To check the save status, inspect `ApexFuel.LastRaceStatus` in SimHub.

### One profile for both displays

Open **Driver & theme**, enable **Share profile and theme**, enter your details and click **Save changes**. Both standby screens show your driver details, and the theme applies to standby and racing. You can make these changes without opening Dash Studio.

Prefer a different theme or driver on each display? Turn off **Share profile and theme** and save. Each display will use its own Dash Studio profile. Fuel settings still apply to both.

### Fuel strategy across sessions

Choose a rolling average of **1–10 valid laps**, set the low-fuel warning threshold and add an optional reserve to **TO ADD**. The average also determines **LAPS LEFT**. The reserve only changes the refueling estimate. The plugin never changes your pit service settings.

With **Keep fuel history between sessions** enabled, you can start a race with an estimate from your last outing in the same car on the same track layout. Suppose yesterday’s five valid laps averaged **2.75 L/lap**. With the default five-lap setting, the display changes as you drive.

| Label | Which laps count |
| --- | --- |
| **HIST AVG** | You start at 2.75 L/lap using yesterday’s saved laps. |
| **MIX AVG** | Each new valid lap replaces the oldest saved lap. |
| **5L AVG** | After five valid laps, only the current session contributes. If you choose three laps instead, this becomes **3L AVG** after three valid laps. |

The plugin records valid iRacing practice and race laps. It skips qualifying, formation, pit, refueling, invalidated and full-course caution laps. With history enabled, it saves consumption values in the background to `PluginsData/Common/ApexFuelHistory.json` under SimHub and keeps a `.bak` backup. Turning history off starts a fresh average and leaves saved laps on disk.

### Using the dashboards without the plugin

Both dashboards still provide timing, pit guidance, alerts and per-display customization through Dash Studio. Fuel estimates start after the first full valid lap of each session and use up to five current-session laps. The low-fuel warning defaults to 10 L and the reserve to 0 L.

## Features

This section covers the original iRacing road dashboards. See [Apex Oval](#apex-oval) or [Apex Rally](#apex-rally) for their specific features.

### Race and lap timing

- **Race header** shows position, current lap, live delta against your session best and time remaining. In timed races, `12/~28` means lap 12 of roughly 28, estimated from your best lap, current progress and remaining time. The LAP estimate rounds up (15.1 becomes 16), while LAPS LEFT keeps one decimal of fuel range.
- **Live delta** shows gains in green and losses in red, to the nearest millisecond.
- **PRED, LAST and BEST** show predicted, previous and session-best lap times. A faster prediction is green and a slower one is yellow. The last lap turns green when it matches or sets your best, and yellow when slower. PRED uses SimHub’s session estimate first, then its all-time estimate for the car and track when available. Without a session best, the prediction stays neutral. BEST turns purple when your scored time leads the entire iRacing grid across all classes. LAST also turns purple if it matches that time. Missing times display `--:--:---`.
- **Center panel** shows gear, speed in km/h and your personal incident count. Fixed-width digits keep changing values aligned.
- **Track conditions** appear to the left of the gear. AIR and TRACK use whole degrees Celsius. TRACK uses the crew reading when available and falls back to the track temperature. SURFACE shows [iRacing track wetness](https://sajax.github.io/irsdkdocs/telemetry/trackwetness.html) as DRY, MOSTLY DRY, TRACE (very lightly wet), DAMP (lightly wet), WET (moderately wet), VERY WET or EXTREME WET. Readings refresh once a second and show a dash when unavailable.
- **Flag alerts** temporarily replace the delta. Supported signals are red, black, orange, yellow, checkered, blue, white and green.

### Fuel strategy

| Readout | How to read it |
| --- | --- |
| **FUEL (L)** | Litres in the tank. The panel warns you below 10 L by default. |
| **TO ADD** | Estimated extra litres needed to finish the race. Red means fuel is needed. Green `+0.00` means the current estimate is covered. |
| **HIST AVG** | Litres per lap from saved history for this car and track layout. |
| **MIX AVG** | New valid laps are replacing older laps in the rolling average. |
| **5L AVG** | Average of up to five valid laps from the current session at the default setting. With no history, it starts after the first full valid lap. |
| **LAPS LEFT** | Fuel in the tank divided by the current litres-per-lap average. |

**TO ADD** multiplies estimated laps remaining by average consumption, then subtracts the fuel on board. For example, 10 laps at 2.70 L/lap with 20 L in the tank gives **+7.00 L**. The estimate includes the remaining fraction of the current lap and adds your configured reserve. With a 2 L reserve, this example becomes **+9.00 L**. It does not change your pit service settings.

See [Fuel strategy across sessions](#fuel-strategy-across-sessions) for how the average carries over between sessions.

### Pit lane

The pit panel appears when the limiter is active or you drive into pit lane. The limiter-off warning requires iRacing to report you in the car. Your current speed and gear appear in large digits, with the pit speed limit in smaller digits on the right. Both speeds are in km/h. The bottom row shows the estimated distance to your pit box in metres.

| DT8 · Limiter off | Waykron 7 · At the box |
| --- | --- |
| ![DT8 warning that the limiter is off with 126 metres to the box](docs/images/dt8-limiter-off.png) | ![Waykron 7 showing STOP at the pit box](docs/images/waykron7-stop.png) |

- **PIT LIMITER ON** is green below the limit and amber near the limit. **LIMITER OFF** flashes red in pit lane, even below the limit. **OVER LIMIT** flashes red for overspeed with the limiter on. Speed and distance remain steady.
- **PIT BOX** distance changes from white above 100 m to yellow at 50–100 m, orange from 10 m to under 50 m and red below 10 m.
- **STOP** turns green when iRacing reports the car in its stall or the estimated distance is within one metre in pit lane. **PAST BOX** shows how far you have gone beyond it.

### Car settings and warnings

- The bottom strip shows **TC**, **TC2**, **ABS**, **BB** (brake bias) and **MAP**. Available controls depend on the car. Other supported controls can fill the TC2 and MAP slots.
- A two-second popup shows a changed setting and its new value. Brake bias is red, traction control blue and ABS yellow. Pit guidance takes priority over popups.
- Additional supported settings include fuel mixture, throttle shape, engine braking, front and rear anti-roll bars, differential preload, boost, hybrid regeneration and deployment, TC3 and TC4.
- **IGNITION OFF** replaces the bottom strip with an amber warning while you are in the car with ignition off.
- LED control stays with your existing device software or LED plugin.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Standby stays visible | Check that iRacing is selected and SimHub is receiving live telemetry. |
| Fuel or timing shows `—` | Complete a valid timed lap. TO ADD also needs a race and enough data to estimate the finish. |
| No fuel history after restarting | Check that Apex Dashboard and fuel history are enabled and inspect `ApexFuel.Status` in SimHub’s **Available properties**. |
| Text looks crowded | Install Apex Display Bold and restart SimHub. Check that the dashboard matches the display resolution. |
| A control or pit distance is missing | The car or session may not supply the required telemetry. |

## Updates and backups

### Update notifications

**First time using Oval?** [Install it with Apex Setup](#install-and-configure-oval). The updater skips dashboards that are absent. Older plugins can update to **1.3.10** through **Updates → Check now**. If your current plugin predates Oval support, wait for SimHub to restart and check again for **Oval Waykron 7 v1.1.7** or **Oval DT8 v1.1.6**. Setup checks and installs Apex Display Bold even for dashboard-only updates. Your existing Exo 2 installation stays intact.

Open **Apex Dashboard → Updates** in SimHub. Automatic checks are enabled by default and run in the background once every 24 hours when no game is running. Use **Check now** for a fresh check. Manual checks work during gameplay and display results in the Updates panel without a popup. **Last checked** uses local time in `DD/MM/YYYY HH:mm` format. You can review updates during a game or replay. End the game or switch SimHub from Replay to Live to enable downloads. Beta releases are opt-in. Preferences save immediately. A failed check leaves your installation untouched and can retry after 30 minutes.

Apex compares installed versions of the plugin and all six road, Rally and Oval dashboards. It checks the standard dashboard folders and skips missing components. A notification lists the available versions and release notes.

1. Select **Continue to Setup** to download the verified installer. **Later** defers the reminder for a day. **Skip release** suppresses reminders for that build. **Check now** can revisit it.
2. Save your work and choose the components to update. Local layout edits will be replaced. Select **Cancel** to leave the installation unchanged.
3. Select **Update and restart SimHub** once. Setup requests a normal exit, backs up the selected files, installs the updates and starts SimHub again. If SimHub stays open for 45 seconds, Setup stops without replacing any files. Check for an unsaved document or a pending dialog before retrying.

Upgrading from **1.3.6**? End your game or switch from **Replay** to **Live** first, then select **Check now → Download and review**. The new Setup handles the restart even if the old plugin tells you to exit manually. Dashboard-only updates use the same restart flow.

The plugin retrieves a signed catalog from this GitHub repository. It verifies the publisher signature and checks the downloaded installer's SHA-256 before opening it. The Windows executable itself does not have an Authenticode signature. Inventory comparisons stay on your PC. No telemetry, profile or dashboard files are uploaded. Update preferences and downloads are in `%LOCALAPPDATA%\ApexDashboard\Updates`.

### Backups

Setup backs up files it replaces under `ApexBackups` inside the SimHub folder. After a successful update, Setup keeps the three most recent backup folders across all components. Each contains only files replaced in that run. Failed updates skip cleanup. Setup leaves unrelated folders and links alone. To keep a backup indefinitely, copy it outside `ApexBackups`.

To restore a version, close SimHub and copy the matching files back to their original relative paths. Updating leaves fuel history and device assignments intact.

[Browse version tags](https://github.com/raulramires/simhub-apex-dashboard/tags) for earlier dashboard packages.

## Building and testing

Run `python Oval/build.py` with Pillow to rebuild both Oval packages and `python Oval/preview.py` to refresh the plugin theme previews, then `./Oval/Test.ps1` in PowerShell 7. For the Daytona regression test, use `python Oval/extract.py <recording> <output.ndjson>` and `node Oval/replay.cjs <output.ndjson>`. That test requires the original 22,762-frame recording, which is kept private.

See [font build instructions](Fonts/README.md) to verify the typeface. Run `python Fonts/package_road.py` with Pillow to refresh the road previews and packages. Run `node Apex-Fuel/test-alignment.cjs` after generating all six layouts.

To regenerate both rally packages and previews, run `python Rally/build.py` with Pillow installed. Run `./Rally/Test.ps1` in PowerShell 7 to verify the 36 palette and layout combinations on each display, standalone defaults, shift thresholds, font, timer, late connections and marshal reminders.

With SimHub installed under Program Files (x86), run `./Installer/build.ps1` in PowerShell 7, then `./Installer/Test.ps1`. The build uses all six public dashboard packages and compiles Apex Dashboard against the local SimHub libraries. The test exercises the installer in a temporary directory without registering fonts. Run `./Installer/TestFlow.ps1` to simulate shutdown, timeouts and restart without closing SimHub. Run `Installer/TestUpdate.ps1` in Windows PowerShell 5.1 to verify that component updates preserve settings and IDs. Run `./Apex-Fuel/TestProfile.ps1` to test the WPF settings panel, previews, fuel history, rolling averages, rally timing and race results, and `node Apex-Fuel/test-dashboard.cjs` to check both dashboard integrations.

For the release process and update tests, see [Publishing updates](Updates/README.md).

## Credits and licenses

Apex is available under the [MIT license](LICENSE). Country flags come from [flag-icons 7.3.2](https://github.com/lipis/flag-icons) under its [MIT license](FLAG-LICENSE.txt). [Apex Display Bold](Fonts/README.md) and its source Exo 2 Bold are distributed under the [SIL Open Font License](Fonts/OFL.txt).
