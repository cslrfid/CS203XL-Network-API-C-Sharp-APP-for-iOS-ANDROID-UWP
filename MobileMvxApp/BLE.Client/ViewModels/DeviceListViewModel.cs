using Acr.UserDialogs;
using BLE.Client.Extensions;
using CSLibrary.NetFinder;
using MvvmCross;
using MvvmCross.Commands;
using MvvmCross.Navigation;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using Plugin.BLE.Abstractions.EventArgs;
using Plugin.BLE.Abstractions.Extensions;
using Plugin.Settings.Abstractions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static CSLibrary.RFIDDEVICE;

namespace BLE.Client.ViewModels
{
    public class DeviceListViewModel : BaseViewModel
    {
        private readonly IUserDialogs _userDialogs;
        private readonly ISettings _settings;
        private readonly IMvxNavigationService _navigation;

        // The unified reader search of the library. It searches the readers of every
        // interface, so the app does not have to know the discovery broadcast of the
        // reader family any more.
        private bool _searchSubscribed = false;

        private bool _isRefreshing = false;

        private Guid _previousGuid;
        private CancellationTokenSource _cancellationTokenSource;

        public IList<IService> Services { get; private set; }
        public IDescriptor Descriptor { get; private set; }

        private string _version;
        public string version { get; set; }

        public MvxCommand RefreshCommand => new MvxCommand(() => TryStartScanning(true));
        public MvxCommand<DeviceListItemViewModel> DisconnectCommand => new MvxCommand<DeviceListItemViewModel>(DisconnectDevice);

        public MvxCommand<DeviceListItemViewModel> ConnectDisposeCommand;

        public ObservableCollection<DeviceListItemViewModel> Devices { get; set; } = new ObservableCollection<DeviceListItemViewModel>();

        /// <summary>
        /// Whether the list of the readers is being refreshed.
        /// </summary>
        /// <remarks>
        /// The reader search of the library runs until it is stopped, so the refresh
        /// indicator is only shown while the search is restarted.
        /// </remarks>
        public bool IsRefreshing
        {
            get { return _isRefreshing; }
            set { _isRefreshing = value; RaisePropertyChanged(); }
        }

        public bool IsStateOn => true;
        public string StateText => "";
        public DeviceListItemViewModel SelectedDevice
        {
            get { return null; }
            set
            {
                if (value != null)
                {
                    HandleSelectedDevice(value);
                }

                RaisePropertyChanged();
            }
        }

        public MvxCommand StopScanCommand => new MvxCommand(() =>
        {
            try
            {
                Devices.Clear();

                RFIDReaderFinder.StopSearch();

                _cancellationTokenSource.Cancel();
                CleanupCancellationToken();
                RaisePropertyChanged(() => IsRefreshing);
            }
            catch (Exception ex)
            {
                CSLibrary.Debug.WriteLine("can not stop _cancellationTokenSource");
            }
        }, () => _cancellationTokenSource != null);

        public DeviceListViewModel(IBluetoothLE bluetoothLe, IAdapter adapter, IUserDialogs userDialogs, ISettings settings, IMvxNavigationService navigation) : base(adapter)
        {
            _userDialogs = userDialogs;
            _settings = settings;
            _navigation = navigation;

            // Hand the BLE adapter of the platform over to the library, so that the
            // Bluetooth LE part of the reader search can run.
            if (adapter != null && bluetoothLe != null)
                CSLibrary.DeviceFinder.Initialize(adapter, bluetoothLe);

            RFIDReaderFinder.OnReaderFound += new EventHandler<RFIDReaderFinderEventArgs>(finder_OnReaderFound);
            _searchSubscribed = true;

            BleMvxApplication.readerName = "";
            BleMvxApplication._reader.DisconnectAsync();
        }

        private void OnStateChanged(object sender, BluetoothStateChangedArgs e)
        {
            RaisePropertyChanged(nameof(IsStateOn));
            RaisePropertyChanged(nameof(StateText));
        }

        bool _scanAgain = true;

        private void Adapter_ScanTimeoutElapsed(object sender, EventArgs e)
        {
            RaisePropertyChanged(() => IsRefreshing);

            CleanupCancellationToken();

            if (_scanAgain)
                ScanForDevices();
        }

        private void AddOrUpdateDevice(RFIDReaderInfo reader)
        {
            InvokeOnMainThread(() =>
            {
                try
                {
                    var vm = Devices.FirstOrDefault(d => d.Reader.Protocol == reader.Protocol && d.IP == (reader.IPAddress ?? reader.DeviceId));

                    if (vm == null)
                        Devices.Add(new DeviceListItemViewModel(reader));
                }
                catch (Exception ex)
                {
                    CSLibrary.Debug.WriteLine("Can not add device");
                }
            });
        }

        public override async void ViewAppearing()
        {
            base.ViewAppearing();

            try
            {
                // The search is stopped when the page disappears, so it is started
                // again when the page appears and the search is not running.
                if (!RFIDReaderFinder.IsSearching)
                {
                    Devices.Clear();

                    IsRefreshing = true;

                    ScanForDevices();
                }
            }
            catch (Exception ex)
            {
                CSLibrary.Debug.WriteLine("Device Resume Error");
            }
        }

        public List<DeviceListItemViewModel> SystemDevices { get; private set; }

        public override void ViewDisappearing()
        {
            try
            {
                base.ViewDisappearing();

                if (_searchSubscribed)
                {
                    RFIDReaderFinder.OnReaderFound -= new EventHandler<RFIDReaderFinderEventArgs>(finder_OnReaderFound);
                    _searchSubscribed = false;
                }

                RFIDReaderFinder.StopSearch();

                RaisePropertyChanged(() => IsRefreshing);
            }
            catch (Exception ex)
            {
                CSLibrary.Debug.WriteLine("Device Suspend error");
            }
        }

        private async void TryStartScanning(bool refresh = false)
        {
            if (IsStateOn && (refresh || !Devices.Any()) && !IsRefreshing)
            {
                Devices.Clear();

                IsRefreshing = true;

                ScanForDevices();
            }
        }

        private async void ScanForDevices()
        {
            try
            {
                RaisePropertyChanged(() => StopScanCommand);

                // Search every interface, so the readers of every model are found: the
                // CS463, CS203X and CS468 family over TCP/IP, the CS203XL over TCP/IP
                // and the CS108, CS463, CS710S and CS203XL over Bluetooth LE.
                RFIDReaderFinder.SearchDevice();

                IsRefreshing = false;
            }
            catch (Exception ex)
            {
                CSLibrary.Debug.WriteLine("Can not Scan devices");
            }
        }

        void finder_OnReaderFound(object sender, RFIDReaderFinderEventArgs e)
        {
            if (e == null || e.Reader == null)
                return;

            RFIDReaderInfo reader = e.Reader;

            // Remove all control characters (including \r, \n, etc.)
            if (!string.IsNullOrEmpty(reader.DeviceName))
            {
                reader.DeviceName = new string(reader.DeviceName.Where(c => !char.IsControl(c)).ToArray());
            }

            AddOrUpdateDevice(reader);
        }

        private void CleanupCancellationToken()
        {
            try
            {
                _cancellationTokenSource.Dispose();
                _cancellationTokenSource = null;
                RaisePropertyChanged(() => StopScanCommand);

                if (_scanAgain)
                    ScanForDevices();
            }
            catch (Exception ex)
            {
                CSLibrary.Debug.WriteLine("Can not stop _cancellationTokenSource");
            }
        }

        private async void DisconnectDevice(DeviceListItemViewModel device)
        {
            if (BleMvxApplication._reader.Status != CSLibrary.HighLevelInterface.READERSTATE.DISCONNECT)
                BleMvxApplication._reader.DisconnectAsync();

            try
            {
                if (!device.IsConnected)
                    return;

                _userDialogs.ShowLoading($"Disconnecting {device.Name}...");

                //await Adapter.DisconnectDeviceAsync(device.Device);
            }
            catch (Exception ex)
            {
                _userDialogs.Alert(ex.Message, "Disconnect error");
            }
            finally
            {
                device.Update();
                _userDialogs.HideLoading();
            }
        }

        private async void HandleSelectedDevice(DeviceListItemViewModel devices)
        {
            try
            {
                if (await Connect(devices))
                    _ = _navigation.Close(this);
            }
            catch (Exception ex)
            {
                _userDialogs.Alert(ex.Message, "Connect error");
            }

        }

        /// <summary>
        /// Connects to the reader that the user picked, with the protocol that the
        /// search reported.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the reader has been connected.
        /// </returns>
        private async Task<bool> Connect(DeviceListItemViewModel item)
        {
            //Trace.Message("device name :" + _device.Name);

            RFIDReaderInfo reader = item.Reader;

            BleMvxApplication._deviceinfo = null;
            BleMvxApplication.readerName = item.Name;

            CSLibrary.Debug.WriteLine($"[BLE.Client] connecting to {reader.DeviceName} ({reader.IPAddress ?? reader.DeviceId}) with the protocol {reader.Protocol}");

            // The search is stopped before the reader is connected: a running scan
            // interferes with the connection of the reader, it restarts the scan of
            // the Bluetooth LE stack and replaces the device of the search result.
            RFIDReaderFinder.StopSearch();

            bool connected = false;

            if (reader.Interface == READERINTERFACE.BLUETOOTH)
            {
                // The reader was found over Bluetooth LE: the native handle of the
                // search result is the device of the BLE stack.
                IDevice device = reader.NativeHandle as IDevice;

                if (device == null)
                {
                    _userDialogs.Alert("The Bluetooth LE device of the reader is not available any more.");
                    return false;
                }

                BleMvxApplication._deviceinfo = device;

                try
                {
                    connected = await BleMvxApplication._reader.ConnectAsync(Adapter, device, reader.Protocol);
                }
                catch (Exception ex)
                {
                    _userDialogs.Alert(ex.Message, "Connect error");
                    return false;
                }
            }
            else
            {
                // The reader was found over TCP/IP. The protocol selects the
                // implementation: the legacy engine for the direct Rx000 protocol and
                // the CSL command set for the Ex10 protocol.
                try
                {
                    connected = await BleMvxApplication._reader.ConnectAsync(reader.IPAddress, reader.Protocol);
                }
                catch (Exception ex)
                {
                    _userDialogs.Alert(ex.Message, "Connect error");
                    return false;
                }
            }

            if (!connected)
            {
                _userDialogs.Alert($"Could not connect to {item.Name} with {reader.Protocol}.");

                // The search is started again, so that the user can pick another
                // reader.
                ScanForDevices();

                return false;
            }

            BleMvxApplication.connectionName = item.IP;

            /* move LoadConfig in MainViewModel
                        Trace.Message("load config");

                        // The model of the reader is known once the reader has answered: the
                        // library reads it from the OEM information of the reader. The search
                        // result is the fallback, and the host model of the protocol is the last
                        // resort.
                        MODEL model = BleMvxApplication._reader.rfid.GetModel();

                        if (model == MODEL.UNKNOWN)
                            model = reader.Model;

                        if (model == MODEL.UNKNOWN)
                            model = RFIDProtocolMap.GetHostModel(reader.Protocol);

                        bool LoadSuccess = await BleMvxApplication.LoadConfig(item.IP, model);
            */

            BleMvxApplication.connectionName = item.IP;

            return true;
        }
    }
}
