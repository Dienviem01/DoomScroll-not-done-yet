using System;
using System.IO.Ports;
using System.Windows;
using OxyPlot;
using OxyPlot.Series;
using OxyPlot.Axes;
using System.Linq;
using System.Threading;
using System.Windows.Threading;

namespace DoomScroll
{
    public partial class MainWindow : Window
    {
        private SerialPort serial;
        private PlotModel plotModel;
        private LineSeries lineSeries;
        private LineSeries link1;
        private LineSeries link2;
        private LineSeries link3;

        private bool isAtInit = false;

        public MainWindow()
        {
            InitializeComponent();
            SetupPlot();
            LoadPorts();
        }

        private void LoadPorts()
        {
            cmbPorts.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            foreach (var p in ports)
                cmbPorts.Items.Add(p);
        }

        private void ComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
        }

        private void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (cmbPorts.SelectedItem == null)
            {
                MessageBox.Show("Select COM port first.");
                return;
            }

            try
            {
                serial = new SerialPort(cmbPorts.SelectedItem.ToString(), 115200);
                serial.Open();
                MessageBox.Show("Port opened.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (serial != null && serial.IsOpen)
                {
                    serial.Close();
                    MessageBox.Show("Port closed.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void btnOrig_Click(object sender, RoutedEventArgs e)
        {
            if (serial == null || !serial.IsOpen)
            {
                MessageBox.Show("Port not open.");
                return;
            }

            serial.WriteLine("#0 P1500 T1000");
            serial.WriteLine("#1 P2300 T1000");
            serial.WriteLine("#2 P1500 T1000");
            serial.WriteLine("#3 P1500 T1000");

            MessageBox.Show("Original Point command sent.");
        }

        private void btnIdle_Click(object sender, RoutedEventArgs e)
        {
            if (serial == null || !serial.IsOpen)
            {
                MessageBox.Show("Port not open.");
                return;
            }

            for (int i = 0; i <= 3; i++)
                serial.WriteLine($"#{i} P1500 T1000");

            MessageBox.Show("Idle command sent.");
        }

        private void btnBukaJepit_Click(object sender, RoutedEventArgs e)
        {
            if (serial == null || !serial.IsOpen) { MessageBox.Show("Port not open."); return; }
            serial.WriteLine("#4 P677 T1000");
        }

        private void btnTutupJepit_Click(object sender, RoutedEventArgs e)
        {
            if (serial == null || !serial.IsOpen) { MessageBox.Show("Port not open."); return; }
            serial.WriteLine("#4 P1733 T1000");
        }

        private void SetupPlot()
        {
            plotModel = new PlotModel { Title = "Robot Arm Coordinate" };

            var xAxis = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Minimum = -30,
                Maximum = 30,
                MajorStep = 5,
                MinorStep = 1,
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot,
                Title = "X"
            };
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = 0,
                Maximum = 30,
                MajorStep = 5,
                MinorStep = 1,
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot,
                Title = "Y"
            };

            plotModel.Axes.Add(xAxis);
            plotModel.Axes.Add(yAxis);

            lineSeries = new LineSeries
            {
                Color = OxyColors.Red,
                StrokeThickness = 2,
                MarkerType = MarkerType.Circle,
                MarkerSize = 3,
                MarkerFill = OxyColors.Blue
            };

            plotModel.Series.Add(lineSeries);

            link1 = new LineSeries { Color = OxyColors.Red, StrokeThickness = 3 };
            link2 = new LineSeries { Color = OxyColors.Blue, StrokeThickness = 3 };
            link3 = new LineSeries { Color = OxyColors.Green, StrokeThickness = 3 };

            plotModel.Series.Add(link1);
            plotModel.Series.Add(link2);
            plotModel.Series.Add(link3);

            plotView.Model = plotModel;
        }

        private void DrawRobot(double L1, double L2, double L3)
        {
            link1.Points.Clear();
            link2.Points.Clear();
            link3.Points.Clear();

            double x0 = 0, y0 = 0;
            double x1 = x0, y1 = y0 + L1;
            double x2 = x1, y2 = y1 + L2;
            double x3 = x2, y3 = y2 + L3;

            link1.Points.Add(new DataPoint(x0, y0));
            link1.Points.Add(new DataPoint(x1, y1));

            link2.Points.Add(new DataPoint(x1, y1));
            link2.Points.Add(new DataPoint(x2, y2));

            link3.Points.Add(new DataPoint(x2, y2));
            link3.Points.Add(new DataPoint(x3, y3));

            plotModel.InvalidatePlot(true);
        }

        private void DrawReachableArea(double a1_cm, double a2_cm, double a3_cm)
        {
            var existingArea = plotModel.Series.FirstOrDefault(s => s.Tag != null && s.Tag.ToString() == "ReachableArea");
            if (existingArea != null) plotModel.Series.Remove(existingArea);

            double L_total = a1_cm + a2_cm + a3_cm;
            var reachable = new LineSeries
            {
                Color = OxyColors.Gray,
                StrokeThickness = 1,
                LineStyle = LineStyle.Dash,
                Tag = "ReachableArea"
            };

            int steps = 100;
            for (int i = 0; i <= steps; i++)
            {
                double x = -L_total + 2 * L_total * i / steps;
                double y = Math.Sqrt(Math.Max(0, L_total * L_total - x * x));
                reachable.Points.Add(new DataPoint(x, y));
            }

            plotModel.Series.Add(reachable);
            plotModel.InvalidatePlot(true);
        }

        private void btnSendCoord_Click(object sender, RoutedEventArgs e)
        {
            if (serial == null || !serial.IsOpen) { MessageBox.Show("Port not open."); return; }

            if (!double.TryParse(txtA1.Text, out double a1_mm) ||
                !double.TryParse(txtA2.Text, out double a2_mm) ||
                !double.TryParse(txtA3.Text, out double a3_mm))
            {
                MessageBox.Show("Input must be numeric."); return;
            }

            double a1_cm = a1_mm / 10.0;
            double a2_cm = a2_mm / 10.0;
            double a3_cm = a3_mm / 10.0;

            string data = $"{a1_mm},{a2_mm},{a3_mm}";
            serial.WriteLine(data);

            DrawRobot(a1_cm, a2_cm, a3_cm);
            DrawReachableArea(a1_cm, a2_cm, a3_cm);

            MessageBox.Show("Sent & plotted.");
        }

        private void btnCalculate_Click(object sender, RoutedEventArgs e)
        {
            if (!double.TryParse(txtInitX.Text, out double initX) ||
                !double.TryParse(txtInitY.Text, out double initY) ||
                !double.TryParse(txtFinalX.Text, out double finalX) ||
                !double.TryParse(txtFinalY.Text, out double finalY) ||
                !double.TryParse(txtA1.Text, out double a1_mm) ||
                !double.TryParse(txtA2.Text, out double a2_mm) ||
                !double.TryParse(txtA3.Text, out double a3_mm))
            {
                MessageBox.Show("Input harus numeric."); return;
            }

            double L_total_cm = (a1_mm + a2_mm + a3_mm) / 10.0;
            double dist_init = Math.Sqrt(initX * initX + initY * initY);
            double dist_final = Math.Sqrt(finalX * finalX + finalY * finalY);

            string msg = $"Initial: {(dist_init <= L_total_cm ? "Reachable" : "Not reachable")}\n" +
                         $"Final: {(dist_final <= L_total_cm ? "Reachable" : "Not reachable")}";
            MessageBox.Show(msg, "Reachable Check");
        }

        private void btnRun_Click(object sender, RoutedEventArgs e)
        {
            if (!double.TryParse(txtInitX.Text, out double xInit) ||
                !double.TryParse(txtInitY.Text, out double yInit) ||
                !double.TryParse(txtFinalX.Text, out double xFinal) ||
                !double.TryParse(txtFinalY.Text, out double yFinal) ||
                !double.TryParse(txtA1.Text, out double a1_mm) ||
                !double.TryParse(txtA2.Text, out double a2_mm) ||
                !double.TryParse(txtA3.Text, out double a3_mm))
            {
                MessageBox.Show("Input harus numeric."); return;
            }

            double a1_cm = a1_mm / 10.0;
            double a2_cm = a2_mm / 10.0;
            double a3_cm = a3_mm / 10.0;

            AnimateRobotIK(xInit, yInit, xFinal, yFinal, a1_cm, a2_cm, a3_cm, 50, false);
        }

        private void btnSwipeUp_Click(object sender, RoutedEventArgs e)
        {
            if (!double.TryParse(txtInitX.Text, out double xInit) ||
                !double.TryParse(txtInitY.Text, out double yInit) ||
                !double.TryParse(txtFinalX.Text, out double xFinal) ||
                !double.TryParse(txtFinalY.Text, out double yFinal) ||
                !double.TryParse(txtA1.Text, out double a1_mm) ||
                !double.TryParse(txtA2.Text, out double a2_mm) ||
                !double.TryParse(txtA3.Text, out double a3_mm))
            {
                MessageBox.Show("Input harus numeric."); return;
            }

            double a1_cm = a1_mm / 10.0;
            double a2_cm = a2_mm / 10.0;
            double a3_cm = a3_mm / 10.0;

            // Servo1 awal 2300 jika belum di init
            if (!isAtInit && serial != null && serial.IsOpen)
            {
                serial.WriteLine("#1 P2300 T500");
                Thread.Sleep(500);
            }

            AnimateRobotIK(xInit, yInit, xFinal, yFinal, a1_cm, a2_cm, a3_cm, 50, true);
            isAtInit = true;
        }

        private void AnimateRobotIK(double xInit, double yInit, double xFinal, double yFinal,
                            double L1, double L2, double L3, int steps = 50, bool realServo = false)
        {
            if (!SolveIK(xInit, yInit, L1, L2, L3, out double theta1Init, out double theta2Init, out double theta3Init))
            { MessageBox.Show("Initial position not reachable"); return; }

            if (!SolveIK(xFinal, yFinal, L1, L2, L3, out double theta1Final, out double theta2Final, out double theta3Final))
            { MessageBox.Show("Final position not reachable"); return; }

            for (int i = 0; i <= steps; i++)
            {
                double t = (double)i / steps;
                double theta1 = theta1Init + (theta1Final - theta1Init) * t;
                double theta2 = theta2Init + (theta2Final - theta2Init) * t;
                double theta3 = theta3Init + (theta3Final - theta3Init) * t;

                ForwardKinematics(theta1, theta2, theta3, L1, L2, L3,
                                  out double x1, out double y1,
                                  out double x2, out double y2,
                                  out double x3, out double y3);

                link1.Points.Clear();
                link2.Points.Clear();
                link3.Points.Clear();
                link1.Points.Add(new DataPoint(0, 0));
                link1.Points.Add(new DataPoint(x1, y1));
                link2.Points.Add(new DataPoint(x1, y1));
                link2.Points.Add(new DataPoint(x2, y2));
                link3.Points.Add(new DataPoint(x2, y2));
                link3.Points.Add(new DataPoint(x3, y3));
                plotModel.InvalidatePlot(true);
                Dispatcher.Invoke(DispatcherPriority.Background, new Action(delegate { }));
                Thread.Sleep(20);

                if (realServo && serial != null && serial.IsOpen)
                {
                    int pulse1 = (int)(2360); // servo1 pulse saat bergerak
                    int pulse2 = (int)(1500 + theta2 * 100);
                    int pulse3 = (int)(1500 + theta3 * 100);
                    serial.WriteLine($"#1 P{pulse1} T20");
                    serial.WriteLine($"#2 P{pulse2} T20");
                    serial.WriteLine($"#3 P{pulse3} T20");
                }
            }

            if (realServo && serial != null && serial.IsOpen)
            {
                serial.WriteLine("#1 P2300 T500"); // servo1 kembali ke 2300
            }
        }

        private bool SolveIK(double xTarget, double yTarget, double L1, double L2, double L3,
                     out double theta1, out double theta2, out double theta3)
        {
            theta1 = theta2 = theta3 = 0;

            double totalLength = L1 + L2 + L3;
            if (yTarget < 0 || yTarget > totalLength)
                return false;

            theta2 = Math.PI / 2;

            double y2 = Math.Min(L2, yTarget);
            double remY = yTarget - y2;
            if (remY < 0) remY = 0;

            theta1 = Math.Atan2(y2, L1);
            theta3 = Math.Atan2(remY, L3);

            return true;
        }

        private void ForwardKinematics(double theta1, double theta2, double theta3,
                                       double L1, double L2, double L3,
                                       out double x1, out double y1,
                                       out double x2, out double y2,
                                       out double x3, out double y3)
        {
            x1 = L1 * Math.Cos(theta1);
            y1 = L1 * Math.Sin(theta1);

            x2 = x1 + L2 * Math.Cos(theta1 + theta2);
            y2 = y1 + L2 * Math.Sin(theta1 + theta2);

            x3 = x2 + L3 * Math.Cos(theta1 + theta2 + theta3);
            y3 = y2 + L3 * Math.Sin(theta1 + theta2 + theta3);
        }

        private void btnLike_Click(object sender, RoutedEventArgs e) { MessageBox.Show("Like clicked"); }
        private void btnRepost_Click(object sender, RoutedEventArgs e) { MessageBox.Show("Repost clicked"); }

        private void btnSwipeDown_Click(object sender, RoutedEventArgs e) { MessageBox.Show("Swipe Down clicked"); }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            lineSeries.Points.Clear();
            plotModel.InvalidatePlot(true);
        }

        private void btnAddPoint_Click(object sender, RoutedEventArgs e)
        {
            Random rand = new Random();
            double x = rand.Next(-30, 31);
            double y = rand.Next(0, 31);

            lineSeries.Points.Add(new DataPoint(x, y));
            plotModel.InvalidatePlot(true);
        }
    }
}
