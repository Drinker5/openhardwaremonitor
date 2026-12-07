using System;
using System.Runtime.InteropServices;
using System.Text;

namespace OpenHardwareMonitor.WMI.Decoupled {
  // The slot order and parameter types follow WbemCli.h, WbemProv.h and WmiUtils.h.
  // Unused pointer parameters are represented as IntPtr.
  [ComImport, Guid("1005cbcf-e64f-4646-bcd3-3a089d8a84b4")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemDecoupledRegistrar {
    [PreserveSig]
    int Register(int flags, IntPtr context,
      [MarshalAs(UnmanagedType.LPWStr)] string user,
      [MarshalAs(UnmanagedType.LPWStr)] string locale,
      [MarshalAs(UnmanagedType.LPWStr)] string scope,
      [MarshalAs(UnmanagedType.LPWStr)] string registration,
      [MarshalAs(UnmanagedType.IUnknown)] object provider);

    [PreserveSig]
    int UnRegister();
  }

  [ComImport, Guid("1be41571-91dd-11d1-aeb2-00c04fb68820")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemProviderInitSink {
    [PreserveSig]
    int SetStatus(int status, int flags);
  }

  [ComImport, Guid("1be41572-91dd-11d1-aeb2-00c04fb68820")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemProviderInit {
    [PreserveSig]
    int Initialize([MarshalAs(UnmanagedType.LPWStr)] string user, int flags,
      [MarshalAs(UnmanagedType.LPWStr)] string scope,
      [MarshalAs(UnmanagedType.LPWStr)] string locale, IWbemServices services,
      IntPtr context, IWbemProviderInitSink sink);
  }

  [ComImport, Guid("7c857801-7381-11cf-884d-00aa004b2e24")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemObjectSink {
    [PreserveSig]
    int Indicate(int count,
      [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] IWbemClassObject[] instances);

    [PreserveSig]
    int SetStatus(int flags, int status,
      [MarshalAs(UnmanagedType.BStr)] string message, IWbemClassObject detail);
  }

  [ComImport, Guid("9556dc99-828c-11cf-a37e-00aa003240c7")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemServices {
    [PreserveSig] int OpenNamespace(IntPtr name, int flags, IntPtr context, IntPtr scope, IntPtr result);
    [PreserveSig] int CancelAsyncCall(IntPtr sink);
    [PreserveSig] int QueryObjectSink(int flags, IntPtr sink);
    [PreserveSig] int GetObject([MarshalAs(UnmanagedType.BStr)] string path, int flags,
      IntPtr context, out IWbemClassObject instance, IntPtr result);
    [PreserveSig] int GetObjectAsync([MarshalAs(UnmanagedType.BStr)] string path, int flags,
      IntPtr context, IWbemObjectSink sink);
    [PreserveSig] int PutClass(IntPtr instance, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int PutClassAsync(IntPtr instance, int flags, IntPtr context, IntPtr sink);
    [PreserveSig] int DeleteClass(IntPtr name, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int DeleteClassAsync(IntPtr name, int flags, IntPtr context, IntPtr sink);
    [PreserveSig] int CreateClassEnum(IntPtr name, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int CreateClassEnumAsync(IntPtr name, int flags, IntPtr context, IntPtr sink);
    [PreserveSig] int PutInstance(IntPtr instance, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int PutInstanceAsync(IntPtr instance, int flags, IntPtr context, IntPtr sink);
    [PreserveSig] int DeleteInstance(IntPtr path, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int DeleteInstanceAsync(IntPtr path, int flags, IntPtr context, IntPtr sink);
    [PreserveSig] int CreateInstanceEnum(IntPtr name, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int CreateInstanceEnumAsync([MarshalAs(UnmanagedType.BStr)] string className,
      int flags, IntPtr context, IWbemObjectSink sink);
    [PreserveSig] int ExecQuery(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int ExecQueryAsync(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr sink);
    [PreserveSig] int ExecNotificationQuery(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr result);
    [PreserveSig] int ExecNotificationQueryAsync(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr sink);
    [PreserveSig] int ExecMethod(IntPtr path, IntPtr method, int flags, IntPtr context, IntPtr input, IntPtr output, IntPtr result);
    [PreserveSig] int ExecMethodAsync(IntPtr path, IntPtr method, int flags, IntPtr context, IntPtr input, IntPtr sink);
  }

  [ComImport, Guid("dc12a681-737f-11cf-884d-00aa004b2e24")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemClassObject {
    void _VtblGap1_2();
    [PreserveSig]
    int Put([MarshalAs(UnmanagedType.LPWStr)] string name, int flags,
      [In, MarshalAs(UnmanagedType.Struct)] ref object value, int type);
    void _VtblGap2_9();
    [PreserveSig]
    int SpawnInstance(int flags, out IWbemClassObject instance);
  }

  [ComImport, Guid("3bc15af2-736c-477e-9e51-238af8667dcc")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemPath {
    [PreserveSig]
    int SetText(uint mode, [MarshalAs(UnmanagedType.LPWStr)] string path);
    void _VtblGap1_17();
    [PreserveSig]
    int GetClassName(ref uint length, [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name);
    [PreserveSig]
    int GetKeyList(out IWbemPathKeyList keys);
  }

  [ComImport, Guid("9ae62877-7544-4bb0-aa26-a13824659ed6")]
  [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  internal interface IWbemPathKeyList {
    [PreserveSig]
    int GetCount(out uint count);
    void _VtblGap1_3();
    [PreserveSig]
    int GetKey2(uint index, uint flags, ref uint length,
      [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name,
      [MarshalAs(UnmanagedType.Struct)] out object value, out uint type);
  }
}
