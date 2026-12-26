using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Windows.Devices.Enumeration;

namespace woop_app
{   
    // DATA MODEL FOR THE hravg GRAPH
    public class HrAvgPoint
    {
        // Local timestamp of the heart rate sample on the selected day (00:00:00 to 23:59:59)
        public DateTime Timestamp { get; set; }

        // Heart rate value in beats per minute (BPM)
        public double Bpm { get; set; }
    }



    public partial class MainWindow : Window
    {
        public event Action<int> ui_Connect_Device;


        private ClientManager manager;
        private Woop woop;

        // Currently selected day for the hravg graph
        private DateTime selectedDate = DateTime.Today;

        // Cached points for the currently selected day (used on window resize)
        private List<HrAvgPoint> currentHrAvgPoints = new List<HrAvgPoint>();

        public MainWindow()
        {

            // setup xaml
            try
            {
                InitializeComponent();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.InnerException?.ToString() ?? ex.ToString());
                throw;
            }

            // subscribe events
            this.Closed += MainWindow_Closed;
            AppDomain.CurrentDomain.ProcessExit += MainWindow_Closed;
            AppDomain.CurrentDomain.UnhandledException += MainWindow_Closed;


            // set all instances of database, ble client and strapclient
            App myApp = (App)Application.Current;
            manager = myApp.manager;
            woop = manager.woop;

            // set starting ui
            UpdateConnectionUi(false, "Disconnected");
            LoadDay(selectedDate);
        }

        // DAY SELECTION
        #region Current Day Buttons
        private void PrevDayButton_Click(object sender, RoutedEventArgs e)
        {
            selectedDate = selectedDate.AddDays(-1);
            LoadDay(selectedDate);
        }

        private void NextDayButton_Click(object sender, RoutedEventArgs e)
        {
            // Prevent navigating into future days
            if (selectedDate.Date >= DateTime.Today)
                return;

            selectedDate = selectedDate.AddDays(1);
            LoadDay(selectedDate);
        }
        #endregion


        #region test button

        private void TestButton_Click(object sender, RoutedEventArgs e){
            

            // int[] fiveminavg = manager.dataBase.get_5_min_average(DateOnly.FromDateTime(selectedDate));
            
            // int i = 0;
            // foreach (var item in fiveminavg)
            // {
            //     Console.WriteLine(i + " 5minaverage: " + item);
            //     i++;
            // }

            // DrawHrAvgGraph(fiveminavg);
        }

        #endregion


        //  load data
        private void LoadDay(DateTime date)
        {
            bool isToday = date.Date == DateTime.Today;
            SelectedDateText.Text = isToday ? "Today" : date.ToString("ddd, MMM d");
            SelectedDateSubText.Text = date.ToString("yyyy-MM-dd");
            NextDayButton.IsEnabled = !isToday;

            // Fetch data from placeholder backend call
            currentHrAvgPoints = FetchHrAvgFromBackend(date);

            // Update average BPM readout
            if (currentHrAvgPoints != null && currentHrAvgPoints.Count > 0)
            {
                double avg = currentHrAvgPoints.Average(p => p.Bpm);
                HrAvgValueText.Text = $"{Math.Round(avg)} bpm";
                HrAvgEmptyText.Visibility = Visibility.Collapsed;
            }
            else
            {
                HrAvgValueText.Text = "-- bpm";
                HrAvgEmptyText.Visibility = Visibility.Visible;
            }

            //DrawHrAvgGraph();
        }

        
        
        #region Heart Rate Graph

        // get heart rate from backend
        private List<HrAvgPoint> FetchHrAvgFromBackend(DateTime date)
        {
            // TODO: Replace this placeholder with your real SQLite query via dataBase.
            // Returning empty list for now so the frontend compiles and runs cleanly.
            return new List<HrAvgPoint>();
        }

        private void HrAvgGraph_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            //DrawHrAvgGraph();
        }

        // get the average 5 min and turn it into an array and give it to this function

        // draw hr graph
        public void DrawHrAvgGraph(int[] fiveMinAverages)
        {
            double width = HrAvgCanvas.ActualWidth;
            double height = HrAvgCanvas.ActualHeight;

            if (width <= 0 || height <= 0)
                return;

            const double padTop = 18;
            const double padBottom = 18;
            double usableHeight = Math.Max(1, height - padTop - padBottom);

            // Position guide lines
            GuideLineTop.X1 = 0; GuideLineTop.X2 = width;
            GuideLineTop.Y1 = padTop; GuideLineTop.Y2 = padTop;

            GuideLineMid.X1 = 0; GuideLineMid.X2 = width;
            GuideLineMid.Y1 = padTop + usableHeight / 2.0;
            GuideLineMid.Y2 = padTop + usableHeight / 2.0;

            GuideLineBottom.X1 = 0; GuideLineBottom.X2 = width;
            GuideLineBottom.Y1 = height - padBottom; GuideLineBottom.Y2 = height - padBottom;

            Canvas.SetTop(HrMinLabel, height - padBottom - 14);
            Canvas.SetLeft(HrAvgEmptyText, (width - 180) / 2.0);
            Canvas.SetTop(HrAvgEmptyText, (height - 16) / 2.0);

            HrAvgPolyline.Points.Clear();

            // Collect valid (non-zero, non-NaN) samples
            if (fiveMinAverages == null || fiveMinAverages.Length == 0)
            {
                HrAvgValueText.Text = "-- bpm";
                HrAvgEmptyText.Visibility = Visibility.Visible;
                return;
            }

            var validValues = fiveMinAverages
                .Where(v => !double.IsNaN(v) && v > 0)
                .ToList();

            if (validValues.Count == 0)
            {
                HrAvgValueText.Text = "-- bpm";
                HrAvgEmptyText.Visibility = Visibility.Visible;
                return;
            }

            HrAvgEmptyText.Visibility = Visibility.Collapsed;

            // Update overall average readout
            HrAvgValueText.Text = $"{Math.Round(validValues.Average())} bpm";

            // Dynamic Y-axis bounds rounded to the nearest 5 bpm with a small margin
            double minBpm = Math.Floor((validValues.Min() - 5) / 5.0) * 5.0;
            double maxBpm = Math.Ceiling((validValues.Max() + 5) / 5.0) * 5.0;
            if (maxBpm <= minBpm) maxBpm = minBpm + 10;

            HrMinLabel.Text = minBpm.ToString("0");
            HrMaxLabel.Text = maxBpm.ToString("0");

            // Plot each valid 5-minute bucket across the full width (288 slots)
            const double totalSlots = 288.0;
            var points = new PointCollection();

            for (int i = 0; i < fiveMinAverages.Length; i++)
            {
                double bpm = fiveMinAverages[i];

                // Skip missing/future intervals (0 or NaN)
                if (double.IsNaN(bpm) || bpm <= 0)
                    continue;

                double x = (i / (totalSlots - 1)) * width;
                double normalizedY = (bpm - minBpm) / (maxBpm - minBpm);
                double y = (height - padBottom) - (normalizedY * usableHeight);

                points.Add(new Point(x, y));
            }

            HrAvgPolyline.Points = points;
        }


      
        #endregion



        #region Connect Button
        
        // onclick connect button
        private void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            ConnectButton.IsEnabled = false;
            manager.bc_new_pairable_device += ui_UpdatePairableDevices;
            manager.ScanForDevice();

            UpdateConnectionUi(false, "Scanning...", Colors.Yellow);
        }


        // update frontend list of pairable devices
        private void ui_UpdatePairableDevices(DeviceInformation newDevice)
        {
            if (!Pairable_Devices.Dispatcher.CheckAccess())
            {
                Pairable_Devices.Dispatcher.Invoke(() => ui_UpdatePairableDevices(newDevice));
                return;
            }

            Pairable_Devices.Items.Add(newDevice);
        }

        // try pairing with clicked device
        private async void Pairable_Devices_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Pairable_Devices.SelectedItem == null)
                return;

            DeviceInformation selectedDevice = (DeviceInformation)Pairable_Devices.SelectedItem;
            Pairable_Devices.IsEnabled = false;
            UpdateConnectionUi(false, "Connecting...", Colors.Yellow);

            try
            {
                bool isConnected = await manager.ConnectDevice(selectedDevice);

                if (isConnected)
                {
                    woop = manager.woop;
                    UpdateConnectionUi(true, $"Connected: {selectedDevice.Name}", Color.FromRgb(0x22, 0xC5, 0x5E));
                }
                else
                {
                    UpdateConnectionUi(false, "Failed to connect", Color.FromRgb(0xEF, 0x44, 0x44));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Connection error: " + ex.Message);
                UpdateConnectionUi(false, "Connection error", Color.FromRgb(0xEF, 0x44, 0x44));
            }
            finally
            {
                Pairable_Devices.IsEnabled = true;
                ConnectButton.IsEnabled = true;
            }
        }

        // show successful or failed connection
        private void UpdateConnectionUi(bool isConnected, string message, Color? colorOverride = null)
        {
            Color color = colorOverride ?? (isConnected
                ? Color.FromRgb(0x22, 0xC5, 0x5E)
                : Color.FromRgb(0xEF, 0x44, 0x44));

            var brush = new SolidColorBrush(color);
            StatusDot.Fill = brush;
            StatusText.Foreground = brush;
            StatusText.Text = message;

            // Show the WHOOP image when connected
            WoopImageContainer.Visibility = isConnected ? Visibility.Visible : Visibility.Collapsed;
        }

        #endregion



        #region Close window

        private void MainWindow_Closed(object sender, object args)
        {
            // TODO: Save state / stop background BLE operations
        }

        #endregion
    }
}