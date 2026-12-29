# simhub-apex-dashboard
An iRacing focused dashboard for SimHub

## Windows setup

[Download Apex Setup](https://github.com/raulramires/simhub-apex-dashboard/raw/main/packages/Apex-Setup.exe) for the DT8 and Waykron 7. This is an unsigned, offline Windows installer. The [source](Installer/Setup.cs) and [build script](Installer/build.ps1) are included.

1. Install SimHub and exit it completely, including the tray icon.
2. Open Apex Setup. Check the SimHub installation folder and select the dashboards you need. Leave Apex Fuel selected for persistent fuel history. The installer offers Exo 2 Bold if needed.
3. Start SimHub and enable Apex Fuel when prompted. Open Dash Studio and select the dashboard for your display.
4. Open the dashboard settings to change **Driver name**, **Driver number**, **Nationality** and **Color theme**. The standby screen supports up to 32 name characters and three digits, including leading zeros. Each dashboard has separate settings.

| Display | Standalone package | Resolution |
| --- | --- | --- |
| SIMDT DT8 | [Apex DT8](packages/Apex%20DT8.simhubdash) | 1280 × 400 |
| Waykron 7 | [Apex Waykron 7](packages/Apex%20Waykron%207.simhubdash) | 1024 × 600 |

Standalone packages can also be imported directly into SimHub. The installer backs up replaced files under `ApexBackups` in the SimHub folder. To restore a file, close SimHub and copy the matching backup to its original relative path. The installer leaves device assignments and fuel data alone.

Apex Fuel keeps up to five valid iRacing practice or race laps per car and circuit layout in `PluginsData/Common/ApexFuelHistory.json`. HIST AVG uses saved laps, MIX AVG combines saved and new laps, and 5L AVG uses current-session laps. Without the plugin the dashboards use the current session.

## Building and testing

With SimHub installed under Program Files (x86), run `./Installer/build.ps1` in PowerShell, then `./Installer/Test.ps1`. The build uses both public dashboard packages and compiles Apex Fuel against the local SimHub libraries. The test exercises the installer in a temporary directory without registering fonts.

Country flags come from [flag-icons 7.3.2](https://github.com/lipis/flag-icons) under the [MIT license](FLAG-LICENSE.txt). Exo 2 Bold is distributed under the [SIL Open Font License](Installer/OFL.txt).
