# QSO Logger (0.1, rough)

Open `QsoLogger.sln` in Visual Studio 2022 17.5 or later (".NET desktop development" workload),
set `QsoLogger.App` as the startup project and press F5. NuGet restores SQLite on first build.

The log is saved to `Documents\QsoLogger\log.db`. Back up your logs before testing.

Not done yet: search, reports, CSV/JSON export, band from frequency, licence.

## Getting a test installer from GitHub
1. In GitHub Desktop, add this folder, then **Publish repository** (keep it private for now).
2. Open the repository's **Actions** tab and wait for "Build installer" to finish.
3. Download **QsoLogger-Setup** from the run page and send testers the .exe inside.

The installer is not code-signed, so Windows SmartScreen will warn testers.
