using CSLibrary.NetFinder;
using MvvmCross.ViewModels;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using System;
using System.Collections.Generic;
using static CSLibrary.RFIDDEVICE;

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
        /// The protocol of the reader. The protocol decides how the reader is
        /// connected, so it is the value that the connect method takes.
        /// </summary>
        public string Protocol => Reader.Protocol.ToString();

        /// <summary>
        /// The model of the reader, when the search was able to determine it.
        /// </summary>
        /// <remarks>
        /// The Bluetooth Low Energy service UUID that identifies the Rx000 chipset is
        /// shared by the CS108 and the CS463, and the readers that answer over
        /// TCP/IP do not report their model at all, so the model of many readers is
        /// only known after the connection has been established.
        /// </remarks>
        public string ReaderModel => Reader.Model != MODEL.UNKNOWN ? Reader.Model.ToString() : "unknown";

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
