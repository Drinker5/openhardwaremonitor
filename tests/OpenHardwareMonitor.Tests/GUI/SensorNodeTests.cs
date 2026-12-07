using System.Drawing;
using System.Globalization;
using OpenHardwareMonitor.GUI;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class SensorNodeTests {
    [Theory]
    [InlineData(SensorType.Voltage, 1.25f, "1.250 V")]
    [InlineData(SensorType.Clock, 2400f, "2400.0 MHz")]
    [InlineData(SensorType.Load, 42.5f, "42.5 %")]
    [InlineData(SensorType.Fan, 1500f, "1500 RPM")]
    [InlineData(SensorType.Flow, 50f, "50 L/h")]
    [InlineData(SensorType.Control, 42.5f, "42.5 %")]
    [InlineData(SensorType.Level, 42.5f, "42.5 %")]
    [InlineData(SensorType.Power, 65.5f, "65.5 W")]
    [InlineData(SensorType.Data, 16.5f, "16.5 GB")]
    [InlineData(SensorType.SmallData, 512.5f, "512.5 MB")]
    [InlineData(SensorType.Factor, 1.25f, "1.250")]
    [InlineData(SensorType.Throughput, 0.5f, "512.0 KB/s")]
    [InlineData(SensorType.Throughput, 1f, "1.0 MB/s")]
    [InlineData(SensorType.Throughput, 2.5f, "2.5 MB/s")]
    public void FormatsReadingsWithTheCorrectUnit(SensorType type, float value, string expected) {
      PersistentSettings settings = new PersistentSettings();
      Sensor sensor = new TestHardware(settings).CreateSensor(type);
      SensorNode node = new SensorNode(sensor, settings, new UnitManager(settings));

      sensor.Value = value;

      Assert.Equal(Localize(expected), node.Value);
    }

    [Fact]
    public void TemperaturePreferenceUpdatesCurrentAndExtremeReadings() {
      PersistentSettings settings = new PersistentSettings();
      UnitManager units = new UnitManager(settings);
      Sensor sensor = new TestHardware(settings).CreateSensor();
      SensorNode node = new SensorNode(sensor, settings, units);
      Assert.Equal("-", node.Value);
      Assert.Equal("-", node.Min);
      Assert.Equal("-", node.Max);
      sensor.Value = 0;
      sensor.Value = 100;
      sensor.Value = 25;

      Assert.Equal(TemperatureUnit.Celsius, units.TemperatureUnit);
      Assert.Equal(Localize("25.0 °C"), node.Value);
      units.TemperatureUnit = TemperatureUnit.Fahrenheit;

      Assert.Equal(Localize("77.0 °F"), node.Value);
      Assert.Equal(Localize("32.0 °F"), node.Min);
      Assert.Equal(Localize("212.0 °F"), node.Max);
      Assert.Equal(TemperatureUnit.Fahrenheit, new UnitManager(settings).TemperatureUnit);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(-40f, -40f)]
    [InlineData(0f, 32f)]
    [InlineData(100f, 212f)]
    public void ConvertsCelsiusToFahrenheit(float? celsius, float? expected) {
      Assert.Equal(expected, UnitManager.CelsiusToFahrenheit(celsius));
    }

    [Fact]
    public void UserOverridesForHiddenSensorAndPlotAreRestored() {
      PersistentSettings settings = new PersistentSettings();
      UnitManager units = new UnitManager(settings);
      Sensor sensor = new TestHardware(settings).CreateSensor(defaultHidden: true);
      SensorNode node = new SensorNode(sensor, settings, units);
      Assert.False(node.IsVisible);
      Assert.False(node.Plot);
      Assert.Null(node.PenColor);
      int selectionChanges = 0;
      node.PlotSelectionChanged += (_, _) => selectionChanges++;

      node.IsVisible = true;
      node.Plot = true;
      node.PenColor = Color.FromArgb(0x80, 0x11, 0x22, 0x33);

      Assert.Equal(2, selectionChanges);
      SensorNode reloaded = new SensorNode(sensor, settings, units);
      Assert.True(reloaded.IsVisible);
      Assert.True(reloaded.Plot);
      Assert.Equal(node.PenColor, reloaded.PenColor);

      node.PenColor = null;
      Assert.Equal(3, selectionChanges);
      Assert.Null(new SensorNode(sensor, settings, units).PenColor);
    }

    private static string Localize(string expected) {
      return expected.Replace(".", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);
    }
  }
}
