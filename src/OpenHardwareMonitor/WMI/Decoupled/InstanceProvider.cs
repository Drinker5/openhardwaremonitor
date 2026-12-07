using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace OpenHardwareMonitor.WMI.Decoupled {
  internal readonly record struct SensorReading(int Index, float Value, float Min, float Max);

  internal sealed record WmiInstance(string InstanceId, string Identifier,
    string Name, string Parent, string Type, SensorReading? Reading = null);

  internal sealed record WmiSnapshot(WmiInstance[] Hardware, WmiInstance[] Sensors) {
    internal static readonly WmiSnapshot Empty = new([], []);

    internal WmiInstance[] GetInstances(string className) {
      if (string.Equals(className, "Hardware", StringComparison.OrdinalIgnoreCase))
        return Hardware;
      if (string.Equals(className, "Sensor", StringComparison.OrdinalIgnoreCase))
        return Sensors;
      return null;
    }
  }

  internal sealed class InstanceProvider(string processId) : IWbemProviderInit, IWbemServices {
    private const int NotFound = unchecked((int)0x80041002);
    private const int ProviderFailure = unchecked((int)0x80041004);
    private const int NotSupported = unchecked((int)0x8004100c);
    private const int InvalidClass = unchecked((int)0x80041010);
    private const int InvalidObjectPath = unchecked((int)0x8004103a);
    private const uint AcceptRelativeOrAbsolutePath = 4;
    private const int BatchSize = 32;

    private sealed record ClassDefinitions(IWbemClassObject Hardware, IWbemClassObject Sensor) {
      internal IWbemClassObject Get(string className) {
        return string.Equals(className, "Hardware", StringComparison.OrdinalIgnoreCase) ? Hardware : Sensor;
      }
    }

    private ClassDefinitions definitions;
    private WmiSnapshot snapshot = WmiSnapshot.Empty;

    internal void Publish(WmiSnapshot value) => Volatile.Write(ref snapshot, value);

    int IWbemProviderInit.Initialize(string user, int flags, string scope, string locale,
      IWbemServices namespaceServices, IntPtr context, IWbemProviderInitSink sink) {
      try {
        // Fetch the class templates while initializing, with WMI's context.
        // Instance requests then need no nested call back into the repository.
        int status = namespaceServices.GetObject("Hardware", 0, context, out IWbemClassObject hardware, IntPtr.Zero);
        if (status >= 0) {
          status = namespaceServices.GetObject("Sensor", 0, context, out IWbemClassObject sensor, IntPtr.Zero);
          if (status >= 0)
            Volatile.Write(ref definitions, new ClassDefinitions(hardware, sensor));
        }

        return sink.SetStatus(status, 0);
      } finally {
        Marshal.ReleaseComObject(sink);
        Marshal.ReleaseComObject(namespaceServices);
      }
    }

    int IWbemServices.CreateInstanceEnumAsync(string className, int flags, IntPtr context, IWbemObjectSink sink) {
      return Complete(sink, () => {
        WmiInstance[] instances = Volatile.Read(ref snapshot).GetInstances(className);
        return instances == null ? InvalidClass : Indicate(className, instances, sink);
      });
    }

    int IWbemServices.GetObjectAsync(string path, int flags, IntPtr context, IWbemObjectSink sink) {
      return Complete(sink, () => {
        if (!TryReadPath(path, out string className, out string instanceKey, out string processKey))
          return InvalidObjectPath;

        WmiInstance[] instances = Volatile.Read(ref snapshot).GetInstances(className);
        if (instances == null)
          return InvalidClass;
        if (!string.Equals(processId, processKey, StringComparison.OrdinalIgnoreCase))
          return NotFound;

        WmiInstance instance = Array.Find(instances, item => item.InstanceId == instanceKey);
        return instance == null ? NotFound : Indicate(className, [instance], sink);
      });
    }

    private static int Complete(IWbemObjectSink sink, Func<int> respond) {
      int status;
      try {
        status = respond();
      } catch (COMException ex) {
        status = ex.ErrorCode;
      } catch (Exception ex) {
        Trace.TraceError("WMI instance provider: {0}", ex);
        status = ProviderFailure;
      }

      try {
        int result = sink.SetStatus(0, status, null, null);
        return status < 0 ? status : result;
      } finally {
        // Do not leave WMI waiting for the response sink to be collected.
        Marshal.ReleaseComObject(sink);
      }
    }

    private int Indicate(string className, WmiInstance[] instances, IWbemObjectSink sink) {
      if (instances.Length == 0)
        return 0;

      IWbemClassObject definition = Volatile.Read(ref definitions)?.Get(className);
      if (definition == null)
        return ProviderFailure;

      for (int offset = 0; offset < instances.Length; offset += BatchSize) {
        IWbemClassObject[] batch = new IWbemClassObject[Math.Min(BatchSize, instances.Length - offset)];
        try {
          for (int i = 0; i < batch.Length; i++) {
            Marshal.ThrowExceptionForHR(definition.SpawnInstance(0, out batch[i]));
            WriteInstance(batch[i], instances[offset + i]);
          }

          int result = sink.Indicate(batch.Length, batch);
          if (result < 0)
            return result;
        } finally {
          foreach (IWbemClassObject instance in batch) {
            if (instance != null)
              Marshal.ReleaseComObject(instance);
          }
        }
      }

      return 0;
    }

    private void WriteInstance(IWbemClassObject item, WmiInstance instance) {
      Put(item, "InstanceId", instance.InstanceId);
      Put(item, "ProcessId", processId);
      Put(item, "Identifier", instance.Identifier);
      Put(item, "Name", instance.Name);
      Put(item, "Parent", instance.Parent);

      if (instance.Reading is SensorReading sensor) {
        Put(item, "SensorType", instance.Type);
        Put(item, "Index", sensor.Index);
        Put(item, "Value", sensor.Value);
        Put(item, "Min", sensor.Min);
        Put(item, "Max", sensor.Max);
      } else {
        Put(item, "HardwareType", instance.Type);
      }
    }

    private static void Put(IWbemClassObject instance, string name, object value) {
      Marshal.ThrowExceptionForHR(instance.Put(name, 0, ref value, 0));
    }

    private static bool TryReadPath(string path, out string className, out string instanceId, out string processId) {
      className = instanceId = processId = null;
      Type parserType = Type.GetTypeFromCLSID(new Guid("cf4cc405-e2c5-4ddd-b3ce-5e7582d8c9fa"), true);
      IWbemPath parser = (IWbemPath)Activator.CreateInstance(parserType);
      try {
        StringBuilder name = new(32);
        uint length = (uint)name.Capacity;
        if (parser.SetText(AcceptRelativeOrAbsolutePath, path) < 0 ||
          parser.GetClassName(ref length, name) < 0 ||
          parser.GetKeyList(out IWbemPathKeyList keys) < 0) {
          return false;
        }

        className = name.ToString();
        try {
          if (keys.GetCount(out uint count) < 0 || count != 2)
            return false;
          for (uint i = 0; i < count; i++) {
            name.Clear();
            length = (uint)name.Capacity;
            if (keys.GetKey2(i, 0, ref length, name, out object value, out _) < 0 ||
              value is not string key) {
              return false;
            }

            string keyName = name.ToString();
            if (string.Equals(keyName, "InstanceId", StringComparison.OrdinalIgnoreCase))
              instanceId = key;
            else if (string.Equals(keyName, "ProcessId", StringComparison.OrdinalIgnoreCase))
              processId = key;
          }

          return instanceId != null && processId != null;
        } finally {
          Marshal.ReleaseComObject(keys);
        }
      } finally {
        Marshal.ReleaseComObject(parser);
      }
    }

    // WMI uses the async enumeration and get slots for this read-only provider.
    int IWbemServices.OpenNamespace(IntPtr name, int flags, IntPtr context, IntPtr scope, IntPtr result) => NotSupported;
    int IWbemServices.CancelAsyncCall(IntPtr sink) => NotSupported;
    int IWbemServices.QueryObjectSink(int flags, IntPtr sink) => NotSupported;
    int IWbemServices.GetObject(string path, int flags, IntPtr context, out IWbemClassObject instance, IntPtr result) {
      instance = null;
      return NotSupported;
    }
    int IWbemServices.PutClass(IntPtr instance, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.PutClassAsync(IntPtr instance, int flags, IntPtr context, IntPtr sink) => NotSupported;
    int IWbemServices.DeleteClass(IntPtr name, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.DeleteClassAsync(IntPtr name, int flags, IntPtr context, IntPtr sink) => NotSupported;
    int IWbemServices.CreateClassEnum(IntPtr name, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.CreateClassEnumAsync(IntPtr name, int flags, IntPtr context, IntPtr sink) => NotSupported;
    int IWbemServices.PutInstance(IntPtr instance, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.PutInstanceAsync(IntPtr instance, int flags, IntPtr context, IntPtr sink) => NotSupported;
    int IWbemServices.DeleteInstance(IntPtr path, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.DeleteInstanceAsync(IntPtr path, int flags, IntPtr context, IntPtr sink) => NotSupported;
    int IWbemServices.CreateInstanceEnum(IntPtr name, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.ExecQuery(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.ExecQueryAsync(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr sink) => NotSupported;
    int IWbemServices.ExecNotificationQuery(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr result) => NotSupported;
    int IWbemServices.ExecNotificationQueryAsync(IntPtr language, IntPtr query, int flags, IntPtr context, IntPtr sink) => NotSupported;
    int IWbemServices.ExecMethod(IntPtr path, IntPtr method, int flags, IntPtr context, IntPtr input, IntPtr output, IntPtr result) => NotSupported;
    int IWbemServices.ExecMethodAsync(IntPtr path, IntPtr method, int flags, IntPtr context, IntPtr input, IntPtr sink) => NotSupported;
  }
}
