# Poco de Pan C# Launcher 1.2.0

This is a separate Windows Forms launcher for the Poco Python assistant.

## Build on Windows

1. Put this repository folder next to the existing Poco files and `.venv`.
2. Double-click `Build_Poco_App.cmd`.
3. Enter the public GitHub repository name such as `lilsilk/PocoDePan` if it is not already saved.
4. Choose **Open Poco**.

The launcher uses the Windows .NET Framework C# compiler. If Windows cannot find
`csc.exe`, install the .NET Framework 4.8 Developer Pack.

## Features

- Launcher version is shown in the header; the currently installed Poco release
  tag is shown below the repository field.
- **Check for updates** remains manual after launch. The launcher does not poll
  GitHub every few seconds.
- **Spotify setup** opens the local `Spotify_Setup.cmd` helper.
- **App locations** lets you save a friendly app name and an exact `.exe`
  path in `%LOCALAPPDATA%\PocoDePan\app_paths.json`. For example, Name
  `Blender`, then Browse to `blender.exe`.
- **Activity log** combines launcher output with Poco task timing and errors.
  It does not record screenshots, prompts, or credentials.

## Local app path behavior

The matching Python assistant reads `app_paths.json` when launching an app by
the saved name. The path remains on this PC. A user can type “Open Blender”
(or the saved app name) and Poco will start that executable. The launcher stores
the entry; it does not download the app.

## Known limitation

This source needs a Windows build to verify the actual WinForms layout and
compiler behavior. The current development environment cannot run Windows Forms.
