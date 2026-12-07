using System;
using System.Collections.Generic;
using OpenHardwareMonitor.Hardware;
using OpenHardwareMonitor.Hardware.HDD;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class HarddriveTests {
    [Theory]
    [InlineData(true, true, true, typeof(SSDIntel))]
    [InlineData(true, false, true, typeof(GenericHarddisk))]
    [InlineData(false, true, true, typeof(GenericHarddisk))]
    [InlineData(true, true, false, typeof(GenericHarddisk))]
    public void IntelDriveRequiresAModelPrefixAndAReadableSmartSignature(
      bool intelName, bool completeSignature, bool smartEnabled, Type expectedType) {
      FakeSmart smart = new FakeSmart {
        Name = intelName ? "INTEL SSD TEST" : "Generic SSD",
        CanEnableSmart = smartEnabled,
        Attributes = completeSignature
          ? [Attribute(0xE1), Attribute(0xE8), Attribute(0xE9)]
          : [Attribute(0xE1), Attribute(0xE8)]
      };

      AbstractHarddrive drive = OpenDrive(smart);

      Assert.IsType(expectedType, drive);
      Assert.Equal(HardwareType.HDD, drive.HardwareType);
      Assert.Equal("/hdd/2", drive.Identifier.ToString());
    }

    [Fact]
    public void IntelUsesFirstAvailableWriteCounterAndNormalizedRemainingLife() {
      FakeSmart smart = new FakeSmart {
        Name = "INTEL SSD TEST",
        Attributes = [
          Attribute(0xE1, 320), Attribute(0xE8, normalized: 87), Attribute(0xE9),
          Attribute(0xF1, 640), Attribute(0xF2, 960)
        ]
      };
      AbstractHarddrive drive = OpenDrive(smart);

      drive.Update();

      Assert.Equal(3, drive.Sensors.Length);
      Assert.Equal(10f, FindSensor(drive, SensorType.Data, index: 0).Value);
      Assert.Equal(30f, FindSensor(drive, SensorType.Data, index: 1).Value);
      Assert.Equal(87f, FindSensor(drive, SensorType.Level).Value);
    }

    [Fact]
    public void PlextorConvertsHostReadsAndWritesToGigabytes() {
      FakeSmart smart = new FakeSmart {
        Name = "PLEXTOR TEST",
        Attributes = [Attribute(0xF1, 80), Attribute(0xF2, 160)]
      };
      AbstractHarddrive drive = OpenDrive(smart);

      drive.Update();

      Assert.IsType<SSDPlextor>(drive);
      Assert.Equal(2.5f, FindSensor(drive, SensorType.Data, index: 0).Value);
      Assert.Equal(5f, FindSensor(drive, SensorType.Data, index: 1).Value);
    }

    [Theory]
    [InlineData(0xC2)]
    [InlineData(0xE7)]
    [InlineData(0xBE)]
    public void GenericTemperatureSensorAppliesUserCalibration(byte attributeId) {
      FakeSmart smart = new FakeSmart { Attributes = [Attribute(attributeId, 39)] };
      AbstractHarddrive drive = OpenDrive(smart);
      ISensor temperature = Assert.Single(drive.Sensors);
      Assert.Equal(SensorType.Temperature, temperature.SensorType);
      Assert.Single(temperature.Parameters).Value = -2.5f;

      drive.Update();

      Assert.Equal(36.5f, temperature.Value);
    }

    [Fact]
    public void SmartReadingsAreRefreshedOnlyAtTheUpdateInterval() {
      FakeSmart smart = new FakeSmart { Attributes = [Attribute(0xC2, 35)] };
      AbstractHarddrive drive = OpenDrive(smart);
      ISensor temperature = Assert.Single(drive.Sensors);
      drive.Update();
      Assert.Equal(35f, temperature.Value);
      int readsAfterFirstUpdate = smart.ReadCount;
      smart.Attributes = [Attribute(0xC2, 44)];

      for (int i = 0; i < 29; i++)
        drive.Update();

      Assert.Equal(readsAfterFirstUpdate, smart.ReadCount);
      Assert.Equal(35f, temperature.Value);
      drive.Update();
      Assert.Equal(readsAfterFirstUpdate + 1, smart.ReadCount);
      Assert.Equal(44f, temperature.Value);
    }

    [Fact]
    public void ReportIncludesRawValueAndThresholdAndStopsAtTheTerminator() {
      FakeSmart smart = new FakeSmart {
        Thresholds = [new DriveThresholdValue { Identifier = 0xC2, Threshold = 20 }],
        Attributes = [
          Attribute(0xC2, 42, normalized: 90),
          Attribute(0xFE, 1),
          Attribute(0x00),
          Attribute(0x09, 256)
        ]
      };
      AbstractHarddrive drive = OpenDrive(smart);

      string report = drive.GetReport();

      Assert.Contains("Drive name: Test Disk", report);
      Assert.Contains("Firmware version: 1.0", report);
      Assert.Matches(@"(?m)^ C2\s+Temperature\s+2A0000000000\s+100\s+90\s+20\s+42", report);
      Assert.Matches(@"(?m)^ FE\s+Free Fall Protection\s+010000000000\s+100\s+100\s+-\s+-", report);
      Assert.DoesNotMatch(@"(?m)^ (00|09)\s", report);
    }

    [Fact]
    public void MissingDriveWithoutLogicalVolumesIsIgnored() {
      FakeSmart smart = new FakeSmart { IsAvailable = false };

      Assert.Null(AbstractHarddrive.CreateInstance(smart, 2, new PersistentSettings()));
      Assert.Empty(smart.ClosedHandles);
      Assert.Equal(0, smart.ReadCount);
    }

    [Fact]
    public void MissingDriveMetadataFallsBackAndBothHandlesAreClosed() {
      FakeSmart smart = new FakeSmart { Name = null };

      AbstractHarddrive drive = OpenDrive(smart);
      Assert.IsType<GenericHarddisk>(drive);
      Assert.Equal("Generic Hard Disk", drive.Name);
      Assert.Contains("Firmware version: Unknown", drive.GetReport());
      Assert.Single(smart.ClosedHandles);

      drive.Close();

      Assert.Equal(new[] { new IntPtr(1), new IntPtr(2) }, smart.ClosedHandles);
    }

    [Theory]
    [InlineData(40, 2.5f)]
    [InlineData(0, 0f)]
    public void SandforceCalculatesWriteAmplificationAndHidesTemperatureByDefault(
      int hostWrites, float expectedAmplification) {
      FakeSmart smart = new FakeSmart {
        Attributes = [
          Attribute(0xAB), Attribute(0xB1), Attribute(0xE9, 100),
          Attribute(0xEA, hostWrites), Attribute(0xC2, 12, normalized: 40)
        ]
      };
      AbstractHarddrive drive = OpenDrive(smart);
      Assert.IsType<SSDSandforce>(drive);
      Assert.DoesNotContain(drive.Sensors, sensor => sensor.SensorType == SensorType.Factor);

      drive.Update();

      Assert.Equal(expectedAmplification, FindSensor(drive, SensorType.Factor, index: 1).Value);
      ISensor temperature = FindSensor(drive, SensorType.Temperature);
      Assert.True(temperature.IsDefaultHidden);
      Assert.Equal(40f, temperature.Value);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(38, true)]
    public void MicronActivatesOnlyValidTemperatureAndUsesExtendedWriteCounter(
      int rawTemperature, bool hasTemperature) {
      FakeSmart smart = new FakeSmart {
        Attributes = [
          Attribute(0xAB), Attribute(0xAC), Attribute(0xAD), Attribute(0xAE),
          Attribute(0xC4), Attribute(0xCA, 12), Attribute(0xCE), Attribute(0xC2, rawTemperature),
          Attribute(0xF6, 1L << 32), Attribute(0xF7, 100), Attribute(0xF8, 25)
        ]
      };
      AbstractHarddrive drive = OpenDrive(smart);

      drive.Update();

      Assert.IsType<SSDMicron>(drive);
      Assert.Equal(88f, FindSensor(drive, SensorType.Level).Value);
      Assert.Equal(2048f, FindSensor(drive, SensorType.Data).Value);
      Assert.Equal(1.25f, FindSensor(drive, SensorType.Factor).Value);
      if (hasTemperature)
        Assert.Equal((float)rawTemperature, FindSensor(drive, SensorType.Temperature).Value);
      else
        Assert.DoesNotContain(drive.Sensors, sensor => sensor.SensorType == SensorType.Temperature);
    }

    [Fact]
    public void SamsungUsesAllSixBytesOfTheSectorWriteCounter() {
      FakeSmart smart = new FakeSmart {
        Attributes = [
          Attribute(0xB1), Attribute(0xB3), Attribute(0xB5), Attribute(0xB6),
          Attribute(0xB7), Attribute(0xBB), Attribute(0xC3), Attribute(0xC7),
          Attribute(0xF1, (1L << 40) + (1 << 21))
        ]
      };
      AbstractHarddrive drive = OpenDrive(smart);

      drive.Update();

      Assert.IsType<SSDSamsung>(drive);
      Assert.Equal(524289f, FindSensor(drive, SensorType.Data).Value);
    }

    [Fact]
    public void IndilinxReportsNormalizedRemainingLife() {
      FakeSmart smart = new FakeSmart {
        Attributes = [
          Attribute(0x01), Attribute(0x09), Attribute(0x0C), Attribute(0xCE),
          Attribute(0xCF), Attribute(0xD1, raw: 3, normalized: 91)
        ]
      };
      AbstractHarddrive drive = OpenDrive(smart);

      drive.Update();

      Assert.IsType<SSDIndilinx>(drive);
      Assert.Equal(91f, FindSensor(drive, SensorType.Level).Value);
    }

    private static AbstractHarddrive OpenDrive(FakeSmart smart) {
      AbstractHarddrive drive = AbstractHarddrive.CreateInstance(smart, 2, new PersistentSettings());
      Assert.NotNull(drive);
      return drive;
    }

    private static ISensor FindSensor(AbstractHarddrive drive, SensorType type, int index = 0) {
      return Assert.Single(drive.Sensors, sensor => sensor.SensorType == type && sensor.Index == index);
    }

    private static DriveAttributeValue Attribute(byte id, long raw = 0, byte normalized = 100) {
      byte[] rawBytes = new byte[6];
      for (int i = 0; i < rawBytes.Length; i++)
        rawBytes[i] = (byte)(raw >> (8 * i));

      return new DriveAttributeValue {
        Identifier = id, RawValue = rawBytes, AttrValue = normalized, WorstValue = 100
      };
    }

    private sealed class FakeSmart : ISmart {
      private int openedHandles;

      public string Name { get; init; } = "Test Disk";
      public bool IsAvailable { get; init; } = true;
      public bool CanEnableSmart { get; init; } = true;
      public DriveAttributeValue[] Attributes { get; set; } = [];
      public DriveThresholdValue[] Thresholds { get; init; } = [];
      public List<IntPtr> ClosedHandles { get; } = new List<IntPtr>();
      public int ReadCount { get; private set; }
      public IntPtr InvalidHandle => IntPtr.Zero;

      public IntPtr OpenDrive(int driveNumber) => IsAvailable ? new IntPtr(++openedHandles) : InvalidHandle;

      public bool EnableSmart(IntPtr handle, int driveNumber) => CanEnableSmart;

      public DriveAttributeValue[] ReadSmartData(IntPtr handle, int driveNumber) {
        ReadCount++;
        return Attributes;
      }

      public DriveThresholdValue[] ReadSmartThresholds(IntPtr handle, int driveNumber) => Thresholds;

      public bool ReadNameAndFirmwareRevision(IntPtr handle, int driveNumber,
        out string name, out string firmwareRevision) {
        name = Name;
        firmwareRevision = "1.0";
        return name != null;
      }

      public void CloseHandle(IntPtr handle) => ClosedHandles.Add(handle);

      public string[] GetLogicalDrives(int driveIndex) => [];
    }
  }
}
