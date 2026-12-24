
using Microsoft.Data.Sqlite;
using System.IO;
using System.Threading;

namespace woop_app {
    
    // time | heartrate | acceleration | raw bytes
    public class Database : IDisposable{


        private readonly Lock bufferlock = new();

        private int max_buffer = 100;

        private readonly string _connString;

        private readonly Timer _flushTimer;
        private const int FLUSH_INTERVAL_MS = 5000;

        
        private List<Row> buffer = new();


        // initialize data base and set values
        public Database()
        {
            string folder = Path.Combine(
                AppContext.BaseDirectory,
                "data"
            );
            Directory.CreateDirectory(folder);

            string path = Path.Combine(folder, "woop.db");

            _connString = $"Data Source={path}";

            Console.WriteLine("created database");
            InitializeDatabase();
        }


        private void InitializeDatabase()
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

            Console.WriteLine("Database initialized!");
        }



        // add to a queue that will later then be inserted 
        public void add_to_buffer(Row row){

            lock( bufferlock ) {
                buffer.Add(row);

                // if(buffer.Count() > max_buffer)
                //     flush_to_db();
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
                        pHr.Value = s.hr;
                        pAx.Value = s.ax;
                        pAy.Value = s.ay;
                        pAz.Value = s.az;
                        pRaw.Value = s.bytes;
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


        public void Dispose()
        {
            //flush_to_db();
            // Write any remaining samples
            //Flush();
        }
    }
}