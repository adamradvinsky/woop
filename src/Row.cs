namespace woop_app
{

    
    public class Row{

        public long time;
        public int hr;
        public float ax;
        public float ay;
        public float az;
        
        public byte[] bytes;

        public Row(long time, int hr, float ax, float ay, float az, byte[] bytes){
            this.time = time;
            this.hr = hr;
            this.ax = ax;
            this.ay = ay;
            this.az = az;
            this.bytes = bytes;
        }
    }
}