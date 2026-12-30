# Building and releasing

## Build and test the installer locally

Use a Windows x64 machine with the .NET 8 SDK installed. The application targets .NET 8 and is published self-contained, so users do not need to install .NET.

The release workflow runs the test suite first; a release is only built and published when every test passes.

Install the pinned Velopack CLI and build a package:

```powershell
dotnet tool install --global vpk --version 1.2.161
.\build\pack.ps1 -Version 1.0.0
```

The script publishes the self-contained `win-x64` application, generates a Windows icon from `GTFO_GUIEditor\Assets\icon.png`, and creates `Releases\GTFOLevelEditor-Setup.exe` plus the update packages. The application settings and recent-file data stay under the user's AppData directory and are not stored in the install directory.

For a first release or an offline package build, skip fetching a previous release as the delta base:

```powershell
.\build\pack.ps1 -Version 1.0.0 -SkipPreviousReleaseDownload
```

To test installation, run `Releases\GTFOLevelEditor-Setup.exe` as a standard user, verify the Start menu and desktop shortcuts, open a `.rundown` file from Explorer, and confirm the application is listed in Windows Settings for uninstall. Then publish a newer version to a test GitHub repository (or use the release workflow) and verify that the installed app prompts, displays download progress, preserves/cancels unsaved work as appropriate, restarts into the new version, and still opens `.rundown` files. Uninstall from Windows Settings and check that the application association is removed.

## GitHub release workflow configuration

The `.github/workflows/release.yml` workflow runs after pushes to `master` (including merges) and supports manual dispatch. Versions increment automatically as `1.0.<github.run_number>`.

In repository **Settings → Actions → General → Workflow permissions**, allow workflows to create releases by granting read and write access to repository contents. The workflow uses the built-in `GITHUB_TOKEN`, so no personal access token or other repository secret is required. Ensure Actions are enabled and the default/release branch is named `master`; a protected branch should run the workflow after its merge commit is pushed.