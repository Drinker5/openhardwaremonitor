using System;
using System.Linq;
using OpenHardwareMonitor.Hardware.LPC;
using OpenHardwareMonitor.Hardware.Mainboard;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class SuperIOHardwareTests {
    [Fact]
    public void StrixB650EIMapsVoltageDividersAndFanHeaders() {
      NuvotonReadings readings = new();
      SuperIOHardware hardware = new(null, readings,
        Identification.GetManufacturer("ASUSTeK COMPUTER INC."),
        Identification.GetModel("ROG STRIX B650E-I GAMING WIFI"), new PersistentSettings());

      hardware.Update();
      var values = hardware.Sensors.ToDictionary(sensor => sensor.Name, sensor => sensor.Value);

      Assert.Equal("Nuvoton NCT6799D", hardware.Name);
      Assert.Equal(5f, values["+5V"]);
      Assert.Equal(12f, values["+12V"]);
      Assert.Equal(3.25f, values["+3.3V"]);
      Assert.Equal(42f, values["Motherboard"]);
      Assert.Equal(900f, values["Chassis Fan"]);
      Assert.Equal(1100f, values["CPU Fan"]);
      Assert.Equal(3000f, values["AIO Pump"]);
      Assert.DoesNotContain(2500f, values.Values);
      hardware.Close();
    }

    private sealed class NuvotonReadings : ISuperIO {
      public Chip Chip => Chip.NCT6799D;
      public float?[] Voltages { get; } = [1.25f, 1, null, 1.625f, 1];
      public float?[] Temperatures { get; } = [null, 50, 42];
      public float?[] Fans { get; } = [900, 1100, 2500, null, null, null, 3000];
      public float?[] Controls { get; } = [];
      public void Update() { }
      public void SetControl(int index, byte? value) => throw new NotSupportedException();
      public byte? ReadGPIO(int index) => throw new NotSupportedException();
      public void WriteGPIO(int index, byte value) => throw new NotSupportedException();
      public string GetReport() => null;
    }
  }
}
