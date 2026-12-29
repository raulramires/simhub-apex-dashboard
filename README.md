# Apex for SimHub

Two iRacing dashboards for Windows, built for the **SIMDT DT8** and **Waykron 7**. Both show live timing, fuel strategy, car settings and pit guidance. Each layout fits its display at native resolution.

**[Download Apex Setup for Windows](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex-Setup.exe)** Â· [Install](#installation) Â· [Customize](#customization) · [Apex Fuel](#what-apex-fuel-does) Â· [Features](#features) Â· [Troubleshooting](#troubleshooting)

## Screenshots

### SIMDT DT8 Â· 1280 Ã— 400

![DT8 race screen with lap times at left, gear and speed in the center, fuel at right and car settings below](Apex%20DT8/Apex%20DT8.djson.01.png)

### Waykron 7 Â· 1024 Ã— 600

![Waykron 7 race screen showing a green live delta, predicted lap, incidents and fuel to add](Apex%20Waykron%207/Apex%20Waykron%207.djson.01.png)

<details>
<summary>Standby screens with the default driver profile</summary>

### SIMDT DT8

![DT8 standby screen with number 00, driver name, checkered flag and local clock](Apex%20DT8/Apex%20DT8.djson.00.png)

### Waykron 7

![Waykron 7 standby screen with the same customizable driver profile and local clock](Apex%20Waykron%207/Apex%20Waykron%207.djson.00.png)

</details>

The previews use sample telemetry. On both displays, **TIME LEFT** is the session clock and **LAPS LEFT** is the estimated range of the fuel in the tank.

## Installation

### Windows installer

1. Install [SimHub](https://www.simhubdash.com/download-2/) and exit it completely, including the system tray icon.
2. Download and open [Apex Setup](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex-Setup.exe). This unsigned installer works offline. Its [source code](Installer/Setup.cs) is included.
3. Check the SimHub folder. Use **Browse** to select the folder containing `SimHubWPF.exe` if needed.
4. Select one or both dashboards. Leave **Apex Fuel** selected to keep fuel history between sessions. Select **Exo 2 Bold** if the font is missing.
5. Click **Install selected**. Start SimHub, enable **Apex Fuel** when prompted and select iRacing.
6. Open **Dash Studio** to preview the dashboard. In **Devices**, open your displayâ€™s configuration and choose the matching Apex dashboard. Setup leaves existing device assignments in place.

### Manual installation

Already have SimHub and prefer to import a single dashboard? Download the matching package and double-click it to [import it into Dash Studio](https://github.com/SHWotever/SimHub/wiki/Dash-Studio). Install [Exo 2 Bold](https://github.com/raulramires/simhub-apex-dashboard/raw/main/Installer/Exo2-Bold.ttf) if needed.

| Display | Resolution | Standalone download |
| --- | --- | --- |
| SIMDT DT8 | 1280 Ã— 400 | [Apex DT8](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20DT8.simhubdash) |
| Waykron 7 | 1024 Ã— 600 | [Apex Waykron 7](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex%20Waykron%207.simhubdash) |

Standalone packages calculate fuel consumption from the current session. To add persistence later, close SimHub and run Apex Setup with only **Apex Fuel** selected.

## Customization

In **Dash Studio**, find **Apex DT8** or **Apex Waykron 7** and open that dashboardâ€™s settings. Each dashboard has its own profile. Change the fields below and preview the standby screen before driving.

| Setting | What to enter or select | Default |
| --- | --- | --- |
| **Driver name** | Up to 32 characters. Longer names use a smaller font. | DRIVER NAME |
| **Driver number** | One to three digits. Leading zeros are preserved, including `007`. | 00 |
| **Nationality** | Choose from 249 country and territory flags, or use the checkered flag. | Checkered flag |
| **Color theme** | Original Apex, Carbon & Papaya, Arctic Blue, British Racing Green or Endurance White | Original Apex |

The name, number and flag appear on standby alongside the local clock. The theme applies to both screens. Warning colors stay consistent across themes. For layout edits, open the dashboard in the Dash Studio editor and save a separate copy before updating Apex.

## What Apex Fuel does

**Apex Fuel is an optional SimHub plugin that remembers how much fuel you use per lap.** It shares one rolling average between the DT8 and Waykron 7. Both dashboards use that average to estimate **LAPS LEFT** and, during a race, **TO ADD**. The plugin never changes your pit service settings.

For example, if yesterday’s five valid laps averaged **2.75 L/lap**, you can start today’s race with that estimate in the same car on the same track layout. The label tells you where the average comes from.

1. **HIST AVG** — You start with saved laps from previous sessions.
2. **MIX AVG** — Each new valid lap joins the average. Once there are five samples, the oldest drops out as each new one comes in.
3. **5L AVG** — After five valid laps today, only the current session contributes.

**Without the plugin**, both dashboards still calculate fuel estimates after the first complete valid lap of each session. The same applies when you drive a new car and track combination for the first time. Timing, pit guidance, alerts and customization work independently of Apex Fuel.

### What gets saved

The plugin keeps up to five fuel consumption values per car and track layout from iRacing practice and race sessions. It skips qualifying, formation, pit, refueling, invalidated and full-course caution laps.

After each valid lap, Apex Fuel saves the updated history in the background to `PluginsData/Common/ApexFuelHistory.json` inside the SimHub folder. It also keeps a `.bak` backup. To check whether the plugin is saving data, open **Available properties** in SimHub and search for `ApexFuel.Status`.

## Features

### Race and lap timing

- **Race header** shows position, current lap, live delta against your session best and time remaining. In timed races, `12/~28` means lap 12 of roughly 28, estimated from your best lap, current progress and remaining time.
- **Live delta** shows gains in green and losses in red, to the nearest millisecond.
- **PRED, LAST and BEST** show predicted, previous and session-best lap times. A faster prediction is green and a slower one is yellow. The last lap turns green when it matches or sets your best, and yellow when slower.
- **Center panel** shows gear, speed in km/h and your personal incident count. Fixed-width digits keep changing values aligned.
- **Flag alerts** temporarily replace the delta. Supported signals are red, black, orange, yellow, checkered, blue, white and green.

### Fuel strategy

| Readout | How to read it |
| --- | --- |
| **FUEL (L)** | Litres in the tank. The panel warns you below 10 L. |
| **TO ADD** | Estimated extra litres needed to finish the race. Red means fuel is needed. Green `+0.00` means the current estimate is covered. |
| **HIST AVG** | Litres per lap from saved history for this car and track layout. |
| **MIX AVG** | New valid laps are replacing older laps in the rolling average. |
| **5L AVG** | Average of up to five valid laps from the current session. With no history, it starts after the first full valid lap. |
| **LAPS LEFT** | Fuel in the tank divided by the current litres-per-lap average. |

**TO ADD** multiplies estimated laps remaining by average consumption, then subtracts the fuel on board. For example, 10 laps at 2.70 L/lap with 20 L in the tank gives **+7.00 L**. The estimate includes the remaining fraction of the current lap and has no extra safety margin. It does not change your pit service settings.

See [What Apex Fuel does](#what-apex-fuel-does) for how the average carries over between sessions.

### Pit lane

The pit panel replaces gear and speed when the limiter is active or the car enters pit lane. It shows your speed, the pit speed limit in km/h and estimated distance to your box in metres.

| DT8 Â· Limiter off | Waykron 7 Â· At the box |
| --- | --- |
| ![DT8 warning that the limiter is off with 126 metres to the box](docs/images/dt8-limiter-off.png) | ![Waykron 7 showing STOP at the pit box](docs/images/waykron7-stop.png) |

- **PIT LIMITER ON** is green below the limit and amber near the limit. **LIMITER OFF** flashes red in pit lane, even below the limit. **OVER LIMIT** flashes red for overspeed with the limiter on. Speed and distance remain steady.
- **PIT BOX** distance changes from white above 100 m to yellow at 50â€“100 m, orange from 10 m to under 50 m and red below 10 m.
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
| Fuel or timing shows `â€”` | Complete a valid timed lap. TO ADD also needs a race and enough data to estimate the finish. |
| No fuel history after restarting | Check that Apex Fuel is enabled and inspect `ApexFuel.Status` in SimHubâ€™s **Available properties**. |
| Text looks crowded | Install Exo 2 Bold and restart SimHub. Check that the dashboard matches the display resolution. |
| A control or pit distance is missing | The car or session may not supply the required telemetry. |

## Updates and backups

Close SimHub and run the latest installer to update. Setup backs up files it replaces under `ApexBackups` inside the SimHub folder. To restore a version, close SimHub and copy the matching files back to their original relative paths. Updating leaves fuel history and device assignments intact.

[Browse version tags](https://github.com/raulramires/simhub-apex-dashboard/tags) for earlier dashboard packages.

## Building and testing

With SimHub installed under Program Files (x86), run `./Installer/build.ps1` in PowerShell, then `./Installer/Test.ps1`. The build uses both public dashboard packages and compiles Apex Fuel against the local SimHub libraries. The test exercises the installer in a temporary directory without registering fonts.

## Credits and licenses

Apex is available under the [MIT license](LICENSE). Country flags come from [flag-icons 7.3.2](https://github.com/lipis/flag-icons) under its [MIT license](FLAG-LICENSE.txt). Exo 2 Bold is distributed under the [SIL Open Font License](Installer/OFL.txt).
