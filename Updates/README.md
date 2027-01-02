# Publishing updates

Use PowerShell 7 on the Windows release machine with SimHub installed. The update feed is the signed `Updates/catalog.json` on the repository's main branch. A Git tag alone does not change the feed.

## Stable release script

Run these commands from the repository root in PowerShell 7.3 or newer. Use the publisher's Windows account with Git, Node.js, SimHub and Windows PowerShell 5.1 installed.

1. Build any changed dashboard packages and update versions, screenshots and documentation first. Run the relevant font and replay checks in [AGENTS.md](../AGENTS.md).
2. Run `./Updates/Deploy.ps1` to test the working files. This includes tracked edits and staged additions. It leaves an unsigned candidate in a unique temporary folder. It skips signing, Git changes, uploads and live installation.
3. Stage the files intended for release and review `git diff --cached --stat`. Leave unrelated new files untracked. Keep the existing installer, verification key and feed unchanged. Start on main at the remote tip without unstaged tracked changes.
4. Publish only after authorization. For example, the following command publishes a prepared Rally fix.

```powershell
./Updates/Deploy.ps1 -Publish -Notes 'Rally keeps the finish time fixed when the marshal reminder clears.'
```

The script validates all six archives, runs the dashboard, plugin and installer checks, signs the tested Setup checksum and verifies the catalog. It creates a commit and tag for each changed dashboard, then a shared release commit and a plugin tag when applicable. It pushes main and the new tags atomically. Publishing stable clears beta.

If the push fails, inspect local commits, tags and remote state before retrying the exact atomic push. The script keeps local commits for recovery. If public verification fails after the push, run `./Updates/Deploy.ps1 -VerifyLive` to retry the plugin download check without rebuilding or publishing. GitHub caches can take several minutes to refresh.

## Manual release and beta builds

1. Increase the first three version components for every changed item. Use both assembly attributes in `Apex-Fuel/Updates.cs` for the plugin. Set dashboard versions in their packaged metadata and dashboard JSON. Leave unchanged versions alone.
2. Run `./Installer/build.ps1` and `./Installer/Test.ps1`. Test the update-only path in the .NET Framework host with `powershell.exe -NoProfile -File Installer/TestUpdate.ps1` on a system that allows local scripts.
3. Run `./Updates/Sign.ps1 -Notes 'Short release notes'`. This reads all seven versions from the installer, hashes it and signs the catalog. The signing process does not require GitHub credentials.
4. Run `./Apex-Fuel/TestProfile.ps1 -TestUpdates`. Verify the changed components, package and checksums before publishing.
5. Push the signed catalog, installer, changed packages and sources together. Avoid rebuilding after signing. Set `$env:APEX_LIVE_FEED='1'` and rerun the update tests to verify the public download after GitHub caches refresh.

For a beta, place the beta build at `Updates/beta/Apex-Setup.exe` without replacing the stable installer. Run the signing command with `-Channel Beta` and publish that package and catalog. Use increasing numeric versions, including when promoting a beta to a stable release. The next stable catalog removes the beta listing.

## Signing key

The plugin embeds `publisher.xml`, the public key. The private signing key stays in `%LOCALAPPDATA%\ApexDashboard\Signing\publisher.dpapi`, protected by Windows for the release user's account. Keep a secure backup of the Windows profile and key. Copying that file to another account alone does not make it usable. Never commit the protected key or publish it with releases. A replacement public key requires an explicit trust migration for installed clients.

The signed payload keeps the two road dashboards, two Rally dashboards and plugin in the original five-entry `Versions` array. The separate `OvalVersions` array lists DT8 and Waykron 7 in that order. Setup uses bits 5 and 6 for Oval so older clients can still request the plugin with bit 4. Its SHA-256 ties the offer to the exact installer. A mismatch, including a partially propagated release, stops the download from being launched. Retry a fresh check after the files are synchronized.
