using System.Collections.Generic;
using System.Linq;
using Aga.Controls.Tree;
using Xunit;
using Node = OpenHardwareMonitor.GUI.Node;
using TreeModel = OpenHardwareMonitor.GUI.TreeModel;

namespace OpenHardwareMonitor.Tests {
  public class TreeModelTests {
    [Fact]
    public void ReparentingMovesSubtreeAndInvalidatesItsOldPath() {
      TreeModel model = new TreeModel();
      Node first = new Node("first");
      Node second = new Node("second");
      Node child = new Node("child");
      Node grandchild = new Node("grandchild");
      model.Nodes.Add(first);
      model.Nodes.Add(second);
      first.Nodes.Add(child);
      child.Nodes.Add(grandchild);
      TreePath originalPath = model.GetPath(child);
      Assert.Equal(new object[] { first, child }, originalPath.FullPath);
      Assert.Same(grandchild, Assert.Single(model.GetChildren(originalPath).Cast<Node>()));

      child.Parent = second;

      Assert.Empty(first.Nodes);
      Assert.Same(second, child.Parent);
      Assert.Same(child, Assert.Single(second.Nodes));
      Assert.Empty(model.GetChildren(originalPath).Cast<Node>());
      Assert.Equal(new object[] { second, child, grandchild }, model.GetPath(grandchild).FullPath);
      Assert.Empty(model.GetChildren(new TreePath("not a node")).Cast<Node>());
    }

    [Fact]
    public void HidingAndShowingNodeReportsItsIndexAmongVisibleSiblings() {
      TreeModel model = new TreeModel();
      Node parent = new Node("parent");
      Node hidden = new Node("hidden") { IsVisible = false };
      Node visible = new Node("visible");
      Node target = new Node("target");
      model.Nodes.Add(parent);
      parent.Nodes.Add(hidden);
      parent.Nodes.Add(visible);
      parent.Nodes.Add(target);
      List<TreeModelEventArgs> removed = new List<TreeModelEventArgs>();
      List<TreeModelEventArgs> inserted = new List<TreeModelEventArgs>();
      model.NodesRemoved += (_, args) => removed.Add(args);
      model.NodesInserted += (_, args) => inserted.Add(args);

      target.IsVisible = false;
      target.IsVisible = false;
      Assert.Same(visible, Assert.Single(model.GetChildren(model.GetPath(parent)).Cast<Node>()));
      target.IsVisible = true;

      AssertNodeEvent(Assert.Single(removed), parent, target, 1);
      AssertNodeEvent(Assert.Single(inserted), parent, target, 1);
      Assert.Equal(new[] { visible, target }, model.GetChildren(model.GetPath(parent)).Cast<Node>());
    }

    [Fact]
    public void ForceVisibleIncludesHiddenNodesAndReportsVisibilityAsAChange() {
      TreeModel model = new TreeModel();
      Node parent = new Node("parent");
      Node hidden = new Node("hidden") { IsVisible = false };
      Node target = new Node("target");
      model.Nodes.Add(parent);
      parent.Nodes.Add(hidden);
      parent.Nodes.Add(target);
      List<TreePath> structureChanges = new List<TreePath>();
      List<TreeModelEventArgs> changes = new List<TreeModelEventArgs>();
      model.StructureChanged += (_, args) => structureChanges.Add(args.Path);
      model.NodesChanged += (_, args) => changes.Add(args);
      model.NodesInserted += (_, _) => Assert.Fail("Unexpected insertion");
      model.NodesRemoved += (_, _) => Assert.Fail("Unexpected removal");

      model.ForceVisible = true;
      model.ForceVisible = true;
      target.IsVisible = false;
      TreePath parentPath = model.GetPath(parent);
      Assert.Equal(new[] { hidden, target }, model.GetChildren(parentPath).Cast<Node>());
      AssertNodeEvent(Assert.Single(changes), parent, target, 1);

      model.ForceVisible = false;
      Assert.Empty(model.GetChildren(parentPath).Cast<Node>());
      Assert.Collection(structureChanges,
        path => Assert.True(path.IsEmpty()),
        path => Assert.True(path.IsEmpty()));
    }

    [Fact]
    public void ReplacingAndClearingChildrenDetachesThemAndRaisesEvents() {
      Node parent = new Node("parent");
      Node first = new Node("first");
      Node second = new Node("second");
      Node replacement = new Node("replacement");
      parent.Nodes.Add(first);
      parent.Nodes.Add(second);
      List<Node> added = new List<Node>();
      List<Node> removed = new List<Node>();
      parent.NodeAdded += added.Add;
      parent.NodeRemoved += removed.Add;

      parent.Nodes[0] = replacement;
      Assert.Same(parent, replacement.Parent);
      Assert.Null(first.Parent);
      parent.Nodes.Clear();

      Assert.Empty(parent.Nodes);
      Assert.Null(replacement.Parent);
      Assert.Null(second.Parent);
      Assert.Same(replacement, Assert.Single(added));
      Assert.Equal(new[] { first, second, replacement }, removed);
    }

    private static void AssertNodeEvent(TreeModelEventArgs args, Node parent, Node target, int index) {
      Assert.Same(parent, Assert.Single(args.Path.FullPath));
      Assert.Same(target, Assert.Single(args.Children));
      Assert.Equal(index, Assert.Single(args.Indices));
    }
  }
}
