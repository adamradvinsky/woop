using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Data.Sqlite;

namespace woop_app
{
    public sealed record DailyStatsRow(
        long Time,
        int SleepScore,
        int Charge,
        int Strain,
        int Hrv,
        int[] HrBuckets288
    );

    // time | heartrate | acceleration | raw bytes
    public class Database
    {
        private const int BucketCount = 288;
        private const int BucketBlobBytes = BucketCount * sizeof(int);

        private readonly Lock bufferlock = new();

        private int max_buffer = 100;

        private readonly string _connString;
        private readonly string _statsConnString;


        private List<Row> buffer = new();

        // initialize databases and set values
        public Database()
        {
            string folder = Path.Combine(
                AppContext.BaseDirectory,
                "data"
            );
            Directory.CreateDirectory(folder);

            string readingsPath = Path.Combine(folder, "readings.db");
            string statsPath = Path.Combine(folder, "stats.db");

            _connString = $"Data Source={readingsPath}";
            _statsConnString = $"Data Source={statsPath}";

            Console.WriteLine("created database");
            InitializeReadingsDatabase();
            InitializeStatsDatabase();
        }


        // time
        // hr
        // ax, ay, az
        // raw bytes for reading

        private void InitializeReadingsDatabase()
        {
            using var conn = new SqliteConnection(_connString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS woop (
                    time INTEGER PRIMARY KEY,
                    hr INTEGER,
                    ax REAL,
                    ay REAL,
                    az REAL,
                    raw BLOB
                );
            ";

            cmd.ExecuteNonQuery();
            Console.WriteLine("Readings database initialized!");
        }


        // time
        // sleep score
        // charge score
        // strain score
        // hr avg 
        // hrv 
        private void InitializeStatsDatabase()
        {
            using var conn = new SqliteConnection(_statsConnString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS daily_stats (
                    time INTEGER PRIMARY KEY,
                    sleep_score INTEGER NOT NULL,
                    charge INTEGER NOT NULL,
                    strain INTEGER NOT NULL,
                    hrv INTEGER NOT NULL,
                    hr_avg BLOB NOT NULL
                );
            ";

            cmd.ExecuteNonQuery();
            Console.WriteLine("Stats database initialized!");
        }

        // public void saveStats(
        //     long time,
        //     int sleepScore,
        //     int charge,
        //     int strain,
        //     int hrv,
        //     int[] hrBuckets
        // )
        // {
        //     if (hrBuckets is null)
        //         throw new ArgumentNullException(nameof(hrBuckets));
        //     if (hrBuckets.Length != BucketCount)
        //         throw new ArgumentException($"Expected {BucketCount} buckets, got {hrBuckets.Length}.", nameof(hrBuckets));

        //     //byte[] blob = EncodeIntArray(hrBuckets);

        //     using var conn = new SqliteConnection(_statsConnString);
        //     conn.Open();

        //     using var cmd = conn.CreateCommand();
        //     cmd.CommandText = @"
        //         INSERT INTO daily_stats (time, sleep_score, charge, strain, hrv, hr_buckets)
        //         VALUES ($time, $sleep_score, $charge, $strain, $hrv, $hr_buckets)
        //         ON CONFLICT(time) DO UPDATE SET
        //             sleep_score = excluded.sleep_score,
        //             charge      = excluded.charge,
        //             strain      = excluded.strain,
        //             hrv         = excluded.hrv,
        //             hr_buckets  = excluded.hr_buckets;";

        //     cmd.Parameters.AddWithValue("$time", time);
        //     cmd.Parameters.AddWithValue("$sleep_score", sleepScore);
        //     cmd.Parameters.AddWithValue("$charge", charge);
        //     cmd.Parameters.AddWithValue("$strain", strain);
        //     cmd.Parameters.AddWithValue("$hrv", hrv);
        //     cmd.Parameters.Add("$hr_buckets", SqliteType.Blob).Value = blob;

        //     cmd.ExecuteNonQuery();
        // }

        // public DailyStatsRow? GetStats(long time)
        // {
        //     using var conn = new SqliteConnection(_statsConnString);
        //     conn.Open();

        //     using var cmd = conn.CreateCommand();
        //     cmd.CommandText = @"
        //         SELECT time, sleep_score, charge, strain, hrv, hr_buckets
        //         FROM daily_stats
        //         WHERE time = $time;";

        //     cmd.Parameters.AddWithValue("$time", time);

        //     using var reader = cmd.ExecuteReader();
        //     if (!reader.Read())
        //         return null;

        //     byte[] blob = (byte[])reader["hr_buckets"];
        //     int[] buckets = DecodeIntArray(blob);

        //     return new DailyStatsRow(
        //         Time: reader.GetInt64(0),
        //         SleepScore: reader.GetInt32(1),
        //         Charge: reader.GetInt32(2),
        //         Strain: reader.GetInt32(3),
        //         Hrv: reader.GetInt32(4),
        //         HrBuckets288: buckets
        //     );
        // }



        // add dummy phone app that streams to the database and it sends over to the main one on a pc 
        // and then it sets up the values and the phone app is basically just visual
        
        public int calculate_ChargeScore(){
            
            return -1;
        }

        public int calculate_SleepScore(){
            
            return -1;
        }

        public int calculate_StrainScore(){
            
            return -1;
        }

        public int calculate_HRV(){
            return -1;
        }


        // function that goes through the readings database and sees if there is old stuff to convert
        public void cleanup_readings(){
            
            // see if can archive a day

            long time = 0;

            // convert into sleep score
            int sleep = calculate_SleepScore();

            // convert into strain score
            int strain = calculate_StrainScore();
            
            // convert into charge score
            int charge = calculate_ChargeScore();
            
            // convert into heart rate variablity
            int hrv = calculate_HRV();

            // get the 5 min average heartrate double[]
            //int[] fiveminavg = get_5_min_average();



            //saveStats(time, sleep, charge, strain, hrv, fiveminavg);
            // adds to entry in stats database
            // deletes that days entries


        }
    





        #region sensor readings database functions
        // add to a queue that will later then be inserted
        public void add_to_buffer(Row row)
        {
            lock (bufferlock)
            {
                buffer.Add(row);
            }
        }

        // add rest charge and strain so easily can find when loading
        public void flush_to_db()
        {
            lock (bufferlock)
            {
                Console.WriteLine("flush " + DateTime.Now);
                if (buffer.Count == 0) return;

                try
                {
                    using var conn = new SqliteConnection(_connString);
                    conn.Open();
                    using var tx = conn.BeginTransaction();

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = @"INSERT OR IGNORE INTO woop (time, hr, ax, ay, az, raw)
                                        VALUES ($time, $hr, $ax, $ay, $az, $raw)";

                    var pTime = cmd.Parameters.Add("$time", SqliteType.Integer);
                    var pHr   = cmd.Parameters.Add("$hr",   SqliteType.Integer);
                    var pAx   = cmd.Parameters.Add("$ax",   SqliteType.Real);
                    var pAy   = cmd.Parameters.Add("$ay",   SqliteType.Real);
                    var pAz   = cmd.Parameters.Add("$az",   SqliteType.Real);
                    var pRaw  = cmd.Parameters.Add("$raw",  SqliteType.Blob);

                    foreach (var s in buffer)
                    {
                        pTime.Value = (long)s.time;
                        pHr.Value   = s.hr;
                        pAx.Value   = s.ax;
                        pAy.Value   = s.ay;
                        pAz.Value   = s.az;
                        pRaw.Value  = s.bytes;
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();     // nothing is saved without this line
                    buffer.Clear();  // only reached if the commit worked
                }
                catch (Exception ex)
                {
                    Console.WriteLine("db write failed: " + ex.Message);
                }
            }
        }
        #endregion


        #region ui functions
        // function to get the 5 minute average of smthn
        // for a full day its 288 ints
        public int[] get_5_min_average(DateOnly utcDay)
        {
            Console.WriteLine(utcDay);
            Console.WriteLine("5min avg");

            const long DaySeconds = 86400;
            const long BucketSeconds = 300;

            int[] arr = new int[BucketCount];

            long dayStart = new DateTimeOffset(utcDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
            long dayEnd = dayStart + DaySeconds;

            using var conn = new SqliteConnection(_connString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT
                    CAST((time - @dayStart) / @bucketSec AS INTEGER) AS bucket,
                    AVG(hr) AS avg_hr
                FROM woop
                WHERE time >= @dayStart
                  AND time <  @dayEnd
                  AND hr IS NOT NULL
                  AND hr > 0
                GROUP BY bucket
                ORDER BY bucket;";

            cmd.Parameters.AddWithValue("@dayStart", dayStart);
            cmd.Parameters.AddWithValue("@dayEnd", dayEnd);
            cmd.Parameters.AddWithValue("@bucketSec", BucketSeconds);

            Console.WriteLine("queried....");

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int bucket = reader.GetInt32(0);
                if (bucket is >= 0 and < BucketCount && !reader.IsDBNull(1))
                {
                    arr[bucket] = reader.GetInt32(1);
                }
            }

            return arr;
        }

        #endregion
    }
}