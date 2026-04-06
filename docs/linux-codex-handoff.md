# Linux Codex Handoff

This branch contains repository-safe setup changes made while packaging and testing the Godot game on Windows.

What was intentionally committed:

- `BouncingBallDemo.csproj`
  - Upgraded `Godot.NET.Sdk` from `4.5.0` to `4.6.2`.
- `BouncingBallDemo.sln`
  - Added because Godot C# export requires a solution file.
- `NuGet.Config`
  - Replaced a hard-coded Linux-specific local package path with an environment-variable-based path:
    - `%GODOT_NUGET_SOURCE%/GodotSharp/Tools/nupkgs`
  - NuGet config uses Windows-style `%VAR%` syntax even on Linux.
- `.gitignore`
  - Ignores local packaging/test artifacts such as `export_presets.cfg`, `*.log`, and `*.csproj.old`.

What was intentionally not committed:

- Export presets used for Windows packaging
- Build/export logs
- Distribution folders, zips, installers, or installer test installs
- Any machine-specific packaged output

Linux setup expectation:

1. Install Godot .NET 4.6.2 on Linux.
2. Set `GODOT_NUGET_SOURCE` to the root Godot install directory that contains `GodotSharp/Tools/nupkgs`.
3. Run `dotnet build BouncingBallDemo.csproj` or open/import the project in Godot 4.6.2 .NET.

Example Linux environment variable shape:

- `export GODOT_NUGET_SOURCE=/home/rlong/Applications/Godot/4.6.2-stable-dotnet/Godot_v4.6.2-stable_mono_linux_x86_64`

Windows note:

- On this Windows machine the equivalent value was:
  - `C:/Users/rlong/AppData/Local/Microsoft/WinGet/Packages/GodotEngine.GodotEngine.Mono_Microsoft.Winget.Source_8wekyb3d8bbwe/Godot_v4.6.2-stable_mono_win64`
