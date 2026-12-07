using System;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.UnitTests {
  public class IdentifierTests {
    [Fact]
    public void ExtendingIdentifierPreservesParentAndAppendsSegments() {
      Identifier parent = new Identifier("cpu", "0");

      Identifier sensor = new Identifier(parent, "temperature", "1");

      Assert.Equal("/cpu/0", parent.ToString());
      Assert.Equal("/cpu/0/temperature/1", sensor.ToString());
    }

    [Theory]
    [InlineData("two words")]
    [InlineData("two/segments")]
    public void ConstructorsRejectInvalidSegments(string segment) {
      Identifier parent = new Identifier("cpu", "0");

      Assert.Throws<ArgumentException>(() => new Identifier(segment));
      Assert.Throws<ArgumentException>(() => new Identifier(parent, segment));
    }

    [Fact]
    public void IdentifiersWithSamePathHaveValueEquality() {
      Identifier flat = new Identifier("cpu", "0", "temperature");
      Identifier nested = new Identifier(new Identifier("cpu", "0"), "temperature");

      Assert.Equal(flat, nested);
      Assert.Equal(flat.GetHashCode(), nested.GetHashCode());
      Assert.NotEqual(flat, new Identifier("CPU", "0", "temperature"));
    }

    [Fact]
    public void CompareToSortsSegmentsOrdinally() {
      Identifier core2 = new Identifier("cpu", "2");
      Identifier core10 = new Identifier("cpu", "10");

      Assert.True(core10.CompareTo(core2) < 0);
      Assert.True(core2.CompareTo(core10) > 0);
      Assert.Equal(0, core2.CompareTo(new Identifier("cpu", "2")));
    }
  }
}
