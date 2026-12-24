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



namespace woop_app
{
    public class StrapClient{


        // todays commit
        private BleClient bleClient;
        private Database dataBase;
        public Woop woop = new Woop();


        
        public StrapClient(BleClient bleClient, Database db){
           Console.WriteLine("created the strap client");
           this.bleClient = bleClient;
           this.dataBase = db;

           
            Console.WriteLine(woop.test);

           bleClient.Connected += ActivateStrap;
        }

        // public enum WhoopCommands
        // {
        //     broski,
        //     cowabunga,
        //     skibidi,
        //     Buzz = 67,
        //     Get_Clock = 11,
        //     Get_Battery = 26,
        //     GET_BODY_LOCATION_AND_STATUS = 84
        // }


        public async void ActivateStrap(BluetoothLEDevice deviceinfo){
           
            woop.device = deviceinfo;
            woop.woop_information = deviceinfo.DeviceInformation;

            Console.WriteLine("IsPaired at activate time: " + woop.woop_information.Pairing.IsPaired);    

            await SetStrapServices();

            // subscribe to everything and shi
            Console.WriteLine("custom service " + woop.custom_service.Uuid);

            bool subbedToChars = await SubscribeToChars(woop.custom_service);

            if(subbedToChars){
                Console.WriteLine("strap activated");
                await Get_Data();

            } else {
                Console.WriteLine("unable to activate strap");
            }

        }

        private async Task<bool> SubscribeToChars(GattDeviceService service){

            Console.WriteLine("IsPaired at subscribe time: " + woop.woop_information.Pairing.IsPaired);    
            var characteristics = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached);

            foreach(var characteristic in characteristics.Characteristics){
                
                if (!characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify))
                    continue;


                characteristic.ValueChanged += Characteristic_ValueChanged;
                Console.WriteLine("the char has a flag of: " + characteristic.CharacteristicProperties + " uuid: " + characteristic.Uuid);
                var result = await characteristic.WriteClientCharacteristicConfigurationDescriptorWithResultAsync(GattClientCharacteristicConfigurationDescriptorValue.Notify);
                Console.WriteLine($"Subscribe to {characteristic.Uuid}: status={result.Status}, error={result.ProtocolError}");
                
                if (result.Status != GattCommunicationStatus.Success)
                {
                    Console.WriteLine("light switch status: " + result.ProtocolError);
                    Console.WriteLine("unable to subscribed to notifications ");
                    return false;
                }
                Console.WriteLine("subbed ");
            }

            Console.WriteLine("subscribed to notifications ");
            return true;
        }

        public async Task Send_Hello(){
            Console.WriteLine("sending hello yo ");

             byte[] rawBytes = new byte[] 
            { 
            0xAA, 0x01, 0x08, 0x00, 0x00, 0x01, 0xE6, 0x71, 
            0x23, 0x01, 0x91, 0x01, 0x36, 0x3E, 0x5C, 0x8D 
            };

            // 2. Convert the byte array into an IBuffer
            IBuffer data = rawBytes.AsBuffer();

            try
            {
                Console.WriteLine("asdsada");
                GattCommunicationStatus result = await woop.CMD_TO_STRAP.WriteValueAsync(data, GattWriteOption.WriteWithResponse);
                Console.WriteLine("sent data and the result is: " + result);
                //await Set_Config();
            }
            catch (System.Exception)
            {
                
                throw;
            }
        }
        // bro holy cow im so busy

        public async Task Set_Config(){
           
            await Task.Delay(5000);
            Console.WriteLine("SETTING UP THE CONFIGS");


            // foreach(var config in WhoopData.Configs){
                
            //     Console.WriteLine("setting config: " + config.Key + " with value: " + config.Value);
            //     List<byte> payload = new List<byte>();


            //     // add name as bytes
            //     byte[] stringbytes = Encoding.ASCII.GetBytes(config.Key);
            //     payload.AddRange(stringbytes);

            //     while(payload.Count < 32)
            //         payload.Add(0);

            //     // set 32nd byte to a 1
            //     payload.Add((byte)config.Value);
                
            //     // last 7 bytes are padding 
            //     while(payload.Count < 40)
            //         payload.Add(0);

            //     try
            //     {
            //         bool result = await Send_Command(WhoopCommands.Set_Config, 0x01, 0x23, payload.ToArray());
            //         Console.WriteLine("the result " + result);
            //     }
            //     catch (System.Exception)
            //     {
                    
            //         throw;
            //     }
            // }

            Console.WriteLine("have set the configs");

        }
       

      

        public async Task Get_Data(){
            // ask for data
            
            Console.WriteLine("sending historical");
            await Send_Command(WhoopCommands.Get_Historical, 0x00);
        }

        public async Task Echo_Data(IBuffer buffer, int start, int length){
            
            byte[] frame = buffer.ToArray();
            byte[] endPayload = frame.AsSpan(start , length).ToArray();

            await Send_Command(WhoopCommands.Echo, 0x01, 0x2f, endPayload);

            return;
        }


        public async Task<bool> Send_Command(WhoopCommands command, byte b3, byte type = 0x23, byte[] payload = null){
            Console.WriteLine("Connection status: " + woop.device.ConnectionStatus);
            Console.WriteLine("sending a command");
            byte seq = (byte)woop.counter;
            //byte b3 = 0x01;


            // INNER
            
            List<byte> inner = new List<byte>();
            
            //type
            inner.Add(0x23);
            // u8 seq
            inner.Add(seq);
            // cmd u8 
            inner.Add((byte)command);
            // b3 
            inner.Add(b3);
            
            // payload 
            if(payload != null)
                inner.AddRange(payload);


            int inner_length = inner.Count;
            int len = inner_length + 4;
            int total_length = len + 8;
            
            
            List<byte> envelope = new List<byte>();
 

            // xAA 
            envelope.Add(0xAA);
            // x01
            envelope.Add(0x01);
            // u16 (2 bytes) length (from bytes 4 - end - 4)
            envelope.AddRange(BitConverter.GetBytes((ushort)len));
            // u16 field 
            envelope.AddRange(BitConverter.GetBytes((ushort)0x0100));
            // crc 16 modbus
            envelope.AddRange(BitConverter.GetBytes(crc16((envelope.ToArray()))));


            envelope.AddRange(inner);            

            // crc32 zlib
            envelope.AddRange(crc32(inner.ToArray()));
        


            // byte[] data = new byte[] {Woop.COMMAND_BYTE, (byte)command, (byte)woop.counter};

            IBuffer buffer = envelope.ToArray().AsBuffer();
            Console.WriteLine(BitConverter.ToString(envelope.ToArray()));

            
            Console.WriteLine(woop.CMD_TO_STRAP.Uuid);
            GattCommunicationStatus result = await woop.CMD_TO_STRAP.WriteValueAsync(buffer, GattWriteOption.WriteWithResponse);
            
            if(result == GattCommunicationStatus.Success){
                Console.WriteLine("it sent over");
                woop.counter++;
                return true;
            }
            return false;
        }


        public ushort crc16(byte[] data){
            
            ushort crc = 0xFFFF;
            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];
                for (int bit = 0; bit < 8; bit++)
                    crc = (crc & 1) != 0 ? (ushort)((crc >> 1) ^ 0xA001) : (ushort)(crc >> 1);
            }
            return crc;
        }

        public byte[] crc32(byte[] array){
            return Crc32.Hash(array);
        }

        public event Action<Row>? R22Received;

        private void frame_metadata(IBuffer data){

            byte[] frame = data.ToArray();
            
            switch(frame[10]){

                case 0x01:
                    Console.WriteLine("HISTORY_START");
                    // save data
                    // start database

                break;

                case 0x02:
                    Console.WriteLine("HISTORY_END");
                    // flush
                    // echo bytes 21 - 28
                    Echo_Data(data, 21, 8);
                    dataBase.flush_to_db();

                break;

                case 0x03:
                    Console.WriteLine("HISTORY_COMPLETE");
                    // close db 
                break;
            }

        }


        private void frame_r22(IBuffer data)
        {
            byte[] frame = data.ToArray();

            // only the 112-byte HR + accel records (124 bytes on the wire)
            if (frame.Length != 124 || (frame[10] != 0x80 && frame[10] != 0x82)) return;



            uint  time = BitConverter.ToUInt32(frame, 15);   // spec 7  + 8
            int   hr   = frame[22];                          // spec 14 + 8
            float ax   = BitConverter.ToSingle(frame, 37);   // spec 37 + 8
            float ay   = BitConverter.ToSingle(frame, 41);   // spec 41 + 8
            float az   = BitConverter.ToSingle(frame, 45);   // spec 45 + 8

            var row = new Row(time, hr, ax, ay, az, frame);


            uint a = BitConverter.ToUInt32(frame, 15);

            DateTime sampleDate =
                DateTimeOffset.FromUnixTimeSeconds(a).ToLocalTime().DateTime;

            Console.WriteLine(
                //$"Raw timestamp: {a} | Sample date: {sampleDate}"
            );

            //Console.WriteLine(time + " : " + hr + " : " + ax + " : " + ay + " : " + az);        // tell anyone listening
            dataBase.add_to_buffer(row);   // turn back on when you're ready
        }



        private void Characteristic_ValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args){
            //Console.WriteLine("the value changed twin !");

            var reader = DataReader.FromBuffer(args.CharacteristicValue);
            byte[] data = new byte[reader.UnconsumedBufferLength];
            reader.ReadBytes(data);

            // check to see what type of byte
            // if type 0x31 then we want to echo because its history
            
            byte[] frame = args.CharacteristicValue.ToArray();

            byte type = frame[8];



            switch (type)
            {
                case 0x2F:
                    // r22 packet
                    frame_r22(args.CharacteristicValue);
                break;

                case 0x31:
                    // metadata 
                    frame_metadata(args.CharacteristicValue);
                break;


            }

            //Console.WriteLine("sender uuid: " + sender.Uuid + "\n" +  BitConverter.ToString(data));
        }





        
        public async Task SetStrapServices(){
            Console.WriteLine("IsPaired at setstrap time: " + woop.woop_information.Pairing.IsPaired);    
          
            // get services
            GattDeviceServicesResult result = await woop.device.GetGattServicesAsync(BluetoothCacheMode.Uncached);
        
            // if got services 
            if(result.Status == GattCommunicationStatus.Success){
                
                woop.services = result;
                Console.WriteLine("I have set the services");

                // print out services
                var services = result.Services;
                int i = 0;
                foreach (var service in services)
                {
                    Console.WriteLine(" uuid: " + service.Uuid);   
                    if (service.Uuid.ToString() == "fd4b0001-cce1-4033-93ce-002d5875f58a")
                    {
                        woop.custom_service = service;
                    }
                }
            }
            await SetStrapCharacteristics();
        }

        
        public async Task SetStrapCharacteristics(){
            GattDeviceService service = woop.custom_service;

            // SubscribeToChars
            var characteristics = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached);
            
            foreach (var characteristic in characteristics.Characteristics)
            {
                if (characteristic.Uuid.ToString() == "fd4b0002-cce1-4033-93ce-002d5875f58a"){
                    woop.CMD_TO_STRAP = characteristic;
                    Console.WriteLine("set the command to strap command");
                }
            }
        }


    }
}





            // byte flags = data[0];
            // bool is16Bit = (flags & 0x1) == 1;
            // int offset = 1;

            // //Console.WriteLine(string.Join(", ", data));
            // ushort heartRate;

            // if (is16Bit)
            // {
            //     Console.WriteLine("16 bit hr");
            //     // uses 2 bytes for HR
            //     byte a = data[1];
            //     byte b = data[2];
            //     heartRate = (UInt16)((a << 8) | b);

            //     offset += 2;
            // } else {
            //     // uses 1 byte for HR 
            //     Console.WriteLine("8 bit hr");

            //     heartRate = data[offset];
            //     offset++;
            // }

            // Console.WriteLine("HR: " + heartRate);
            // //HeartRateUpdated?.Invoke(heartRate);