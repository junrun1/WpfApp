using LiveCharts;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using System.Collections.ObjectModel;
using System.Net.Sockets;
using Modbus.Device;
namespace WpfApp
{
    public class MainViewModel : INotifyPropertyChanged
    {

        private readonly Random rnd = new Random();

        // ===== 开关 / 故障 =====
        private bool _run1;
        public bool Run_1
        {
            get => _run1;
            set { _run1 = value; if (value) Run_2 = false; OnPropertyChanged(); }
        }

        private bool _run2;
        public bool Run_2
        {
            get => _run2;
            set { _run2 = value; if (value) Run_1 = false; OnPropertyChanged(); }
        }

        private bool _run3;
        public bool Run_3
        {
            get => _run3;
            set { _run3 = value; if (value) Run_4 = false; OnPropertyChanged(); }
        }

        private bool _run4;
        public bool Run_4
        {
            get => _run4;
            set { _run4 = value; if (value) Run_3 = false; OnPropertyChanged(); }
        }
        private bool _alarm1; public bool Alarm1 { get => _alarm1; set { _alarm1 = value; OnPropertyChanged(); } }
        private bool _alarm2; public bool Alarm2 { get => _alarm2; set { _alarm2 = value; OnPropertyChanged(); } }
        // ===== 手动 / 自动 =====
        private bool _isAuto;
        public bool IsAuto
        {
            get => _isAuto;
            set { _isAuto = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsManual)); }
        }
        public bool IsManual
        {
            get => !_isAuto;
            set { if (value) IsAuto = false; }
        }
        // ===== 数据源：false=本地模拟，true=读 Modbus 设备 =====
        private bool _isDevice;
        public bool IsDevice
        {
            get => _isDevice;
            set { _isDevice = value; OnPropertyChanged(); }
        }
        private string _modbusState = "本地模拟";
        public string ModbusState
        {
            get => _modbusState;
            set { _modbusState = value; OnPropertyChanged(); }
        }
        // ===== 数值 =====
        private double _flowNow;
        public double FlowNow { get => _flowNow; set { _flowNow = value; OnPropertyChanged(); } }

        private double _heatNow;
        public double HeatNow { get => _heatNow; set { _heatNow = value; OnPropertyChanged(); } }

        private double _waterLevel;
        public double WaterLevel { get => _waterLevel; set { _waterLevel = value; OnPropertyChanged(); } }

        private double _pressure;
        public double Pressure { get => _pressure; set { _pressure = value; OnPropertyChanged(); } }
        private double _waterUse;
        public double WaterUse { get => _waterUse; set { _waterUse = value; OnPropertyChanged(); } }

        private double _elecUse;
        public double ElecUse { get => _elecUse; set { _elecUse = value; OnPropertyChanged(); } }

        private double _gasUse;
        public double GasUse { get => _gasUse; set { _gasUse = value; OnPropertyChanged(); } }
        public class RelayCommand : ICommand
        {
            private readonly Action _action;
            public RelayCommand(Action action) { _action = action; }
            public bool CanExecute(object p) => true;
            public void Execute(object p) => _action();
            public event EventHandler CanExecuteChanged { add { } remove { } }
        }
        public ICommand ExitCommand { get; }
        
        public MainViewModel()
        {

            _pressure = 0.4;
            NowTime = DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss");
            ExitCommand = new RelayCommand(() => System.Windows.Application.Current.Shutdown());
            var timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) => UpdateData();
            timer.Start();
        }
        private double _water = 50;
        public ChartValues<double> FlowHistory { get; } = new ChartValues<double>();
        public ObservableCollection<ReportRow> ReportRows { get; } = new ObservableCollection<ReportRow>();
        public ChartValues<int> FaultCounts { get; } = new ChartValues<int> { 0, 0, 0 };
        private bool _lastAlarm1, _lastAlarm2, _lastLowWater;
        private string _nowTime;
        public string NowTime { get => _nowTime; set { _nowTime = value; OnPropertyChanged(); } }
        private TcpClient _client;
        private ModbusIpMaster _master;

        private void EnsureMaster()
        {
            if (_master != null) return;
            _client = new TcpClient();
            _client.Connect("127.0.0.1", 502);
            _client.ReceiveTimeout = 300;
            _client.SendTimeout = 300;
            _master = ModbusIpMaster.CreateIp(_client);
        }

        private void CloseMaster()
        {
            try { _master?.Dispose(); } catch { }
            _master = null;
            try { _client?.Close(); } catch { }
            _client = null;
        }


        // 设备模式：从从站寄存器读回 4 个量，读失败返回 false
        private bool TryReadModbus(out double flow, out double heat, out double water, out double pressure)
        {
            flow = heat = water = pressure = 0;
            try
            {
                EnsureMaster();
                ushort[] regs = _master.ReadHoldingRegisters(1, 0, 4);   // 从站1，起始地址0，读4个
                flow = regs[0] / 10.0;
                heat = regs[1] / 10.0;
                water = regs[2] / 10.0;
                pressure = regs[3] / 100.0;
                return true;
            }
            catch
            {
                CloseMaster();
                return false;
            }
        }

        private void UpdateData()
        {
            bool circ, make;

            if (IsDevice)
            {
                // ===== 设备模式：数据来自 Modbus 从站 =====
                if (TryReadModbus(out double flow, out double heat, out double water, out double pressure))
                {
                    FlowNow = flow;
                    HeatNow = heat;
                    _water = water;
                    WaterLevel = Math.Round(water, 1);
                    _pressure = pressure;
                    Pressure = Math.Round(pressure, 2);
                    ModbusState = "设备已连接";
                }
                else
                {
                    ModbusState = "设备未连接";
                }

                circ = FlowNow > 0.1;      // 有流量视为循环泵在转
                make = Run_1 || Run_2;
            }
            else
            {
                // ===== 模拟模式：本地随机数 + 逻辑 =====
                if (IsAuto)
                {
                    Run_3 = true; Run_4 = false;             // 循环泵常开
                    if (_water >= 80) Run_1 = true;          // 水箱快满 → 开补水泵打水
                    else if (_water <= 40) Run_1 = false;    // 降到 40 → 停泵，让进水阀补回来
                }

                circ = Run_3 || Run_4;      // 有循环泵在转
                make = Run_1 || Run_2;      // 有补水泵在转

                if (circ)
                {
                    double flow = Math.Round(45 + rnd.NextDouble() * 10, 1);
                    double deltaT = 60 + rnd.NextDouble() * 20;
                    FlowNow = flow;
                    HeatNow = Math.Round(flow * deltaT * 0.004186, 1);
                }
                else { FlowNow = 0; HeatNow = 0; }

                if (make) _water = Math.Max(10, _water - 1.5);
                else _water = Math.Min(95, _water + 0.8);
                WaterLevel = Math.Round(_water, 1);

                _pressure += make ? 0.03 : -0.015;
                _pressure = Math.Min(0.5, Math.Max(0.3, _pressure));
                Pressure = Math.Round(_pressure, 2);

                ModbusState = "本地模拟";
            }

            // ===== 两种模式共用：故障灯、曲线、报表、能耗、统计 =====
            Alarm1 = !circ;
            Alarm2 = _water <= 15;
            FlowHistory.Add(FlowNow);
            if (FlowHistory.Count > 7) FlowHistory.RemoveAt(0);
            ReportRows.Insert(0, new ReportRow
            {
                Time = DateTime.Now.ToString("HH:mm:ss"),
                Flow = FlowNow.ToString("F1"),
                Heat = HeatNow.ToString("F1")
            });
            if (ReportRows.Count > 3) ReportRows.RemoveAt(3);
            WaterUse = make ? Math.Round(60 + rnd.NextDouble() * 40, 0) : 0;
            ElecUse = circ ? Math.Round(FlowNow * 3, 0) : 0;
            GasUse = Math.Round(HeatNow * 6, 0);
            if (Alarm1 && !_lastAlarm1) FaultCounts[0] += 1;
            if (Alarm2 && !_lastAlarm2) FaultCounts[1] += 1;
            if (_water <= 15 && !_lastLowWater) FaultCounts[2] += 1;
            _lastAlarm1 = Alarm1;
            _lastAlarm2 = Alarm2;
            _lastLowWater = _water <= 15;
            NowTime = DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss");

        }
        
        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
    public class ReportRow
    {
        public string Time { get; set; }
        public string Flow { get; set; }
        public string Heat { get; set; }
    }
}
