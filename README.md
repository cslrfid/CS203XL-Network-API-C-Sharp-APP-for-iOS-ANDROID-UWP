# C# CSL RFID Reader DotNetStd App

CSL RFID Reader Xamarin C# Demo App and SDK

- .NET Standard 2.0 and MvvmCross 7
- Support implementations on iOS, Android and UWP platforms
- Powered by the `CSLibrary2026` NuGet package

This application provides demonstrations to the programming interface made available on the CSL handheld readers for configuring, controlling, and accessing the RFID reader. The development was based on the unified CSL C# Callback-based API that is made available on the different CSL readers. This API is applicable to the iPhone iOS, Android and Windows UWP environments.

[Product Information](https://www.convergence.com.hk/)
<br>

## Supported Readers

The app uses the unified reader search of the `CSLibrary2026` library, so it supports **all CSL RFID readers**, not a single model:

| Model | Interface | Notes |
|-------|-----------|-------|
| CS203XL | TCP/IP and Bluetooth LE | Network API reader, Ex10 chipset |
| CS710S | Bluetooth LE | Ex10 chipset |
| CS108 | Bluetooth LE | Rx000 chipset |
| CS463 | TCP/IP and Bluetooth LE | Rx000 chipset |
| CS203X | TCP/IP | Legacy Rx000 protocol over TCP/IP |
| CS468 / CS468INT / CS468X / CS468XJ | TCP/IP | Legacy Rx000 protocol over TCP/IP |

The reader model is read from the OEM information of the reader after the connection has been established, so the model of a reader is often only known once the app is connected to it. The search result is used as the fallback.

## Network API and Bluetooth LE

Both transports are supported:

- **Network (TCP/IP) readers** are discovered on the LAN and are connected with their IP address.
- **Bluetooth LE readers** are discovered through `Plugin.BLE` and are connected with the native BLE device handle of the search result.

A reader is connected through its **protocol**, not through its model. The protocol is reported by the search result and selects the implementation:

| Protocol | Interface | Command set | Readers |
|----------|-----------|-------------|---------|
| `NET_DIRECTRx000` | TCP/IP | Direct Impinj R1000/R2000 register protocol | CS463, CS203X, CS468 family |
| `NET_CSLEx10` | TCP/IP | CSL command set on an Ex10 (E710/E910) chipset | CS203XL |
| `BT_CSLRx000` | Bluetooth LE | CSL command set on an Rx000 chipset | CS108, CS463 |
| `BT_CSLEx10` | Bluetooth LE | CSL command set on an Ex10 (E710/E910) chipset | CS710S, CS203XL |

The Bluetooth LE stack is handed to the library by the platform heads:

```csharp
CSLibrary.DeviceFinder.Initialize(adapter, bluetoothLe);
```

The search itself is done by the library, so the app does not have to know the discovery broadcast of a reader family:

```csharp
RFIDReaderFinder.SearchDevice();
RFIDReaderFinder.OnReaderFound += (sender, e) => { /* e.Reader is an RFIDReaderInfo */ };
RFIDReaderFinder.StopSearch();
```

> The search is stopped before a reader is connected: a running scan interferes with the connection of the reader, it restarts the scan of the Bluetooth LE stack and replaces the device of the search result.
<br>

## Pre-requisite

The build environment consists of tools and the corresponding configurations of the Visual Studio 2022 (Windows) or Visual Studio for Mac. It is expected that the system integrator or the software system programming house will be developing the applications on Visual Studio 2022 (Windows) or Visual Studio for Mac. With this tool, typically he has to write programs on the PC/Mac. The following are needed to set up the build environment.

## Basic configuration on PC

Operating System requirement:
-	Microsoft Windows 10 or Windows 11 (English)

Software package required:
-	Microsoft Visual Studio 2022

To build demo application successfully, you need to install Microsoft Visual Studio 2022 or above. For more detailed information, please go to [Microsoft webpage](https:/docs.microsoft.com/en-us/visualstudio/welcome-to-visual-studio).
<br><br>
[Visual Studio](https://www.visualstudio.com/)

In Visual Studio, you need to use the Visual Studio Installer to add the Xamarin package:<br>

<img src="app_img/CS108-DotnetMobileDev.png" width="800"/> <br><br>

## Basic Configuration on Mac

Operating System requirement:
-	Mac OS 12 (English)

Software package required:
-	Microsoft Visual Studio for Mac
-	Xcode 14

To build demo application successfully, you need to install Visual Studio 2022 or above. For more detailed information, please go to [Xamarin webpage](https://www.xamarin.com/).
<br><br>
[Xamarin]https://www.xamarin.com/platform
<br><br>

## Project Files
1. `CS203XL-C-Sharp-APP-for-iOS-ANDROID.sln` for Android and iOS platform (`BLE.Client` Target framework set to .NET Standard 2.0)
2. `CS203XL-C-Sharp-APP-for-UWP.sln` for Windows UWP platform (`BLE.Client` Target framework set to .NET Standard 2.0)
<br><br>

## Reader Control Library

The reader control is provided by the **CSLibrary2026** library. The library exposes the unified reader search (`RFIDReaderFinder`), the reader description (`RFIDReaderInfo`), the protocol map (`RFIDProtocolMap`) and the `HighLevelInterface` that the app uses for every RFID operation. The Bluetooth LE support of the library is based on `Plugin.BLE`.

How the library is consumed depends on the branch:

| Branch | How CSLibrary2026 is consumed | Reference |
|--------|-------------------------------|-----------|
| `develop` | The **local checkout** of the library source | `ProjectReference` |
| `main` | The **standalone binary from NuGet.org** | `PackageReference` |

### `develop` branch — local library project

The library source is not vendored in this repository. It is referenced from the local checkout at `C:\Projects\GitHub\CSLibrary2026\CSLibrary2026.csproj`:

```xml
<ProjectReference Include="..\..\Library\CSLibrary2026\CSLibrary2026.csproj"
                  SetTargetFramework="TargetFramework=netstandard2.0" />
```

The `SetTargetFramework` attribute is required: the library multi-targets `netstandard2.0;netstandard2.1;net48` (plus `net10.0-*` when the SDK is .NET 10 or newer), and the app must pick the `netstandard2.0` build.

### `main` branch — NuGet package

The `main` branch consumes the published binary package instead:

```xml
<PackageReference Include="CSLibrary2026" Version="2.0.0-beta.3" />
```

The package ships the **TCP/IP + Plugin.BLE** flavours only:

```
lib/netstandard2.0/    lib/netstandard2.1/    lib/net10.0/
lib/net10.0-android36.0/    lib/net10.0-ios26.0/    lib/net10.0-windows10.0.19041/
```

Two HALs are deliberately **not** published and are built from source instead: `net48` (the WCL/`btframework` HAL) and `net10.0-windows*` (the WinRT `WinFormsBLE` HAL). Mac Catalyst is not a target.

> The published versions are `0.0.1`, `1.0.0-beta.1` … `1.0.0-beta.13`, `2.0.0-beta.1`, `2.0.0-beta.2` and `2.0.0-beta.3`. See the `nuget/` folder of the library repository for the publishing scripts.
<br>

## Windows Installer Build Caveat

When the installer (UWP `.appx` / `.appxupload` or Android `.apk`) is built on **Windows 11**, the resulting installer may **not run on Windows 10**. If Windows 10 deployment is required, build the installer **on a Windows 10 machine**.

## UWP Installation on PCs Without Visual Studio

The UWP `.msixbundle` produced by this project is **not dependency-complete on its own**. The inner MSIX declares `PackageDependency` entries on Microsoft framework packages:

|Release bundle declares|Signature kind|On the Microsoft Store?|
|---|---|---|
|`Microsoft.NET.Native.Framework.2.2`|Store|Yes|
|`Microsoft.NET.Native.Runtime.2.2`|Store|Yes|
|`Microsoft.VCLibs.140.00`|Store|Yes|
|`Microsoft.UI.Xaml.2.4`|Store|Yes|

|Debug bundle declares|Signature kind|On the Microsoft Store?|
|---|---|---|
|`Microsoft.NET.CoreRuntime.2.2`|**Developer**|**No**|
|`Microsoft.NET.CoreFramework.Debug.2.2`|**Developer**|**No**|
|`Microsoft.VCLibs.140.00.Debug`|**Developer**|**No**|
|`Microsoft.UI.Xaml.2.4`|Store|Yes|

A PC with Visual Studio installed already has all of these registered, so the bundle installs there with no further action. On a machine **without** Visual Studio the packages are missing and Windows must fetch them from the Microsoft Store at install time — a step that fails on locked-down, offline, or policy-restricted machines, and that can **never** succeed for the Developer-signed packages a Debug bundle needs. The install then aborts with:

> App installer failed to install package dependencies

This is why the same bundle installs on some PCs and fails on others. Do not rely on Store auto-acquisition: install the framework packages explicitly instead. Never distribute the **Debug** bundle to end users.

> **Note:** incremental MSBuild builds of the UWP project can leave stale framework dependency entries in the regenerated manifest. Before shipping a bundle, delete `MobileMvxApp/BLE.Client.UWP/obj/x64/Release`, `bin/x64/Release` and the `AppPackages/BLE.Client.UWP_2.0.0.0_x64_Test` folder, then do a clean Restore + Build, and confirm the dependency list by extracting the inner MSIX from the bundle and reading its `AppxManifest.xml`.

### Fix: install the dependencies first

Visual Studio already generates the required Microsoft-signed `.appx` files in the `Dependencies` folder next to the bundle. They are copied by `Install-CS203XLReaderApp.ps1`, which installs them before the bundle:

```powershell
# From the UWP project folder, stage a complete deployment folder:
powershell -ExecutionPolicy Bypass -File .\Install-CS203XLReaderApp.ps1 -Stage

# Copy the staged folder (WindowsInstaller\<bundle name>\) to the target PC, then on that PC run:
Install-CS203XLReaderApp.cmd
```

The staged folder contains the `.msixbundle`, the signing certificate (`.cer`), the `Dependencies` folder and the installer script. A `.cmd` wrapper is provided because the default PowerShell execution policy on many machines blocks running `.ps1` files directly.

Requirements on the target PC: **Developer Mode** enabled (or a trusted signing certificate) and, in most cases, **administrator rights** to register framework packages.

> 🧠 **From Hindsight memory (Conventions and patterns)** — the project's rule is to put operationally important, non-obvious host constraints directly in `README.md` so every contributor sees them rather than rediscovering them at deployment time; the existing "Windows Installer Build Caveat" section is the model for this.

## Callback-based API Library

The CSL Callback-based API Library consists of the following files. 

|File   | Location of source code |Remarks  |
|-------|-------------------------|---------|
|CSLibrary.dll|Inside the “/CSLibrary2026/bin/Debug” folder of the demo code|CSL C# Callback-based API Class Library. Different library files.|
<br>

## CSL C# API: Theory of Operation

The CSL C# Application Programming Interface (API) provides a programming interface for controlling the CSL integrated readers. The interface is loaded by a mobile application; the application in turn explicitly initializes the interface. The interface supports enumeration of attached RFID radio modules, returning unique identification information for each currently-attached RFID radio modules. A mobile application uses the CSL C# API to establish a connection and grant the application exclusive control of the corresponding RFID radio module. After an application is granted exclusive control of an RFID radio module, the application can configure the RFID radio module for operation and tag protocol operations can be issued. The CSL C# API allows an application control of low level functions of the Firmware, including but not limited to: 

- regulatory configuration of frequencies 
- antenna output power 
- air protocol parameters, such as Q value 

Some of these configuration parameters are abstracted by the CSL C# API. The application initiates transactions with ISO 18000-6C tags or tag populations by executing ISO 18000-6C tag-protocol operations. The interface exposes direct access to the following ISO 18000-6C tag-protocol operations: 

- Inventory 
- Read 
- Write 
- Kill 
- Erase 
- Lock 

When executing tag-protocol operations, the interface provides the application with the ability to configure tag-selection (i.e., ISO 18000-6C Select) criteria and query (i.e. ISO 18000-6C Query) parameters. The interface extends the ISO 18000-6C tag- protocol operations by additionally providing the application the ability to specify a post-singulation Electronic Product Code (EPC) match mask as well as the number of tags to which the operation is to be applied. Additionally, the interface supports configuration of dense-reader mode during ISO 18000-6C tag-protocol operations. The interface supports the configuration and control of the antenna. The application is given fine-grained control to configure: 

- A time limit for performing tag-protocol operations (dwell time) 
- The number of times a tag-protocol operation is executed (number of inventory rounds) 
- RF characteristics (for example, RF power). 

The interface supports a callback model for presenting tag-protocol operation response data to the application. When an application issues a tag-protocol request (i.e. inventory, read, etc.), it also provides a pointer to a callback function API invokes. To help simplify the packet-processing code the API provides complete tag-protocol operation response packets. Tag-protocol operation results include EPC values returned by the Inventory operation, read data returned by the Read operation, and operation status returned by the Write, Kill, Erase, and Lock operations. The application can request the returned data be presented in one of three formats: compact, normal, or extended. Compact mode contains the minimum amount of data necessary to return the results of tag-protocol operations to the application. Normal mode augments compact mode by interleaving additional status/contextual information in the operation results, so that the application can detect, for example, the start of inventory rounds, when a new antenna is being used, etc. Extended mode augments normal mode by interleaving additional diagnostic and statistical data with the operation results. The interface supports diagnostic and statistical reporting for radio, inventory, singulation, tag access, and tag performance as well as status packets to alert the application to unexpected errors during tag- protocol operations. 

The interface provides the application with access to (i.e., read and write) the configuration data area on the RFID radio module. The application can use the configuration data area to store and retrieve the specific hardware configuration and capabilities of the radio. The application can read a RFID radio module’s configuration data area immediately after gaining exclusive control of the RFID radio module and use that data to configure and control low-level radio parameters. The interface also supports low-level control of the RFID Firmware. 

## Callback-based API Classes, Methods and Events

Please refer to the documentation under the folder `Library/CSLibrary2026` and the `CSLibrary2024` documentation in `Library/CSLibrary/Readme.txt` and `Library/CSLibrary/docs`
