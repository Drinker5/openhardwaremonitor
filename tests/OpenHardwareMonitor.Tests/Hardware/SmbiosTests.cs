using OpenHardwareMonitor.Hardware;
using OpenHardwareMonitor.Hardware.Mainboard;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class SmbiosTests {
    [Fact]
    public void BiosAndSystemDecodeOneBasedStringIndices() {
      SMBIOS.BIOSInformation bios = new SMBIOS.BIOSInformation(0, 1,
        [0, 6, 1, 0, 2, 1], ["F23", "BIOS vendor"]);
      byte[] systemData = new byte[0x1B];
      systemData[0x04] = 2;
      systemData[0x05] = 1;
      systemData[0x06] = 4;
      systemData[0x07] = 3;
      systemData[0x1A] = 5;

      SMBIOS.SystemInformation system = new SMBIOS.SystemInformation(1, 0x102, systemData,
        ["Workstation", "System vendor", "Serial", "Revision", "Product family"]);

      Assert.Equal("BIOS vendor", bios.Vendor);
      Assert.Equal("F23", bios.Version);
      Assert.Equal("System vendor", system.ManufacturerName);
      Assert.Equal("Workstation", system.ProductName);
      Assert.Equal("Revision", system.Version);
      Assert.Equal("Serial", system.SerialNumber);
      Assert.Equal("Product family", system.Family);
    }

    [Fact]
    public void BaseBoardTrimsFirmwareStringsAndTreatsInvalidIndicesAsMissing() {
      SMBIOS.BaseBoardInformation board = new SMBIOS.BaseBoardInformation(2, 0x0102,
        [2, 8, 2, 1, 1, 2, 0, 3], ["  ASUSTeK COMPUTER INC.  ", " P8Z77-V "]);

      Assert.Equal(2, board.Type);
      Assert.Equal(0x0102, board.Handle);
      Assert.Equal("ASUSTeK COMPUTER INC.", board.ManufacturerName);
      Assert.Equal("P8Z77-V", board.ProductName);
      Assert.Empty(board.Version);
      Assert.Empty(board.SerialNumber);
      Assert.Equal(Manufacturer.ASUS, Identification.GetManufacturer(board.ManufacturerName));
      Assert.Equal(Model.P8Z77_V, Identification.GetModel(board.ProductName));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("To be filled by O.E.M.")]
    [InlineData("Unrecognized hardware")]
    public void MissingOrUnrecognizedBoardNamesUseUnknown(string firmwareName) {
      Assert.Equal(Manufacturer.Unknown, Identification.GetManufacturer(firmwareName));
      Assert.Equal(Model.Unknown, Identification.GetModel(firmwareName));
    }

    [Fact]
    public void ProcessorDecodesCoreCountsAndLittleEndianClock() {
      byte[] data = new byte[0x26];
      data[0x07] = 1;
      data[0x10] = 2;
      data[0x12] = 0x90;
      data[0x13] = 0x01;
      data[0x23] = 8;
      data[0x24] = 6;
      data[0x25] = 12;

      SMBIOS.ProcessorInformation processor = new SMBIOS.ProcessorInformation(4, 1, data,
        [" CPU vendor ", " Processor model "]);

      Assert.Equal("CPU vendor", processor.ManufacturerName);
      Assert.Equal("Processor model", processor.Version);
      Assert.Equal(8, processor.CoreCount);
      Assert.Equal(6, processor.CoreEnabled);
      Assert.Equal(12, processor.ThreadCount);
      Assert.Equal(400, processor.ExternalClock);
    }

    [Fact]
    public void OldShortProcessorRecordLeavesUnavailableFieldsAtDefaults() {
      byte[] data = new byte[0x13];
      data[0x07] = 1;
      data[0x12] = 0x90;

      SMBIOS.ProcessorInformation processor = new SMBIOS.ProcessorInformation(4, 1, data, ["Vendor"]);

      Assert.Equal("Vendor", processor.ManufacturerName);
      Assert.Empty(processor.Version);
      Assert.Equal(0, processor.CoreCount);
      Assert.Equal(0, processor.CoreEnabled);
      Assert.Equal(0, processor.ThreadCount);
      Assert.Equal(0, processor.ExternalClock);
    }

    [Fact]
    public void MemoryDeviceDecodesLocationIdentityAndSpeed() {
      byte[] data = new byte[0x1B];
      data[0x10] = 1;
      data[0x11] = 2;
      data[0x15] = 0x80;
      data[0x16] = 0x0C;
      data[0x17] = 3;
      data[0x18] = 4;
      data[0x1A] = 5;

      SMBIOS.MemoryDevice memory = new SMBIOS.MemoryDevice(0x11, 1, data,
        [" DIMM A1 ", " Bank 0 ", " Vendor ", " 12345 ", " Part number "]);

      Assert.Equal("DIMM A1", memory.DeviceLocator);
      Assert.Equal("Bank 0", memory.BankLocator);
      Assert.Equal("Vendor", memory.ManufacturerName);
      Assert.Equal("12345", memory.SerialNumber);
      Assert.Equal("Part number", memory.PartNumber);
      Assert.Equal(3200, memory.Speed);
    }
  }
}
