# Open Hardware Monitor

- From the repository root, build on Windows with the .NET 10 SDK: `dotnet build`. Use `-c Release` to verify the Release configuration. The application executable is `bin/Release/net10.0-windows/OpenHardwareMonitor.exe` and requires the .NET 10 Desktop Runtime.
- For a portable Windows build, select the `Portable` solution configuration in Rider and build the solution, or run `dotnet build -c Portable` from the repository root. Distribute the contents of `bin/Portable/net10.0-windows/win-x64/publish`; the target machine needs the .NET 10 Desktop Runtime. Settings and temporary driver files are created by the application at runtime.
- `src/OpenHardwareMonitor/` owns the WinForms UI (`GUI/`) and web server (`Utilities/`). `src/OpenHardwareMonitorLib/` owns sensor detection and hardware access (`Hardware/`, `Collections/`). `src/External/` contains the vendored Aga.Controls and OxyPlot projects.
- xUnit tests live in `tests/OpenHardwareMonitor.Tests/`, grouped by subsystem. Add new test files to the explicit `<Compile>` list in `OpenHardwareMonitor.Tests.csproj`. Keep unit tests runnable without physical hardware or installed hardware drivers.
- From the repository root, run `dotnet test -c Release`. To collect Cobertura coverage for the app and library, run `dotnet test -c Release --settings tests/coverage.runsettings --results-directory obj/TestResults`. The report excludes test and vendored assemblies.
- WMI publishing is optional and available on .NET 10. See [WMI setup and compatibility](src/OpenHardwareMonitor/WMI/README.md) for registration and client queries. Builds do not modify the Windows WMI repository.
- The app and library explicitly list their sources and embedded resources in their project files and share `src/Shared/AssemblyVersion.cs`. Preserve the manifest resource names when changing assets.
- Follow `.editorconfig` and the surrounding code style. All projects use C# 14.
