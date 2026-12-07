<#
.SYNOPSIS
    Installs the CS203XL RFID Reader UWP app (.msixbundle) on a Windows 10/11 PC.

.DESCRIPTION
    The .msixbundle produced by this project is NOT dependency-complete on a PC that
    does not have Visual Studio installed. The package declares PackageDependency on
    framework packages that Visual Studio pre-installs on the build machine:

        Microsoft.NET.Native.Framework.2.2       (Release / .NET Native AOT build)
        Microsoft.NET.Native.Runtime.2.2        (Release / .NET Native AOT build)
        Microsoft.NET.CoreRuntime.2.2           (Debug build)
        Microsoft.NET.CoreFramework.Debug.2.2   (Debug build)
        Microsoft.VCLibs.140.00 / .Debug
        Microsoft.UI.Xaml.2.4

    On a developer PC those are already registered, so double-clicking the bundle
    works. On a clean PC the OS tries to fetch them from the Microsoft Store and the
    install fails with:

        "App installer failed to install package dependencies"

    This script installs the framework packages from the "Dependencies" folder that
    Visual Studio generates next to the bundle (they are Microsoft-signed), then
    installs the bundle itself. Neither Visual Studio nor the Microsoft Store is
    required on the target PC.

    Sideloading also needs the app certificate to be trusted. The script imports the
    .cer next to the bundle into the CurrentUser\TrustedPeople store, and checks
    whether sideloading is permitted.

.PARAMETER BundlePath
    Path to the .msixbundle to install. Auto-detected when omitted.

.PARAMETER DependenciesPath
    Folder holding the framework .appx files. Auto-detected (sibling "Dependencies"
    folder of the bundle) when omitted.

.PARAMETER Stage
    Copy the bundle, its certificate, the Dependencies folder and this script into
    ..\..\..\WindowsInstaller\<bundle name>\ so the complete deployment can be copied
    to the target PC as one folder.

.PARAMETER SkipCertificate
    Do not import the signing certificate into TrustedPeople.

.EXAMPLE
    .\Install-CS203XLReaderApp.ps1 -Stage
    Copy WindowsInstaller\<name>\ to the target PC, then on that PC run:
    .\Install-CS203XLReaderApp.ps1

.EXAMPLE
    .\Install-CS203XLReaderApp.ps1 -BundlePath .\BLE.Client.UWP_2.0.0.0_x64.msixbundle
#>
[CmdletBinding()]
param(
    [string] $BundlePath,
    [string] $DependenciesPath,
    [string] $InstallRoot,
    [switch] $Stage,
    [switch] $SkipCertificate
)

$ErrorActionPreference = 'Stop'

$scriptDir  = Split-Path -Parent $MyInvocation.MyCommand.Definition
$projectDir = $scriptDir
$repoRoot   = Split-Path -Parent (Split-Path -Parent $scriptDir)

function Write-Step { param([string] $Message) Write-Host "==> $Message" -ForegroundColor Cyan }
function Write-Ok   { param([string] $Message) Write-Host "    OK  $Message" -ForegroundColor Green }
function Write-Warn { param([string] $Message) Write-Host "    !!  $Message" -ForegroundColor Yellow }
function Write-Fail { param([string] $Message) Write-Host "    XX  $Message" -ForegroundColor Red }

# The .appx file name does not match the package identity
# (Microsoft.VCLibs.x64.14.00.appx -> Microsoft.VCLibs.140.00), so read it
# from the manifest instead of guessing.
function Get-AppxIdentityName {
    param([string] $AppxPath)

    Add-Type -AssemblyName System.IO.Compression.FileSystem | Out-Null
    $zip = [System.IO.Compression.ZipFile]::OpenRead($AppxPath)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -eq 'AppxManifest.xml' } | Select-Object -First 1
        if (-not $entry) { return $null }
        $reader = New-Object System.IO.StreamReader($entry.Open())
        try { [xml] $manifest = $reader.ReadToEnd() } finally { $reader.Dispose() }
        return $manifest.Package.Identity.Name
    } finally {
        $zip.Dispose()
    }
}

# --- Locate the bundle ------------------------------------------------------
function Find-Bundle {
    # The script's own folder first: when the staged deployment folder is
    # copied to a target PC, the bundle sits next to this script.
    $roots = @(
        $scriptDir,
        (Join-Path $projectDir 'AppPackages'),
        (Join-Path $repoRoot  'WindowsInstaller')
    )

    $candidates = foreach ($root in $roots) {
        if (Test-Path $root) {
            Get-ChildItem -Path $root -Recurse -Filter '*.msixbundle' -File -ErrorAction SilentlyContinue
        }
    }

    if (-not $candidates) { return $null }

    # Prefer a Release bundle over a Debug bundle, then the most recent one.
    return ($candidates |
        Sort-Object -Property @{ Expression = { $_.Name -match 'Debug' } }, @{ Expression = { $_.LastWriteTimeUtc }; Descending = $true } |
        Select-Object -First 1)
}

if ($BundlePath) {
    if (-not (Test-Path $BundlePath)) { throw "Bundle not found: $BundlePath" }
    $bundle = Get-Item $BundlePath
} else {
    $bundle = Find-Bundle
    if (-not $bundle) {
        throw "No .msixbundle found. Build the UWP project first, or pass -BundlePath."
    }
}

$bundleDir  = $bundle.DirectoryName
$bundleName = $bundle.BaseName
Write-Step "Bundle     : $($bundle.FullName)"

# --- Locate the framework dependencies --------------------------------------
# The Release and Debug bundles declare different framework dependencies, and
# each AppPackages folder only carries the .appx files its own bundle needs.
# Merge every Dependencies folder we can find so no declared dependency is
# missed, and de-duplicate by package identity.
if (-not $DependenciesPath) {
    $DependenciesPath = Join-Path $bundleDir 'Dependencies'
}
if (-not (Test-Path $DependenciesPath)) {
    throw "Dependencies folder not found: $DependenciesPath`n" +
          "Build the UWP project in Visual Studio (or run 'msbuild /t:Build') so the" +
          " Microsoft-signed framework .appx files are generated."
}

# The project ships an x64-only bundle, but pick the right architecture folder.
$arch = 'x64'
if ($bundleName -match '_(arm64|x86|arm)_') { $arch = $Matches[1] }
$archDir = Join-Path $DependenciesPath $arch
if (-not (Test-Path $archDir)) { $archDir = $DependenciesPath }

# Gather .appx files from the bundle's own Dependencies folder first, then from
# any sibling AppPackages/*/Dependencies folder (Release vs Debug differ).
$dependencyRoots = @($archDir)
$appPackagesRoot = Join-Path $projectDir 'AppPackages'
if (Test-Path $appPackagesRoot) {
    Get-ChildItem -Path $appPackagesRoot -Directory -Filter 'Dependencies' -Recurse -ErrorAction SilentlyContinue |
        ForEach-Object {
            $candidate = Join-Path $_.FullName $arch
            if (-not (Test-Path $candidate)) { $candidate = $_.FullName }
            $dependencyRoots += $candidate
        }
}

$dependencyAppx = @()
$seenIdentity = @{}
foreach ($root in ($dependencyRoots | Select-Object -Unique)) {
    foreach ($file in Get-ChildItem -Path $root -Filter '*.appx' -File -ErrorAction SilentlyContinue) {
        $identityName = Get-AppxIdentityName $file.FullName
        $key = if ($identityName) { $identityName } else { $file.Name }
        if ($seenIdentity.ContainsKey($key)) { continue }
        $seenIdentity[$key] = $true
        $dependencyAppx += [pscustomobject]@{ File = $file; Identity = $identityName }
    }
}
Write-Step "Dependencies: $($dependencyAppx.Count) package(s) found"

# --- Stage a complete, copyable deployment folder ---------------------------
if ($Stage) {
    $stageRoot = if ($InstallRoot) { $InstallRoot } else { Join-Path $repoRoot 'WindowsInstaller' }
    $stageDir  = Join-Path $stageRoot $bundleName

    Write-Step "Staging to  : $stageDir"
    New-Item -ItemType Directory -Path $stageDir -Force | Out-Null

    Copy-Item -Path $bundle.FullName -Destination $stageDir -Force
    Get-ChildItem -Path $bundleDir -Filter '*.cer' -File -ErrorAction SilentlyContinue |
        Copy-Item -Destination $stageDir -Force
    Copy-Item -Path $MyInvocation.MyCommand.Definition -Destination $stageDir -Force
    $cmdWrapper = Join-Path $scriptDir 'Install-CS203XLReaderApp.cmd'
    if (Test-Path $cmdWrapper) {
        Copy-Item -Path $cmdWrapper -Destination $stageDir -Force
    }

    # Collect every framework .appx into one folder, so the staged bundle is
    # installable even when it declares dependencies produced by another build
    # configuration (Release vs Debug).
    $stageDeps = Join-Path $stageDir "Dependencies\$arch"
    New-Item -ItemType Directory -Path $stageDeps -Force | Out-Null
    foreach ($dep in $dependencyAppx) {
        Copy-Item -Path $dep.File.FullName -Destination $stageDeps -Force
    }
    Write-Ok "Staged bundle, certificate, $($dependencyAppx.Count) dependency package(s) and this script."

    Write-Host ""
    Write-Host "Copy the whole folder '$stageDir' to the target PC and run" -ForegroundColor Green
    Write-Host "Install-CS203XLReaderApp.cmd there (double-click, or right-click > Run as administrator)." -ForegroundColor Green
    exit 0
}

# --- Sideloading preconditions ----------------------------------------------
Write-Step "Checking sideloading prerequisites"

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if ($isAdmin) {
    Write-Ok "Running elevated (administrator)."
} else {
    Write-Warn "Not running elevated."
    Write-Warn "Installing framework packages usually requires administrator rights."
    Write-Warn "If an install fails, right-click the script and choose 'Run with PowerShell',"
    Write-Warn "or launch it from an elevated PowerShell window."
}

$sideloadKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock'
$developerMode = $false
if (Test-Path $sideloadKey) {
    $developerMode = ((Get-ItemProperty -Path $sideloadKey -Name 'AllowDevelopmentWithoutDevLicense' -ErrorAction SilentlyContinue).AllowDevelopmentWithoutDevLicense -eq 1)
}
if ($developerMode) {
    Write-Ok "Developer Mode is enabled."
} else {
    Write-Warn "Developer Mode is not enabled for this user."
    Write-Warn "If the install fails, enable it in Settings > System > For developers,"
    Write-Warn "or run: reg add HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock /t REG_DWORD /f /v AllowDevelopmentWithoutDevLicense /d 1"
}

# --- Trust the signing certificate ------------------------------------------
if (-not $SkipCertificate) {
    $cer = Get-ChildItem -Path $bundleDir -Filter '*.cer' -File -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cer) {
        Write-Step "Importing certificate $($cer.Name) into TrustedPeople"

        # MSIX deployment validates the package signature against the
        # LocalMachine\TrustedPeople store, so the certificate must be trusted
        # there. The LocalMachine store needs administrator rights; the
        # CurrentUser store is imported as a fallback for non-elevated runs.
        $stores = @('Cert:\LocalMachine\TrustedPeople', 'Cert:\CurrentUser\TrustedPeople')
        $trusted = $false

        foreach ($store in $stores) {
            try {
                Import-Certificate -FilePath $cer.FullName -CertStoreLocation $store -ErrorAction Stop | Out-Null
                Write-Ok "Trusted in $store"
                $trusted = $true
            } catch {
                Write-Warn "Could not import into ${store}: $($_.Exception.Message)"
            }
        }

        if (-not $trusted) {
            Write-Fail "The signing certificate could not be trusted."
            Write-Fail "Install it manually: certutil -addstore TrustedPeople `"$($cer.FullName)`""
            throw "Certificate import failed."
        }

        if (-not $isAdmin) {
            Write-Warn "Not running elevated, so the certificate may only be trusted for this user."
            Write-Warn "If the install fails with 0x800B0109 (root certificate not trusted),"
            Write-Warn "run Install-CS203XLReaderApp.cmd as administrator."
        }
    } else {
        Write-Warn "No .cer found next to the bundle; skipping certificate import."
    }
}

# --- Install the framework packages -----------------------------------------
Write-Step "Installing framework packages"
foreach ($dep in $dependencyAppx) {
    $identityName = $dep.Identity
    $already = if ($identityName) { Get-AppxPackage -Name $identityName -ErrorAction SilentlyContinue } else { $null }
    if ($already) {
        Write-Ok "$identityName already installed (v$($already[0].Version)); skipping."
        continue
    }
    try {
        Add-AppxPackage -Path $dep.File.FullName -ErrorAction Stop
        Write-Ok "Installed $identityName"
    } catch {
        Write-Fail "Failed to install $identityName : $($_.Exception.Message)"
        throw
    }
}

# --- Install the app bundle --------------------------------------------------
# Use a single folder holding every dependency .appx, so -DependencyPath can
# satisfy all declared PackageDependency entries.
$mergedDeps = Join-Path ([System.IO.Path]::GetTempPath()) ("CSLReaderDeps_" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $mergedDeps -Force | Out-Null
try {
    foreach ($dep in $dependencyAppx) {
        Copy-Item -Path $dep.File.FullName -Destination $mergedDeps -Force
    }

    Write-Step "Installing $bundleName"
    try {
        Add-AppxPackage -Path $bundle.FullName -DependencyPath $mergedDeps -ForceApplicationShutdown -ErrorAction Stop
        Write-Ok "Installed $bundleName"
    } catch {
        Write-Fail "Bundle install failed: $($_.Exception.Message)"
        throw
    }
} finally {
    Remove-Item -Path $mergedDeps -Recurse -Force -ErrorAction SilentlyContinue
}

$identity = (Get-AppxPackage | Where-Object { $_.Name -eq '94efadeb-c35f-4e8b-8771-0e583097454d' } | Select-Object -First 1)
if ($identity) {
    Write-Ok "Registered: $($identity.Name) $($identity.Version) ($($identity.Architecture))"
}

Write-Host ""
Write-Host "Done." -ForegroundColor Green
