[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Register', 'Unregister')]
    [string] $Action
)

$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
try {
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Run this script from an elevated PowerShell session.'
    }
}
finally {
    $identity.Dispose()
}

$namespace = 'root/OpenHardwareMonitor'
$providerName = 'OpenHardwareMonitorNet10'
$providerClsid = '{54D8502C-527D-43F7-A506-A9DA075E229C}'

function Get-MonitorClass([string] $Name) {
    try {
        Get-CimClass -Namespace $namespace -ClassName $Name
    }
    catch [Microsoft.Management.Infrastructure.CimException] {
        if ($_.Exception.NativeErrorCode -notin 'NotFound', 'InvalidClass') { throw }
    }
}

$mutex = [Threading.Mutex]::new($false, 'Global\OpenHardwareMonitor.WmiRegistration')
$locked = $false
try {
    try {
        $locked = $mutex.WaitOne([TimeSpan]::FromSeconds(15))
    }
    catch [Threading.AbandonedMutexException] {
        # A previous operation stopped early. Inspect the repository again below.
        $locked = $true
    }
    if (!$locked) { throw 'Another Open Hardware Monitor WMI registration operation is running.' }
    if (Get-Process -Name OpenHardwareMonitor -ErrorAction SilentlyContinue) {
        throw 'Close Open Hardware Monitor before changing its WMI registration.'
    }

    $registeredNamespace = Get-CimInstance -Namespace root -ClassName __Namespace `
        -Filter "Name='OpenHardwareMonitor'"
    if (!$registeredNamespace) {
        if ($Action -eq 'Unregister') { return }
        New-CimInstance -Namespace root -ClassName __Namespace `
            -Property @{ Name = 'OpenHardwareMonitor' } | Out-Null
    }

    $providers = @(Get-CimInstance -Namespace $namespace -ClassName __Win32Provider)
    $ours = $providers | Where-Object Name -eq $providerName
    if ($ours -and ($ours.CimClass.CimClassName -ne '__Win32Provider' -or $ours.CLSID -ne $providerClsid)) {
        throw "The provider name '$providerName' is already in use."
    }

    $definitions = @('Hardware', 'Sensor' | ForEach-Object { Get-MonitorClass $_ })
    if ($Action -eq 'Register') {
        $legacy = @($providers | Where-Object {
            $_.CimClass.CimClassName -eq 'WMINET_ManagedAssemblyProvider' -and
            $_.CLSID -eq $providerClsid -and $_.Name -match '^OpenHardwareMonitor_SN__Version_[0-9.]+$'
        } | Select-Object -ExpandProperty Name)

        foreach ($definition in $definitions) {
            $owner = $definition.CimClassQualifiers['provider'].Value
            if ($owner -ne $providerName -and $owner -notin $legacy) {
                throw "The class '$($definition.CimClassName)' belongs to another WMI provider."
            }
        }

        # Rebind the existing classes in place. Keep legacy registration records
        # and namespace permissions; the legacy installer still owns its records.
        & "$env:SystemRoot\System32\wbem\mofcomp.exe" -class:safeupdate `
            (Join-Path $PSScriptRoot 'OpenHardwareMonitor.mof')
        if ($LASTEXITCODE -ne 0) { throw "mofcomp failed (exit code $LASTEXITCODE)." }

        Write-Output "Registered $providerName in $namespace."
    }
    else {
        foreach ($definition in $definitions) {
            if ($definition.CimClassQualifiers['provider'].Value -eq $providerName) {
                $class = [System.Management.ManagementClass]::new(
                    "$($namespace.Replace('/', '\')):$($definition.CimClassName)")
                try { $class.Delete() }
                finally { $class.Dispose() }
            }
        }

        if ($ours) {
            Get-CimInstance -Namespace $namespace -ClassName __InstanceProviderRegistration |
                Where-Object { $_.Provider.Name -eq $providerName } |
                Remove-CimInstance
            $ours | Remove-CimInstance
        }

        Write-Output "Removed $providerName from $namespace."
    }
}
finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
