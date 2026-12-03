using CSLibrary.NetFinder;
using CSLibrary.Tools;
using MvvmCross.ViewModels;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using System;
using System.Collections.Generic;

namespace BLE.Client.ViewModels
{
    public class DeviceListItemViewModel : MvxNotifyPropertyChanged
    {
        /// <summary>
        /// The reader that has been found by the search of the library.
        /// </summary>
        public RFIDReaderInfo Reader { get; private set; }

        /// <summary>
        /// The address of the reader: the IP address of a TCP/IP reader and the
        /// identifier of the Bluetooth LE stack of a Bluetooth LE reader.
        /// </summary>
        public string IP => Reader.IPAddress ?? Reader.DeviceId;

        public string IdString => IP;

        /// <summary>
        /// The type of the reader: the CSL reader model number when the protocol
        /// of the reader identifies a single reader model, the reader models that
        /// can speak the protocol when the protocol is shared, and the command set
        /// family of the protocol when no reader model is known.
        /// </summary>
        /// <remarks>
        /// The library resolves the type, so every application of the reader family
        /// names a reader the same way.
        /// </remarks>
        public string ReaderType => RFIDReaderTypeMap.GetReaderType(Reader.Protocol);

        /// <summary>
        /// The interface the reader has been found on.
        /// </summary>
        public string ReaderInterface => Reader.Interface.ToString();

        public bool IsConnected = false;

        /// <summary>
        /// The signal strength of the reader. It is empty for the readers that have
        /// been found over TCP/IP.
        /// </summary>
        /// <remarks>
        /// A signal strength below -85 dBm is very weak: the reader can be found
        /// with its advertisement, but the connection to it fails.
        /// </remarks>
        public string Rssi => Reader.Interface == READERINTERFACE.BLUETOOTH ? $"{Reader.Rssi} dBm" : "";

        public string Name { get; set; }

        public DeviceListItemViewModel(RFIDReaderInfo reader)
        {
            Reader = reader;
            Name = reader.DeviceName;
        }

        public void Update(IDevice newDevice = null)
        {
            RaisePropertyChanged(nameof(IsConnected));
            RaisePropertyChanged(nameof(Rssi));
        }
    }
}
