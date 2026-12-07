using System;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.UnitTests {
  public class ComputerTests {
    [Fact]
    public void NewComputerHasNoEnabledHardwareCategories() {
      Computer computer = new Computer();

      Assert.False(computer.MainboardEnabled);
      Assert.False(computer.CPUEnabled);
      Assert.False(computer.RAMEnabled);
      Assert.False(computer.GPUEnabled);
      Assert.False(computer.FanControllerEnabled);
      Assert.False(computer.HDDEnabled);
      Assert.Empty(computer.Hardware);
    }

    [Fact]
    public void ConfiguringClosedComputerDoesNotDiscoverHardware() {
      Computer computer = new Computer();
      computer.HardwareAdded += hardware => Assert.Fail($"Unexpected addition: {hardware.Name}");
      computer.HardwareRemoved += hardware => Assert.Fail($"Unexpected removal: {hardware.Name}");

      computer.MainboardEnabled = true;
      computer.CPUEnabled = true;
      computer.RAMEnabled = true;
      computer.GPUEnabled = true;
      computer.FanControllerEnabled = true;
      computer.HDDEnabled = true;
      computer.Reset();
      computer.Close();

      Assert.True(computer.MainboardEnabled);
      Assert.True(computer.CPUEnabled);
      Assert.True(computer.RAMEnabled);
      Assert.True(computer.GPUEnabled);
      Assert.True(computer.FanControllerEnabled);
      Assert.True(computer.HDDEnabled);
      Assert.Empty(computer.Hardware);
    }

    [Fact]
    public void ReportBeforeOpeningIncludesEmptySensorAndParameterSections() {
      string report = new Computer().GetReport();

      Assert.Contains("Open Hardware Monitor Report", report);
      Assert.Contains("Version: " + typeof(Computer).Assembly.GetName().Version, report);
      Assert.Contains("Common Language Runtime: " + Environment.Version, report);
      Assert.Contains("Operating System: " + Environment.OSVersion, report);

      string emptySections = string.Join(Environment.NewLine, "Sensors", "", "",
        new string('-', 80), "", "Parameters", "", "", "");
      Assert.EndsWith(emptySections, report);
    }
  }
}
