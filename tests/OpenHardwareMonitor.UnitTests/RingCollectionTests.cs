using System;
using OpenHardwareMonitor.Collections;
using Xunit;

namespace OpenHardwareMonitor.UnitTests {
  public class RingCollectionTests {
    [Fact]
    public void AppendAfterRemovalWrapsAndPreservesOrder() {
      RingCollection<int> values = new RingCollection<int>(3);
      values.Append(10);
      values.Append(20);
      values.Append(30);
      Assert.Equal(10, values.Remove());

      values.Append(40);

      Assert.Equal(3, values.Count);
      Assert.Equal(20, values.First);
      Assert.Equal(40, values.Last);
      Assert.Equal(40, values[2]);
      Assert.Collection(values, value => Assert.Equal(20, value),
        value => Assert.Equal(30, value), value => Assert.Equal(40, value));
    }

    [Fact]
    public void AppendingToFullWrappedBufferKeepsEveryValueInOrder() {
      RingCollection<int> values = new RingCollection<int>(2);
      values.Append(10);
      values.Append(20);
      values.Remove();
      values.Append(30);

      values.Append(40);

      Assert.Equal(20, values.Remove());
      Assert.Equal(30, values.Remove());
      Assert.Equal(40, values.Remove());
      Assert.Empty(values);
      Assert.Throws<InvalidOperationException>(() => values.Remove());
    }

    [Fact]
    public void ClearAllowsWrappedBufferToBeReused() {
      RingCollection<string> values = new RingCollection<string>(2);
      values.Append("first");
      values.Append("second");
      values.Remove();
      values.Append("third");

      values.Clear();

      Assert.Empty(values);
      values.Append("new");
      Assert.Equal("new", Assert.Single(values));
      Assert.Equal("new", values.Remove());
    }
  }
}
