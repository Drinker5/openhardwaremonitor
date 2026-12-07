using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using OpenHardwareMonitor.Hardware;

namespace OpenHardwareMonitor.WMI.Decoupled {
  internal sealed class WmiProvider : IDisposable {
    private const string Scope = @"root\OpenHardwareMonitor";
    private const string Registration = "OpenHardwareMonitorNet10";

    private static Exception securityError;

    private readonly IComputer computer;
    private readonly InstanceProvider provider = new(Guid.NewGuid().ToString());
    private Dictionary<object, WmiInstance> active = new(ReferenceEqualityComparer.Instance);
    private long nextInstanceId;
    private IWbemDecoupledRegistrar registrar;

    internal string Status { get; private set; }

    internal static void InitializeComSecurity() {
      try {
        WbemSecurity.Initialize();
      } catch (Exception ex) when (ex is COMException or Win32Exception or UnauthorizedAccessException) {
        securityError = ex;
      }
    }

    internal WmiProvider(IComputer computer) {
      this.computer = computer;

      try {
        if (securityError != null)
          throw new InvalidOperationException("Could not initialize COM security.", securityError);

        foreach (string className in new[] { "Hardware", "Sensor" }) {
          using ManagementClass definition = new(Scope + ":" + className);
          definition.Get();
          if (!Equals(definition.Qualifiers["Provider"].Value, Registration))
            throw new InvalidOperationException($"The {className} class uses a different WMI provider.");
        }

        Type type = Type.GetTypeFromCLSID(new Guid("4cfc7932-0f9d-4bef-9c32-8ea2a6b56fcb"), true);
        IWbemDecoupledRegistrar registration = (IWbemDecoupledRegistrar)Activator.CreateInstance(type);
        try {
          Marshal.ThrowExceptionForHR(registration.Register(0, IntPtr.Zero, null, null,
            Scope, Registration, provider));
          registrar = registration;
        } finally {
          if (registrar == null)
            Marshal.ReleaseComObject(registration);
        }

        Status = $"Publishing Hardware and Sensor in {Scope}.";
      } catch (Exception ex) when (ex is COMException or ManagementException or InvalidOperationException or UnauthorizedAccessException) {
        Exception cause = ex.InnerException ?? ex;
        uint errorCode = cause is ManagementException management
          ? (uint)management.ErrorCode : (uint)cause.HResult;
        bool accessDenied = errorCode is 0x80041003 or 0x80070005;
        string reason = errorCode switch {
          0x80041003 or 0x80070005 => "Windows denied access to the WMI provider",
          0x8004100e or 0x80041010 or 0x80041002 => "The WMI namespace or classes are not registered",
          _ => ex.Message
        };
        string hint = accessDenied
          ? "Start OpenHardwareMonitor.exe as administrator to publish readings to WMI."
          : "Check the WMI registration (WMI\\Manage-Wmi.ps1 -Action Register), then restart Open Hardware Monitor.";
        Status = $"WMI unavailable: {reason} (0x{errorCode:X8}).\n\n{hint}";
        Trace.TraceWarning("{0}", Status);
      }
    }

    internal void Update() {
      if (registrar == null)
        return;

      Dictionary<object, WmiInstance> current = new(active.Count, ReferenceEqualityComparer.Instance);
      List<WmiInstance> hardware = new();
      List<WmiInstance> sensors = new();

      foreach (IHardware device in computer.Hardware)
        CaptureHardware(device, current, hardware, sensors);

      provider.Publish(new WmiSnapshot(hardware.ToArray(), sensors.ToArray()));
      active = current;
    }

    private void CaptureHardware(IHardware device, Dictionary<object, WmiInstance> current,
      List<WmiInstance> hardware, List<WmiInstance> sensors) {
      active.TryGetValue(device, out WmiInstance previousDevice);
      string identifier = device.Identifier.ToString();
      WmiInstance hardwareInstance = new(previousDevice?.InstanceId ?? AllocateInstanceId(),
        identifier, device.Name, device.Parent?.Identifier.ToString() ?? "", device.HardwareType.ToString());
      current.Add(device, hardwareInstance);
      hardware.Add(hardwareInstance);

      foreach (ISensor sensor in device.Sensors) {
        active.TryGetValue(sensor, out WmiInstance previousSensor);
        SensorReading reading = new(sensor.Index, sensor.Value ?? 0,
          sensor.Min ?? previousSensor?.Reading?.Min ?? 0,
          sensor.Max ?? previousSensor?.Reading?.Max ?? 0);
        WmiInstance sensorInstance = new(previousSensor?.InstanceId ?? AllocateInstanceId(),
          sensor.Identifier.ToString(), sensor.Name, identifier, sensor.SensorType.ToString(), reading);
        current.Add(sensor, sensorInstance);
        sensors.Add(sensorInstance);
      }

      foreach (IHardware child in device.SubHardware)
        CaptureHardware(child, current, hardware, sensors);
    }

    private string AllocateInstanceId() => (++nextInstanceId).ToString(CultureInfo.InvariantCulture);

    public void Dispose() {
      if (registrar == null)
        return;

      provider.Publish(WmiSnapshot.Empty);
      active.Clear();

      try {
        int result = registrar.UnRegister();
        if (result < 0)
          Trace.TraceWarning("Could not unregister the live WMI provider (0x{0:X8}).", result);
      } finally {
        Marshal.ReleaseComObject(registrar);
        registrar = null;
      }
    }
  }
}
