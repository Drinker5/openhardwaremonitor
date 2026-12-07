/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
  Copyright (C) 2009-2010 Michael Möller <mmoeller@openhardwaremonitor.org>
	
*/

using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace OpenHardwareMonitor.GUI {
  public partial class AboutBox : Form {
    public AboutBox() {
      InitializeComponent();
      Font = SystemFonts.MessageBoxFont;
      versionLabel.Text = "Version " + Application.ProductVersion;
    }

    private void projectLinkLabel_LinkClicked(object sender,
      LinkLabelLinkClickedEventArgs e) {
      try {
        Process.Start(new ProcessStartInfo(
          "https://github.com/Drinker5/openhardwaremonitor") {
          UseShellExecute = true
        });
      } catch { }
    }

  }
}
