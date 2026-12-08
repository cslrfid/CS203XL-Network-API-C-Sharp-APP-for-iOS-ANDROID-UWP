# AGENTS.md

Compact instructions for OpenCode sessions working in this repo.

## What this repo is

A Xamarin / MvvmCross demo for **all CSL RFID readers** over both the **Network API (TCP/IP)** and **Bluetooth LE**. Two solution files, one shared UI/PCL, one underlying CSL library.

- Solution `CS203XL-C-Sharp-APP-for-iOS-ANDROID.sln` -> Android + iOS targets.
- Solution `CS203XL-C-Sharp-APP-for-UWP.sln` -> UWP target.
- Shared UI/ViewModels project: `MobileMvxApp/BLE.Client/BLE.Client.csproj` (`netstandard2.0`, MvvmCross 7.1.2 + Xamarin.Forms).
- Underlying driver: **CSLibrary2026** (`PackageId` `CSLibrary2026`, `AssemblyName` `CSLibrary2026`, `RootNamespace` `CSLibrary`). It replaces `Library/CSLibrary/CSLibrary2024-NETStandard-TCP.csproj`, which is stale and no longer referenced.

## How CSLibrary2026 is consumed (branch-dependent)

| Branch | How the library is consumed | Reference form |
|--------|------------------------------|----------------|
| `develop` | The **local checkout** of the library source at `C:\Projects\GitHub\CSLibrary2026\CSLibrary2026.csproj` | `ProjectReference` |
| `main` | The **standalone binary from NuGet.org** | `PackageReference` |

- `develop`: `<ProjectReference Include="..\..\Library\CSLibrary2026\CSLibrary2026.csproj" SetTargetFramework="TargetFramework=netstandard2.0" />`. The `SetTargetFramework` attribute is **required** — the library multi-targets `netstandard2.0;netstandard2.1;net48` (plus `net10.0-*` only when the SDK is .NET 10+), and the app must pin `netstandard2.0`.
- `main`: `<PackageReference Include="CSLibrary2026" Version="2.0.0-beta.3" />` (latest published; published versions run `0.0.1`, `1.0.0-beta.1`…`beta.13`, `2.0.0-beta.1`…`beta.3`).
- **The `Library/` tree has been deleted from the working tree** (353 tracked files). The library source is no longer vendored here. `BLE.Client.csproj` and both solutions still point at the removed `Library\CSLibrary2026\...` path, so the references must be repointed at the local checkout (or a junction) — the path does not resolve as it stands.
- **The `main` branch of this repo is not populated yet**: `git ls-tree -r --name-only main` returns only `README.md`. The NuGet layout is the *target* state for `main`, not something currently present.
- The published package ships **only the TCP/IP + Plugin.BLE flavours**: `lib/netstandard2.0`, `lib/netstandard2.1`, `lib/net10.0`, `lib/net10.0-android36.0`, `lib/net10.0-ios26.0`, `lib/net10.0-windows10.0.19041`. The `net48` (WCL/`btframework`) and `net10.0-windows*` (WinRT/`WinFormsBLE`) HALs are **not published** — they are built from source, because the HALs are mutually exclusive (each defines the same `HighLevelInterface` partial members and the same `CSLibrary.DeviceFinder` API). Mac Catalyst is not a target.

## Repo layout (high-signal only)

- `Library/` — **removed from the working tree**. The CSL driver lives in the separate `CSLibrary2026` repository (local checkout at `C:\Projects\GitHub\CSLibrary2026`, remote `https://github.com/cslrfid/CSLibrary2026.git`).
- `MobileMvxApp/BLE.Client/` — shared PCL: `PagesViewModelsSet/`, `Pages/`, `ViewModels/`, `Helpers/`, `Converters/`, `Extensions/`. `BleMvxFormsApp.xaml(.cs)` is the Xamarin.Forms entry; `BleMvxApplication.cs` is the MvxApplication and holds the global `HighLevelInterface _reader`.
- `MobileMvxApp/BLE.Client.Droid/` — Android host. `MainActivity.cs`, `MainApplication.cs`, `Setup.cs`. `TargetFrameworkVersion=v13.0`, ABIs `armeabi-v7a;arm64-v8a`.
- `MobileMvxApp/BLE.Client.iOS/` — iOS host.
- `MobileMvxApp/BLE.Client.UWP/` — UWP host. `Package.appxmanifest`, `App.xaml(.cs)`, `MainPage.xaml(.cs)`, `Setup.cs`.
- `APK Release/` — pre-built `CS203XLCSDemo0.0.1-001.apk`.

## Reader discovery and connection

- Discovery is **owned by the library**, not the app. The app calls `RFIDReaderFinder.SearchDevice()` and subscribes to `RFIDReaderFinder.OnReaderFound`; results are `RFIDReaderInfo` (with `.Protocol`, `.Interface`, `.Model`, `.IPAddress`, `.DeviceId`, `.NativeHandle`). There is no per-family broadcast handling in the app anymore.
- **A reader is connected through its protocol, not through its model.** `READERPROTOCOL`: `NET_DIRECTRx000` (TCP/IP, direct Impinj R1000/R2000 register commands — CS463/CS203X/CS468 family), `NET_CSLEx10` (TCP/IP, CSL command set on Ex10 — CS203XL), `BT_CSLRx000` (BLE, CSL command set on Rx000 — CS108/CS463), `BT_CSLEx10` (BLE, CSL command set on Ex10 — CS710S/CS203XL). `READERINTERFACE`: `NETWORK`, `BLUETOOTH`, plus `USB`/`SERIAL` reserved and not implemented.
- The platform head must hand the BLE stack to the library before searching: `CSLibrary.DeviceFinder.Initialize(adapter, bluetoothLe)` — see `DeviceListViewModel` ctor and the per-platform `Setup.cs`.
- Connection branches on `reader.Interface == READERINTERFACE.BLUETOOTH` (connect with `Adapter` + the `IDevice` from `reader.NativeHandle`) vs. TCP/IP (connect with `reader.IPAddress` + `reader.Protocol`).
- **Stop the search before connecting.** A running scan restarts the BLE stack scan and replaces the device of the search result, breaking the connection. `RFIDReaderFinder.StopSearch()` is called for this reason.
- The reader model is only reliable **after** connecting: the library reads it from the reader's OEM info. Fallback order in `DeviceListViewModel.Connect` is `_reader.rfid.GetModel()` -> `reader.Model` -> `RFIDProtocolMap.GetHostModel(reader.Protocol)`.
- `DeviceListItemViewModel` exposes `ReaderType` and `ReaderInterface`; `DeviceListPage.xaml` binds them. The old `Model`/`BTServiceType`/`Rssi` (int) members are gone — `Rssi` is now a string and is empty for TCP/IP readers.
- **The reader type shown in the device list is resolved by the library**, not by the app: `CSLibrary.Tools.RFIDReaderTypeMap.GetReaderType(reader.Protocol)` returns the CSL reader model number (`CS203XL`, `CS710S`, `CS108`, `CS463`), the candidate models separated by `" / "` when the protocol is shared (`CS108 / CS463`), and the command set family (`CSLEx10`, `CSLRx000`, `DIRECTRx000`) when no model is known. The library owns the mapping so that every UI app names a reader the same way — do not map the protocol in the app.

## Conventions specific to this codebase

- **Adding a new screen:** put XAML + ViewModel in `MobileMvxApp/BLE.Client/PagesViewModelsSet/<Feature>/PageXxx.xaml(.cs)` + `XxxViewModel.cs`. The folder layout under `PagesViewModelsSet/` (`Inventory`, `ReadWrite`, `RegisterTag`, `RFIDFilter`, `GeigerSearch`, `Settings`, `SecurityKill`, `SpecialFuction`) is the canonical extension point. Do **not** use spaces in folder names.
- `BLE.Client.csproj` has explicit `<Compile Remove="PagesViewModelsSet\NewFolder1\**" />` plus per-page `<DependentUpon>` entries. If you add pages outside the included subfolders, the project will silently drop them — keep new files inside the listed `PagesViewModelsSet/*` subfolders.
- `BleMvxApplication.Initialize()` auto-registers every type whose name ends in `Service` via `CreatableTypes().EndingWith("Service").AsInterfaces().RegisterAsLazySingleton()`. Register a new service with that naming; no manual `Register` call needed. App start VM is `ViewModelMainMenu` — change there to alter launch.
- Per-reader config is JSON, persisted via `PCLStorage` under folder `CSLReader` as `<readerID>.cfg`. See `BleMvxApplication.LoadConfig` / `SaveConfig`. `CONFIG` itself lives in `BleMvxApplication.cs`.
- RFID operations are issued through the static `BleMvxApplication._reader` of type `CSLibrary.HighLevelInterface` — this is the only entry into the CSL driver.

## What is **not** in this repo

- No CI (.github is absent), no lint config, no formatter config, no test project, no pre-commit hooks. Do not search for `make`/`test`/`lint` workflows; they don't exist.
- No `AGENTS.md`, `CLAUDE.md`, `.cursorrules`, `.opencode/` config, or other agent instruction files existed prior to this one.

## Build / runtime gotchas

- `BLE.Client` is referenced as `netstandard2.0` from both solutions. The old README claimed `netstandard2.1` for the iOS+Android sln — it has been corrected. Trust the csproj.
- **`Library/` no longer exists in this repo.** The whole tree was deleted from the working tree; the CSL driver is now a separate repository consumed as a `ProjectReference` (on `develop`) or a `PackageReference` (on `main`). Don't recreate `Library/CSLibrary/` or `Library/CSLibrary2026/` — and don't "fix" the stale `..\..\Library\CSLibrary2026\CSLibrary2026.csproj` path by pointing it back at a vendored copy. Repoint it at the local checkout.
- The library multi-targets `netstandard2.0;netstandard2.1;net48` plus `net10.0-*` **only when the SDK is .NET 10 or newer**. Visual Studio 2022 resolves to the .NET 9 SDK and cannot evaluate `net10.0-*` (NU1012 / NETSDK1045), so building the library from VS2022 only produces the netstandard/net48 outputs. Use `dotnet build` on .NET 10+ for the net10 targets.
- `Plugin.BLE` was bumped `2.1.3` -> `3.0.0` and **`MvvmCross.Plugin.BLE` was removed** from every project. Reason: the plugin targets MvvmCross 8, this app is on MvvmCross 7.1.2, and UWP has no binding redirects. The Plugin.BLE 3.x services are now registered by hand in each platform `Setup.cs` (`CrossBluetoothLE.Current` and `.Adapter`). If you add a platform head, register both.
- UWP needed `Microsoft.Toolkit.Uwp` / `Microsoft.Toolkit.Uwp.Connectivity` bumped `6.1.1` -> `7.1.3`, because Plugin.BLE 3.0.0 binds to `Microsoft.Toolkit.Uwp.Connectivity` `7.1.0.0` and the older assemblies throw `FileLoadException` ("manifest definition does not match") when the BLE watcher initialises. Don't downgrade the Toolkit packages.
- The Android csproj overrides `LatestSupportedJavaVersion` to `21.0.99`. Xamarin.Android in VS2022 rejects JDK > 17 with XA0030, but the .NET Android workload ships JDK 21 and the toolchain works with it. Leave the override in place; it must stay *before* the `Xamarin.Android.Common.props` import.
- Windows installer caveat (also documented in `README.md`): an installer (UWP `.appx`/`.appxupload`, Android `.apk`) **built on Windows 11 may not run on Windows 10**. If Windows 10 deployment is required, build the installer on a Windows 10 machine.
- **A UWP `.msixbundle` is not dependency-complete on a PC without Visual Studio.** The inner MSIX declares `PackageDependency` on Microsoft framework packages. The **Release** bundle needs `Microsoft.NET.Native.Framework.2.2`, `Microsoft.NET.Native.Runtime.2.2`, `Microsoft.VCLibs.140.00` and `Microsoft.UI.Xaml.2.4`; the **Debug** bundle needs `Microsoft.NET.CoreRuntime.2.2`, `Microsoft.NET.CoreFramework.Debug.2.2` and `Microsoft.VCLibs.140.00.Debug` instead. Visual Studio pre-registers all of them on the build machine, so the bundle installs there with no action, but on a clean PC Windows must fetch them from the Microsoft Store at install time — that fails on locked-down, offline or policy-restricted machines, and can **never** succeed for the Developer-signed packages a Debug bundle needs. Symptom: *"App installer failed to install package dependencies"*. Fix: install the Microsoft-signed `.appx` files from the VS-generated `Dependencies` folder first — `MobileMvxApp/BLE.Client.UWP/Install-CS203XLReaderApp.ps1` (`.cmd` wrapper) does this and also stages a copyable deployment folder via `-Stage`. Never distribute the **Debug** bundle to end users. Details in `README.md` → "UWP Installation on PCs Without Visual Studio".
- **Incremental MSBuild builds of the UWP project leak stale framework dependency entries** into the regenerated `AppxManifest.xml` (a Release bundle rebuilt after an experimental `UseDotNetNativeToolchain=false` build showed the Debug-only `Microsoft.NET.CoreRuntime.2.2` / `Microsoft.NET.CoreFramework.Debug.2.2` entries). Before shipping a bundle, delete `MobileMvxApp/BLE.Client.UWP/obj/x64/Release`, `bin/x64/Release` and `AppPackages/BLE.Client.UWP_2.0.0.0_x64_Test`, then Restore + Build, and verify the final dependency list by extracting the inner MSIX from the bundle and reading its `AppxManifest.xml`.
- **A `ListView` must not be laid out in a vertical `StackLayout` on UWP.** UWP sizes the virtualizing `ListView` from its parent; `StackLayout` measures its children with unlimited height, so with few (or no) rows the list collapses and its buttons jump up, while dragging the window width makes the list reappear because it forces a re-measure. `PageInventory.xaml` now uses a `Grid` with `Height="*"` for the `liewViewTagData` ListView and `Height="Auto"` for the button block — use that shape for the other `liewViewTagData` pages. Do not "fix" this by resizing the window: the `ApplicationView.TryResizeView` startup resize once added to `BLE.Client.UWP/MainPage.xaml.cs` was removed because it fails silently (the request is ignored when it exceeds the work area, or when the window is maximized/snapped) and it never removed the trigger. Do not set `_ListViewRowHeight` to a positive constant either — with `RowHeight > 0` the ListView wants `Count * RowHeight`, which is 0 for an empty list.
- iOS builds require a Mac with Visual Studio for Mac / Xcode; iOS configurations in the sln use iPhone/iPhoneSimulator/x86/x64/ARM platforms — pick the right one before building.

## Things an agent is likely to miss

- The **authoritative reader/protocol documentation now lives in the library repo**, not in this one: `C:\Projects\GitHub\CSLibrary2026\README.md` ("Supported Readers", "Build flavours") and `C:\Projects\GitHub\CSLibrary2026\AGENTS.md` ("Build & distribution matrix"). The library's own README carries a cross-reference note: *"Keep this matrix in sync with the `## Build & distribution matrix` section in `AGENTS.md`"* — the two must stay consistent with each other.
- The old `CSLibrary.NetFinder.CS203XL.NetFinder` (search one family over TCP) is gone, replaced by the library's unified `RFIDReaderFinder`. Don't reintroduce per-family discovery in the app. For reference, the legacy-branch readers answer the discovery broadcast on **UDP 3040** and the CS203XL on **UDP 3050**; the unified search drives both.
- `DeviceListViewModel.Connect` now returns `Task<bool>` and only navigates away on success. The old `Connect(devices, MODEL)` signature and the silent `catch { _userDialogs.Alert(... "Disconnect error") }` are gone — a failed connect now alerts "Connect error" and restarts the search.
- `DeviceListViewModel` re-subscribes to `RFIDReaderFinder.OnReaderFound` in `ViewAppearing` and unsubscribes in `ViewDisappearing`; the old `firstView` latch is gone. Keep the subscribe/unsubscribe pairing or the app leaks the handler.
- `BLE.Client.csproj` has explicit `<Compile Remove>` for several `ViewModels` files (`ServiceListViewModel`, `CharacteristicDetailViewModel`, `CharacteristicListViewModel`, `DescriptorDetailViewModel`, `DescriptorListViewModel`). These are intentionally excluded — do not un-exclude.
- The Android csproj uses the old MSBuild XML format (`<Project DefaultTargets="Build" ToolsVersion="4.0" xmlns="...">`), not the SDK style. Do not "modernize" the format.
- `BLE.Client.iOS` lacks `<Compile>` removal entries, so adding files there is straightforward — but the iOS host project must still be built on macOS.
- `PageSettingAntenna.xaml.cs` skips the 4-port page when `GetAntennaPort() == 1`. The condition was flipped from `!= 2`; don't "restore" the old comparison.