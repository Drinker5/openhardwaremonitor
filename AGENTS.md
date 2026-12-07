# Open Hardware Monitor

- Build on Windows with the .NET 10 SDK: `dotnet build OpenHardwareMonitor.slnx`. Use `-c Release` to verify the Release configuration. The application executable is `bin/Release/net10.0-windows/OpenHardwareMonitor.exe` and requires the .NET 10 Desktop Runtime.
- For a portable Windows build, select the `Portable` solution configuration in Rider and build the solution, or run `dotnet build OpenHardwareMonitor.slnx -c Portable`. Distribute the contents of `bin/Portable/net10.0-windows/win-x64/publish`; the target machine needs the .NET 10 Desktop Runtime. Settings and temporary driver files are created by the application at runtime.
- `OpenHardwareMonitor.csproj` owns the WinForms UI (`GUI/`) and web server (`Utilities/`). `OpenHardwareMonitorLib.csproj` owns sensor detection and hardware access (`Hardware/`, `Collections/`). `External/` contains the vendored Aga.Controls and OxyPlot projects.
- WMI queries for hardware detection are available on .NET 10. Publishing sensors to `root/OpenHardwareMonitor` uses .NET Framework instrumentation. Build that variant from a Visual Studio Developer Command Prompt (Visual Studio 2022 17.14 or newer): `msbuild OpenHardwareMonitor.slnx /restore /p:BuildLegacyFramework=true`.
- The app and library share a directory and explicitly list their sources and embedded resources in their project files. Preserve that separation and the manifest resource names when changing assets.
- Follow `.editorconfig` and the surrounding code style. The projects use C# 7.3.
