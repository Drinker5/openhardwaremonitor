using System.Linq;
using OpenHardwareMonitor.GUI;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class HardwareNodeTests {
    [Fact]
    public void GroupsSensorsByTypeAndSortsEachGroupBySensorIndex() {
      PersistentSettings settings = new PersistentSettings();
      TestHardware hardware = new TestHardware(settings);
      Sensor fan = hardware.CreateSensor(SensorType.Fan);
      Sensor secondTemperature = hardware.CreateSensor(index: 2);
      Sensor firstTemperature = hardware.CreateSensor(index: 1);
      hardware.AddSensor(fan);
      hardware.AddSensor(secondTemperature);
      HardwareNode node = new HardwareNode(hardware, settings, new UnitManager(settings));

      hardware.AddSensor(firstTemperature);

      Assert.Equal(new[] { SensorType.Temperature, SensorType.Fan },
        node.Nodes.Cast<TypeNode>().Select(group => group.SensorType));
      TypeNode temperatures = Assert.IsType<TypeNode>(node.Nodes[0]);
      Assert.Equal(new ISensor[] { firstTemperature, secondTemperature },
        temperatures.Nodes.Cast<SensorNode>().Select(child => child.Sensor));

      hardware.RemoveSensor(secondTemperature);
      Assert.Same(firstTemperature, Assert.IsType<SensorNode>(Assert.Single(temperatures.Nodes)).Sensor);
      hardware.RemoveSensor(firstTemperature);
      Assert.Equal(SensorType.Fan, Assert.IsType<TypeNode>(Assert.Single(node.Nodes)).SensorType);
    }

    [Fact]
    public void SensorGroupIsVisibleOnlyWhileItContainsAVisibleSensor() {
      PersistentSettings settings = new PersistentSettings();
      TestHardware hardware = new TestHardware(settings);
      Sensor hidden = hardware.CreateSensor(defaultHidden: true);
      hardware.AddSensor(hidden);
      HardwareNode node = new HardwareNode(hardware, settings, new UnitManager(settings));
      TypeNode group = Assert.IsType<TypeNode>(Assert.Single(node.Nodes));
      Assert.False(group.IsVisible);

      Sensor visible = hardware.CreateSensor(index: 1);
      hardware.AddSensor(visible);
      Assert.True(group.IsVisible);
      hardware.RemoveSensor(visible);
      Assert.False(group.IsVisible);

      SensorNode child = Assert.IsType<SensorNode>(Assert.Single(group.Nodes));
      child.IsVisible = true;
      Assert.True(group.IsVisible);
    }

    [Fact]
    public void ExpansionPreferencesForDeviceAndSensorGroupAreIndependent() {
      PersistentSettings settings = new PersistentSettings();
      TestHardware hardware = new TestHardware(settings);
      hardware.AddSensor(hardware.CreateSensor());
      UnitManager units = new UnitManager(settings);
      HardwareNode node = new HardwareNode(hardware, settings, units);
      Assert.True(node.IsExpanded);
      Assert.True(Assert.Single(node.Nodes).IsExpanded);

      node.IsExpanded = false;
      Assert.Single(node.Nodes).IsExpanded = false;
      node.IsExpanded = true;
      HardwareNode restored = new HardwareNode(hardware, settings, units);

      Assert.True(restored.IsExpanded);
      Assert.False(Assert.Single(restored.Nodes).IsExpanded);
    }
  }
}
