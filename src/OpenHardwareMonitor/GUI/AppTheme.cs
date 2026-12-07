/*

  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OpenHardwareMonitor.GUI {
  internal static class AppTheme {
    internal static readonly Color Background = Color.FromArgb(30, 32, 36);
    internal static readonly Color Surface = Color.FromArgb(40, 43, 48);
    internal static readonly Color Border = Color.FromArgb(70, 75, 84);
    internal static readonly Color Selection = Color.FromArgb(38, 57, 77);
    internal static readonly Color Text = Color.FromArgb(232, 235, 240);
    internal static readonly Color MutedText = Color.FromArgb(170, 179, 192);
    private static readonly Color Accent = Color.FromArgb(142, 193, 252);
    // Plot colors also label the sensors in selected tree rows.
    private static readonly double MinimumPlotLuminance =
      4.5 * (GetLuminance(Selection) + 0.05) - 0.05;
    private static readonly ToolStripRenderer DarkMenuRenderer =
      new DarkMenuStripRenderer();

    internal static bool IsDark { get; private set; }

    internal static void SetDark(bool dark) {
      if (IsDark == dark)
        return;

      IsDark = dark;
      if (dark)
        ToolStripManager.Renderer = DarkMenuRenderer;
      else
        ToolStripManager.RenderMode = ToolStripManagerRenderMode.Professional;
    }

    internal static void RegisterWindow(Form form) {
      form.HandleCreated += (_, _) => UpdateWindowCaption(form);
      UpdateWindowCaption(form);
    }

    internal static void UpdateWindowCaption(Form form) {
      if (!form.IsHandleCreated || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
        return;

      const int UseImmersiveDarkMode = 20;
      const int UseImmersiveDarkModeBefore20H1 = 19;
      int value = IsDark ? 1 : 0;
      if (DwmSetWindowAttribute(form.Handle, UseImmersiveDarkMode, ref value,
          sizeof(int)) != 0)
        DwmSetWindowAttribute(form.Handle, UseImmersiveDarkModeBefore20H1,
          ref value, sizeof(int));
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window,
      int attribute, ref int value, int size);

    internal static void ApplyToDialog(Form form) {
      if (!IsDark)
        return;

      ApplyDialogColors(form);
      RegisterWindow(form);
    }

    private static void ApplyDialogColors(Control control) {
      switch (control) {
        case Button button:
          button.FlatStyle = FlatStyle.Flat;
          button.FlatAppearance.BorderColor = Border;
          button.FlatAppearance.MouseOverBackColor = Selection;
          button.FlatAppearance.MouseDownBackColor = Background;
          button.BackColor = Surface;
          break;
        case LinkLabel link:
          link.LinkColor = Accent;
          link.ActiveLinkColor = Text;
          link.VisitedLinkColor = Accent;
          break;
        case DataGridView grid:
          grid.BackgroundColor = Background;
          grid.GridColor = Border;
          grid.EnableHeadersVisualStyles = false;
          ApplyCellColors(grid.DefaultCellStyle, Background);
          ApplyCellColors(grid.ColumnHeadersDefaultCellStyle, Surface);
          ApplyCellColors(grid.RowHeadersDefaultCellStyle, Surface);
          return;
        case TextBoxBase:
        case UpDownBase:
        case Panel:
          control.BackColor = Background;
          break;
        case Form:
          control.BackColor = Surface;
          break;
        case Label when control.BackColor == SystemColors.Window:
          control.BackColor = Background;
          break;
      }

      control.ForeColor = Text;
      foreach (Control child in control.Controls)
        ApplyDialogColors(child);
    }

    private static void ApplyCellColors(DataGridViewCellStyle style, Color background) {
      style.BackColor = background;
      style.ForeColor = Text;
      style.SelectionBackColor = Selection;
      style.SelectionForeColor = Text;
    }

    internal static Color GetPlotColor(Color color) {
      while (GetLuminance(color) < MinimumPlotLuminance) {
        color = Color.FromArgb(color.R + (256 - color.R) / 4,
          color.G + (256 - color.G) / 4, color.B + (256 - color.B) / 4);
      }
      return color;
    }

    private static double GetLuminance(Color color) {
      static double Linearize(byte channel) {
        double value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 :
          Math.Pow((value + 0.055) / 1.055, 2.4);
      }

      return 0.2126 * Linearize(color.R) + 0.7152 * Linearize(color.G) +
        0.0722 * Linearize(color.B);
    }

    private sealed class DarkMenuColors : ProfessionalColorTable {
      public override Color MenuStripGradientBegin => Surface;
      public override Color MenuStripGradientEnd => Surface;
      public override Color ToolStripDropDownBackground => Surface;
      public override Color ImageMarginGradientBegin => Surface;
      public override Color ImageMarginGradientMiddle => Surface;
      public override Color ImageMarginGradientEnd => Surface;
      public override Color MenuBorder => Border;
      public override Color MenuItemBorder => Selection;
      public override Color MenuItemSelected => Selection;
      public override Color MenuItemSelectedGradientBegin => Selection;
      public override Color MenuItemSelectedGradientEnd => Selection;
      public override Color MenuItemPressedGradientBegin => Selection;
      public override Color MenuItemPressedGradientMiddle => Selection;
      public override Color MenuItemPressedGradientEnd => Selection;
      public override Color SeparatorDark => Border;
      public override Color SeparatorLight => Surface;
    }

    private sealed class DarkMenuStripRenderer : ToolStripProfessionalRenderer {
      internal DarkMenuStripRenderer() : base(new DarkMenuColors()) {
        RoundedEdges = false;
      }

      protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
        e.TextColor = e.Item.Enabled ? Text : MutedText;
        base.OnRenderItemText(e);
      }

      protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) {
        e.ArrowColor = e.Item.Enabled ? Text : MutedText;
        base.OnRenderArrow(e);
      }

      protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) {
        ControlPaint.DrawMenuGlyph(e.Graphics, e.ImageRectangle,
          MenuGlyph.Checkmark, e.Item.Enabled ? Accent : MutedText, Color.Transparent);
      }
    }
  }
}
