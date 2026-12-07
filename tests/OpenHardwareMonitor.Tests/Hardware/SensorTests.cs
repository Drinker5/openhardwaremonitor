using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class SensorTests {
    private const string HistoryKey = "/cpu/0/temperature/0/values";

    [Fact]
    public void HistoryAveragesFourPresentReadings() {
      Sensor sensor = new TestHardware(new PersistentSettings()).CreateSensor();
      Assert.Null(sensor.Value);
      Assert.Null(sensor.Min);
      Assert.Null(sensor.Max);

      sensor.Value = 10;
      sensor.Value = 30;
      sensor.Value = null;
      Assert.Null(sensor.Value);
      sensor.Value = 20;
      Assert.Empty(sensor.Values);

      sensor.Value = 40;
      Assert.Equal(25f, Assert.Single(sensor.Values).Value);
      Assert.Equal(40f, sensor.Value);
      Assert.Equal(10f, sensor.Min);
      Assert.Equal(40f, sensor.Max);
    }

    [Fact]
    public void ResettingEachExtremeLeavesTheOtherAndCurrentValueIntact() {
      Sensor sensor = new TestHardware(new PersistentSettings()).CreateSensor();
      sensor.Value = 10;
      sensor.Value = 30;

      sensor.ResetMin();
      Assert.Null(sensor.Min);
      Assert.Equal(30f, sensor.Max);
      Assert.Equal(30f, sensor.Value);
      sensor.Value = 20;
      Assert.Equal(20f, sensor.Min);

      sensor.ResetMax();
      Assert.Null(sensor.Max);
      Assert.Equal(20f, sensor.Min);
      sensor.Value = 15;
      Assert.Equal(15f, sensor.Max);
      Assert.Equal(15f, sensor.Min);
    }

    [Fact]
    public void HistoryKeepsOnlyTheEndpointsOfAnUnchangedRun() {
      PersistentSettings settings = new PersistentSettings();
      DateTime start = DateTime.UtcNow.AddMinutes(-10);
      SensorValue first = new SensorValue(32, start);
      SensorValue repeated = new SensorValue(32, start.AddMinutes(1));
      SensorValue last = new SensorValue(32, start.AddMinutes(2));
      SensorValue changed = new SensorValue(40, start.AddMinutes(3));
      StoreLegacyHistory(settings, first, repeated, last, changed);

      Sensor sensor = new TestHardware(settings).CreateSensor();

      Assert.Collection(sensor.Values,
        sample => Assert.Equal(first, sample),
        sample => Assert.Equal(last, sample),
        sample => Assert.Equal(changed, sample),
        gap => Assert.True(float.IsNaN(gap.Value)));
    }

    [Fact]
    public void ClosingHardwarePersistsHistoryAndReloadAddsAGap() {
      PersistentSettings settings = new PersistentSettings();
      TestHardware hardware = new TestHardware(settings);
      Sensor sensor = hardware.CreateSensor();
      RecordAverage(sensor, 32);
      RecordAverage(sensor, 40);
      SensorValue[] original = [.. sensor.Values];

      hardware.Close();
      Assert.True(settings.Contains(HistoryKey));
      Sensor reloaded = new TestHardware(settings).CreateSensor();

      Assert.Collection(reloaded.Values,
        first => Assert.Equal(original[0], first),
        second => Assert.Equal(original[1], second),
        gap => Assert.True(float.IsNaN(gap.Value)));
      Assert.Null(reloaded.Value);
      Assert.False(settings.Contains(HistoryKey));
    }

    [Fact]
    public void LoadingLegacyHistorySkipsFutureSamplesAndPrunesExpiredOnUpdate() {
      PersistentSettings settings = new PersistentSettings();
      DateTime now = DateTime.UtcNow;
      SensorValue recent = new SensorValue(20, now.AddHours(-1));
      StoreLegacyHistory(settings, new SensorValue(10, now.AddDays(-2)),
        recent, new SensorValue(30, now.AddDays(1)));

      Sensor sensor = new TestHardware(settings).CreateSensor();
      sensor.Value = 25;

      Assert.Collection(sensor.Values,
        sample => Assert.Equal(recent, sample),
        gap => Assert.True(float.IsNaN(gap.Value)));
    }

    [Theory]
    [InlineData("invalid base64")]
    [InlineData("Y29ycnVwdA==")]
    public void UnreadableHistoryIsDiscarded(string storedHistory) {
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue(HistoryKey, storedHistory);

      Sensor sensor = new TestHardware(settings).CreateSensor();

      Assert.Empty(sensor.Values);
      Assert.False(settings.Contains(HistoryKey));
      RecordAverage(sensor, 32);
      Assert.Equal(32f, Assert.Single(sensor.Values).Value);
    }

    [Fact]
    public void CustomNamesSurviveReloadAndEmptyNamesRestoreDefaults() {
      PersistentSettings settings = new PersistentSettings();
      TestHardware hardware = new TestHardware(settings);
      Sensor sensor = hardware.CreateSensor(SensorType.Fan, index: 2);
      hardware.Name = "Processor";
      sensor.Name = "CPU fan";

      TestHardware reloaded = new TestHardware(settings);
      Sensor reloadedSensor = reloaded.CreateSensor(SensorType.Fan, index: 2);
      Assert.Equal("Processor", reloaded.Name);
      Assert.Equal("CPU fan", reloadedSensor.Name);
      Assert.Equal("/cpu/0/fan/2", reloadedSensor.Identifier.ToString());
      Assert.Same(reloaded, reloadedSensor.Hardware);

      reloaded.Name = null;
      reloadedSensor.Name = "";
      Assert.Equal("Test CPU", settings.GetValue("/cpu/0/name", ""));
      Assert.Equal("Test sensor", settings.GetValue("/cpu/0/fan/2/name", ""));
    }

    [Fact]
    public void HardwareNotifiesOnlyOnMembershipChangesAndVisitsOnlyActiveSensors() {
      TestHardware hardware = new TestHardware(new PersistentSettings());
      Sensor first = hardware.CreateSensor();
      Sensor second = hardware.CreateSensor(index: 1);
      List<ISensor> added = new List<ISensor>();
      List<ISensor> removed = new List<ISensor>();
      List<ISensor> visited = new List<ISensor>();
      hardware.SensorAdded += added.Add;
      hardware.SensorRemoved += removed.Add;

      hardware.AddSensor(first);
      hardware.AddSensor(first);
      hardware.AddSensor(second);
      hardware.RemoveSensor(first);
      hardware.RemoveSensor(first);
      hardware.Accept(new SensorVisitor(visited.Add));

      Assert.Equal(new ISensor[] { first, second }, added);
      Assert.Same(first, Assert.Single(removed));
      Assert.Same(second, Assert.Single(hardware.Sensors));
      Assert.Same(second, Assert.Single(visited));
    }

    [Fact]
    public void ParameterOverrideSurvivesReloadUntilReset() {
      PersistentSettings settings = new PersistentSettings();
      ParameterDescription[] descriptions = [new ParameterDescription("Fan Offset", "Fan calibration", 2)];
      Sensor sensor = new TestHardware(settings).CreateSensor(parameters: descriptions);
      IParameter parameter = Assert.Single(sensor.Parameters);
      Assert.Same(sensor, parameter.Sensor);
      Assert.Equal("Fan calibration", parameter.Description);
      Assert.Equal("/cpu/0/temperature/0/parameter/fanoffset", parameter.Identifier.ToString());
      Assert.True(parameter.IsDefault);
      Assert.Equal(2f, parameter.Value);

      parameter.Value = -1.5f;
      Assert.False(parameter.IsDefault);
      Assert.Equal("-1.5", settings.GetValue(parameter.Identifier.ToString(), ""));

      IParameter reloaded = Assert.Single(new TestHardware(settings)
        .CreateSensor(parameters: descriptions).Parameters);
      Assert.False(reloaded.IsDefault);
      Assert.Equal(-1.5f, reloaded.Value);

      reloaded.IsDefault = true;
      Assert.Equal(reloaded.DefaultValue, reloaded.Value);
      Assert.False(settings.Contains(reloaded.Identifier.ToString()));
    }

    [Fact]
    public void InvalidSavedParameterValueFallsBackToTheDefault() {
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("/cpu/0/temperature/0/parameter/offset", "not a number");
      ParameterDescription[] descriptions = [new ParameterDescription("Offset", "Calibration", 2.5f)];

      IParameter parameter = Assert.Single(new TestHardware(settings)
        .CreateSensor(parameters: descriptions).Parameters);

      Assert.Equal(2.5f, parameter.Value);
    }

    private static void RecordAverage(Sensor sensor, float value) {
      for (int i = 0; i < 4; i++)
        sensor.Value = value;
    }

    private static void StoreLegacyHistory(PersistentSettings settings, params SensorValue[] samples) {
      using MemoryStream data = new MemoryStream();
      using (BinaryWriter writer = new BinaryWriter(
        new GZipStream(data, CompressionMode.Compress, leaveOpen: true))) {
        long previous = 0;
        foreach (SensorValue sample in samples) {
          long timestamp = sample.Time.ToBinary();
          writer.Write(timestamp - previous);
          writer.Write(sample.Value);
          previous = timestamp;
        }
      }

      settings.SetValue(HistoryKey, Convert.ToBase64String(data.ToArray()));
    }
  }
}
