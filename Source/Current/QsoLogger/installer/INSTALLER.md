# Building the installers

1. Close the app, then double-click `build-installer.cmd` (the first run needs the internet).
2. Collect `QsoLogger-<version>-x64.msi` from `installer\Output`.
3. For a `setup.exe` as well, install Inno Setup 6 first and run the script again.

Send testers **one** of the two, not both. Neither is code-signed, so Windows will warn them.

## Optional: a Microsoft Setup Project instead
1. In Visual Studio 2022: Extensions > Manage Extensions, install **Microsoft Visual Studio Installer Projects 2022**.
2. Right-click the solution > Add > New Project > **Setup Project**.
3. Right-click it > View > File System > Application Folder > Add > Project Output > QsoLogger.App > **Publish Items**.
4. In that output's properties choose a self-contained win-x64 publish profile, then build the setup project.
