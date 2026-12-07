using System.Runtime.Serialization;
using Aga.Controls.Tree;
using Xunit;

namespace OpenHardwareMonitor.UnitTests {
  public class TreeNodeAdvTests {
    [Fact]
    public void GetObjectDataRecordsExpansionTagAndChildCount() {
      TreeNodeAdv node = new TreeNodeAdv("sensor");
      node.Expand();

      SerializationInfo data = GetObjectData(node);

      Assert.True(data.GetBoolean("IsExpanded"));
      Assert.Equal(0, data.GetInt32("NodesCount"));
      Assert.Equal("sensor", data.GetString("Tag"));
    }

    [Fact]
    public void GetObjectDataOmitsNullTag() {
      SerializationInfo data = GetObjectData(new TreeNodeAdv(null));

      Assert.Throws<SerializationException>(() => data.GetValue("Tag", typeof(object)));
    }

    [Fact]
    public void GetObjectDataOmitsNonSerializableTag() {
      SerializationInfo data = GetObjectData(new TreeNodeAdv(new NonSerializableTag()));

      Assert.Throws<SerializationException>(() => data.GetValue("Tag", typeof(object)));
    }

    private static SerializationInfo GetObjectData(TreeNodeAdv node) {
#pragma warning disable SYSLIB0050 // Inspect the existing serialization contract in memory.
      SerializationInfo data = new SerializationInfo(typeof(TreeNodeAdv), new FormatterConverter());
      node.GetObjectData(data, default);
#pragma warning restore SYSLIB0050
      return data;
    }

    private sealed class NonSerializableTag { }
  }
}
