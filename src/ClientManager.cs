using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement; 
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using System.Text;
using Windows.Storage.Streams;
using System;
using System.Diagnostics;
//using woop_app;
//using ble;
using System.Runtime.InteropServices.WindowsRuntime;
using System.IO.Hashing;

using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Storage.Streams;

namespace woop_app{

    public class ClientManager{
        

        public Woop woop = new Woop();


        // day
        private DateTime selectedDate = DateTime.Today;
        

        public BleClient bleClient;
        public Database dataBase;
        public StrapClient strapClient;


        
        // rescanning
        private bool rescanning = false;
        // every 2 minutes - 120 seconds - 120000 miliseconds
        int rescanminutes = 4;


        // events
        public event Action<DeviceInformation>? bc_new_pairable_device;


        // timers
        private System.Timers.Timer rescanTimer;



        public ClientManager(){

            bleClient = new BleClient();
            dataBase = new Database();
            strapClient = new StrapClient(this);

            bleClient.Pairable_Devices_Add += handlePairableDevices;
            

            strapClient.history_complete += DoneReading;

            
            rescanTimer = new System.Timers.Timer(rescanminutes *  60 * 1000);
        }


        #region the date
        // on day change functions so they can load that days chargesleepstrain on change 

        public DateTime getDay(){
            
            return selectedDate;
        }

        public void addDay(int i){
            selectedDate = selectedDate.AddDays(i);
            // update charge/sleep/whatever
        }

        public void changeDay(DateTime newDay){
            selectedDate = newDay;
            // update charge/sleep/whatever
        }



        #endregion

        

        // public int[] getfiveMinAvg(DateTime date){
            
            


        // }




        public void handlePairableDevices(DeviceInformation info){
            
            bc_new_pairable_device?.Invoke(info);
        }

        public void ScanForDevice(){
            bleClient.ScanForDevice();
        }

        public async Task<bool> ConnectDevice(DeviceInformation device){

            bool isConnected = await bleClient.ConnectDevice(device);
            
            return isConnected;
        }


        

        // event of done scanning
        // invoke scanning every couuple min 
        // invoke the cleanup
        public void DoneReading(){

            if(!rescanning){
                // start timer
                rescanTimer.Elapsed += async (s, args) => 
                {
                    try
                    {
                        await strapClient.Get_Data();
                    }
                    catch (System.Exception ex)
                    {
                        
                        Console.WriteLine($"couldnt rescan: {ex.Message}");
                    }
                };

                rescanTimer.AutoReset = true;
                rescanTimer.Start();
                rescanning = true;

            }
            
            

            Console.WriteLine("will try to clean up");
        }
    }
}