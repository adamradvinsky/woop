using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement; 
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using System.Text;
using Windows.Storage.Streams;
using System;
using System.Diagnostics;
// using woop_app;
// using strap;

namespace woop_app{

    public class Woop{
 
        public Woop(){

        }
        
        public BluetoothLEDevice device;
        public DeviceInformation woop_information;


        public GattDeviceServicesResult services;

        public string test = "skibidi";

        public GattDeviceService custom_service;
        public int counter = 0;

        public GattCharacteristic CMD_TO_STRAP;
        private GattCharacteristic CMD_FROM_STRAP;
        private GattCharacteristic EVENTS_FROM_STRAP;
        private GattCharacteristic DATA_FROM_STRAP;
        private GattCharacteristic MEMFAULT;

    
        public const byte COMMAND_BYTE = 35;
    }
}
