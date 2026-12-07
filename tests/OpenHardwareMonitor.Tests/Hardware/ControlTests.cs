using System.Collections.Generic;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class ControlTests {
    [Fact]
    public void SoftwareModeAndValueAreRestoredFromSettings() {
      PersistentSettings settings = new PersistentSettings();
      Sensor sensor = new TestHardware(settings).CreateSensor(SensorType.Control);
      Control control = new Control(sensor, settings, 20, 100);
      Assert.Equal(ControlMode.Undefined, control.ControlMode);

      control.SetSoftware(42.5f);
      Control reloaded = new Control(sensor, settings, 20, 100);

      Assert.Equal("/cpu/0/control/0/control", reloaded.Identifier.ToString());
      Assert.Equal(ControlMode.Software, reloaded.ControlMode);
      Assert.Equal(42.5f, reloaded.SoftwareValue);
      Assert.Equal(20f, reloaded.MinSoftwareValue);
      Assert.Equal(100f, reloaded.MaxSoftwareValue);
      Assert.Equal("42.5", settings.GetValue("/cpu/0/control/0/control/value", ""));
    }

    [Fact]
    public void ModeAndValueEventsAreIndependentAndOnlyFireOnChange() {
      PersistentSettings settings = new PersistentSettings();
      Sensor sensor = new TestHardware(settings).CreateSensor(SensorType.Control);
      Control control = new Control(sensor, settings, 0, 100);
      List<ControlMode> modes = new List<ControlMode>();
      List<float> values = new List<float>();
      control.ControlModeChanged += changed => modes.Add(changed.ControlMode);
      control.SoftwareControlValueChanged += changed => values.Add(changed.SoftwareValue);

      control.SetSoftware(40);
      control.SetSoftware(40);
      control.SetSoftware(50);
      control.SetDefault();
      control.SetDefault();

      Assert.Equal(new[] { ControlMode.Software, ControlMode.Default }, modes);
      Assert.Equal(new[] { 40f, 50f }, values);
      Control reloaded = new Control(sensor, settings, 0, 100);
      Assert.Equal(ControlMode.Default, reloaded.ControlMode);
      Assert.Equal(50f, reloaded.SoftwareValue);
    }

    [Fact]
    public void InvalidSavedModeAndValueUseDefaults() {
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("/cpu/0/control/0/control/mode", "invalid");
      settings.SetValue("/cpu/0/control/0/control/value", "invalid");
      Sensor sensor = new TestHardware(settings).CreateSensor(SensorType.Control);

      Control control = new Control(sensor, settings, 0, 100);

      Assert.Equal(ControlMode.Undefined, control.ControlMode);
      Assert.Equal(0f, control.SoftwareValue);
    }
  }
}
