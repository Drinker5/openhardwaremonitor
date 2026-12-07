using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace OpenHardwareMonitor.WMI.Decoupled {
  internal static class WbemSecurity {
    private const ushort DaclPresent = 4;
    private const int Impersonate = 3;
    private const int DynamicCloaking = 0x40;

    internal static void Initialize() {
      // WMI calls back locally as SYSTEM. Retain local COM access for the app's
      // own user (e.g. for WinForms/OLE). Do not grant remote or anonymous access.
      using WindowsIdentity identity = WindowsIdentity.GetCurrent();
      string sddl = $"O:SYG:SYD:(A;;0x3;;;SY)(A;;0x3;;;{identity.User.Value})";
      if (!ConvertStringSecurityDescriptorToSecurityDescriptor(sddl, 1,
        out IntPtr relativeDescriptor, IntPtr.Zero)) {
        throw new Win32Exception();
      }

      try {
        SecurityDescriptor descriptor = new() { Revision = 1, Control = DaclPresent };
        // CoInitializeSecurity requires an absolute SECURITY_DESCRIPTOR.
        if (!GetSecurityDescriptorOwner(relativeDescriptor, out descriptor.Owner, out _) ||
          !GetSecurityDescriptorGroup(relativeDescriptor, out descriptor.Group, out _) ||
          !GetSecurityDescriptorDacl(relativeDescriptor, out _, out descriptor.Dacl, out _)) {
          throw new Win32Exception();
        }

        Marshal.ThrowExceptionForHR(CoInitializeSecurity(ref descriptor, -1,
          IntPtr.Zero, IntPtr.Zero, 0, Impersonate, IntPtr.Zero, DynamicCloaking,
          IntPtr.Zero));
      } finally {
        LocalFree(relativeDescriptor);
      }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityDescriptor {
      internal byte Revision;
      internal byte Reserved;
      internal ushort Control;
      internal IntPtr Owner, Group, Sacl, Dacl;
    }

    [DllImport("ole32.dll", ExactSpelling = true)]
    private static extern int CoInitializeSecurity(ref SecurityDescriptor security,
      int count, IntPtr services, IntPtr reserved, int authenticationLevel,
      int impersonationLevel, IntPtr authenticationList, int capabilities, IntPtr reserved2);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptor(
      string descriptor, uint revision, out IntPtr result, IntPtr size);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSecurityDescriptorOwner(IntPtr descriptor, out IntPtr owner, out int defaulted);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSecurityDescriptorGroup(IntPtr descriptor, out IntPtr group, out int defaulted);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSecurityDescriptorDacl(IntPtr descriptor, out int present, out IntPtr dacl, out int defaulted);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern IntPtr LocalFree(IntPtr handle);
  }
}
