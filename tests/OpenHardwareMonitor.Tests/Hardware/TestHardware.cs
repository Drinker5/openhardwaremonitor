using OpenHardwareMonitor.Hardware;
using HardwareDevice = OpenHardwareMonitor.Hardware.Hardware;

namespace OpenHardwareMonitor.Tests {
  internal sealed class TestHardware(ISettings settings)
    : HardwareDevice("Test CPU", new Identifier("cpu", "0"), settings) {

    public override HardwareType HardwareType => HardwareType.CPU;

    public Sensor CreateSensor(SensorType type = SensorType.Temperature, int index = 0,
      bool defaultHidden = false, ParameterDescription[] parameters = null) {
      return new Sensor("Test sensor", index, defaultHidden, type, this, parameters, settings);
    }

    public void AddSensor(ISensor sensor) => ActivateSensor(sensor);

    public void RemoveSensor(ISensor sensor) => DeactivateSensor(sensor);

    public override void Update() { }
  }
}
