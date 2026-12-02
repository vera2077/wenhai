param(
  [string]$MsixDir,
  [string]$LogDir
)

$ErrorActionPreference = 'Stop'
$logPath = Join-Path $LogDir 'runtime-install.log'

function Write-RuntimeLog([string]$Message) {
    $line = (Get-Date -Format 'yyyy-MM-dd HH:mm:ss') + ' ' + $Message
    Add-Content -LiteralPath $logPath -Value $line -Encoding UTF8
}

Write-RuntimeLog 'Windows App SDK runtime check started.'

$framework = $null
try {
    $framework = Get-AppxPackage -Name 'Microsoft.WindowsAppRuntime.1.8' -ErrorAction Stop |
        Where-Object { $_.Architecture -eq 'X64' } |
        Select-Object -First 1
} catch {
    Write-RuntimeLog ('Get-AppxPackage failed: ' + $_.Exception.Message)
}

if ($null -ne $framework) {
    Write-RuntimeLog ('Runtime already installed: ' + $framework.PackageFullName)
    Write-RuntimeLog 'Windows App SDK runtime check finished (no action needed).'
    exit 0
}

Write-RuntimeLog 'Windows App SDK 1.8 x64 framework not found; installing bundled runtime packages.'

$packages = @(
    'Microsoft.WindowsAppRuntime.1.8.msix',
    'Microsoft.WindowsAppRuntime.Main.1.8.msix',
    'Microsoft.WindowsAppRuntime.Singleton.1.8.msix',
    'Microsoft.WindowsAppRuntime.DDLM.1.8.msix'
)

foreach ($package in $packages) {
    $path = Join-Path $MsixDir $package
    if (-not (Test-Path -LiteralPath $path)) {
        Write-RuntimeLog ('MISSING: ' + $path)
        throw ('Bundled runtime package not found: ' + $package)
    }
    try {
        Add-AppxPackage -Path $path -ForceApplicationShutdown -ErrorAction Stop
        Write-RuntimeLog ('Installed: ' + $package)
    } catch {
        Write-RuntimeLog ('FAILED: ' + $package + ' -- ' + $_.Exception.Message)
        throw
    }
}

Write-RuntimeLog 'Windows App SDK runtime check finished (install completed).'
