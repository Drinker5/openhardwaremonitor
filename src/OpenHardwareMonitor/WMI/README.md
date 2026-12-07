# WMI setup and client compatibility

The .NET 10 monitor publishes live, read-only `Hardware` and `Sensor` instances
in `root/OpenHardwareMonitor`. Windows needs the WMI schema installed once per
machine. Building or publishing the monitor does not install it.

## Register or remove WMI

Close Open Hardware Monitor. From an elevated PowerShell prompt in the
application directory (including the Portable publish directory), run:

```powershell
.\WMI\Manage-Wmi.ps1 -Action Register
```

Registration is repeatable. It rebinds the two classes from the known legacy
provider in place, keeping the namespace, its permissions, and the old
provider's registration records. Remove any legacy installation that uses its
own WMI uninstaller before registering the new provider. If you run the legacy
installer or uninstaller later, run `Register` again before restarting .NET 10.

Start the monitor as administrator if Windows denies provider registration for
your account. A local WMI client does not need elevation if it has normal read
access to the namespace. If WMI is unavailable, the monitor still runs and
**Help → WMI Status** shows the reason.

To remove the .NET 10 registration, close the monitor and run:

```powershell
.\WMI\Manage-Wmi.ps1 -Action Unregister
```

This removes the .NET 10 provider and its classes, leaving the namespace and
other registrations in place. To return to the legacy monitor, reapply its
original WMI registration before launching it.
If Windows rebuilds its WMI repository, run `Register` again.

## Query the running monitor

```powershell
$namespace = 'root/OpenHardwareMonitor'
Get-CimInstance -Namespace $namespace -ClassName Hardware
Get-CimInstance -Namespace $namespace -ClassName Sensor

$sensor = Get-CimInstance -Namespace $namespace -ClassName Sensor -Filter "Identifier='/ram/load/0'"
# Re-read the same instance by its two WMI keys.
Get-CimInstance -InputObject $sensor | Select-Object Identifier, InstanceId, ProcessId, Value, Min, Max
```

The sample filter requires the RAM sensor group to be enabled. Values refresh
with the monitor's polling cycle. Disabling a device group removes its hardware
and sensors on the next snapshot. After the last monitor process exits, both
classes return zero instances.

## Baseline captured from the legacy 0.9.6.0 build

Both classes were dynamic with no superclass. `InstanceId` and `ProcessId`
were the two string keys emitted by `System.Management.Instrumentation`;
`InstanceId` was a decimal string and `ProcessId` was a per-process GUID string.
Instance paths expire on restart: find a sensor by `Identifier` and obtain
its current keys before addressing it by path.

| Class | CIM type | Properties |
| --- | --- | --- |
| `Hardware` | `string` (key) | `InstanceId`, `ProcessId` |
| `Hardware` | `string` | `HardwareType`, `Identifier`, `Name`, `Parent` |
| `Sensor` | `string` (key) | `InstanceId`, `ProcessId` |
| `Sensor` | `string` | `Identifier`, `Name`, `Parent`, `SensorType` |
| `Sensor` | `sint32` | `Index` |
| `Sensor` | `real32` | `Value`, `Min`, `Max` |

Example legacy rows (keys and readings are specific to this run):

```text
Hardware: Identifier=/ram, HardwareType=RAM, Name=Generic Memory, Parent=""
Sensor:   Identifier=/ram/load/0, Index=0, SensorType=Load, Parent=/ram
          Value=45.99707, Min=45.61948, Max=45.99707

\\DESKTOP-GEUQ170\root\OpenHardwareMonitor:Hardware.InstanceId="3863",ProcessId="1935b452-60f7-4972-95af-39da65828e2e"
\\DESKTOP-GEUQ170\root\OpenHardwareMonitor:Sensor.InstanceId="3860",ProcessId="1935b452-60f7-4972-95af-39da65828e2e"
```
