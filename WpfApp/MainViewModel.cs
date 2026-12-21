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
using WpfApp.Models;
using WpfApp.Services;
namespace WpfApp
{
    public class MainViewModel : INotifyPropertyChanged
    {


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
        private readonly ModbusService _modbus = new ModbusService();
        private readonly SimulationService _sim = new SimulationService();
        public MainViewModel()
        {
            NowTime = DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss");
            ExitCommand = new RelayCommand(() => System.Windows.Application.Current.Shutdown());
            var timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) => UpdateData();
            timer.Start();
        }
        public ChartValues<double> FlowHistory { get; } = new ChartValues<double>();
        public ObservableCollection<ReportRow> ReportRows { get; } = new ObservableCollection<ReportRow>();
        public ChartValues<int> FaultCounts { get; } = new ChartValues<int> { 0, 0, 0 };
        private bool _lastAlarm1, _lastAlarm2, _lastLowWater;
        private string _nowTime;
        public string NowTime { get => _nowTime; set { _nowTime = value; OnPropertyChanged(); } }


        private void UpdateData()
        {
            bool circ, make;

            if (IsDevice)
            {
                // ===== 设备模式：数据来自 Modbus 从站 =====
                if (_modbus.TryRead(out double flow, out double heat, out double water, out double pressure))
                {
                    FlowNow = flow;
                    HeatNow = heat;
                    WaterLevel = Math.Round(water, 1);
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
                // ===== 模拟模式：交给 SimulationService =====
                if (IsAuto)
                {
                    Run_3 = true; Run_4 = false;             // 循环泵常开
                    if (_sim.Water >= 80) Run_1 = true;      // 水箱快满 → 开补水泵打水
                    else if (_sim.Water <= 40) Run_1 = false;
                }

                circ = Run_3 || Run_4;      // 有循环泵在转
                make = Run_1 || Run_2;      // 有补水泵在转

                SimulationResult s = _sim.Step(circ, make);
                FlowNow = s.Flow;
                HeatNow = s.Heat;
                WaterLevel = s.Water;
                Pressure = s.Pressure;

                ModbusState = "本地模拟";
            }

            // ===== 两种模式共用：故障灯、曲线、报表、能耗、统计 =====
            Alarm1 = !circ;
            Alarm2 = WaterLevel <= 15;
            FlowHistory.Add(FlowNow);
            if (FlowHistory.Count > 7) FlowHistory.RemoveAt(0);
            ReportRows.Insert(0, new ReportRow
            {
                Time = DateTime.Now.ToString("HH:mm:ss"),
                Flow = FlowNow.ToString("F1"),
                Heat = HeatNow.ToString("F1")
            });
            if (ReportRows.Count > 3) ReportRows.RemoveAt(3);
            WaterUse = make ? _sim.NextWaterUse() : 0;
            ElecUse = circ ? Math.Round(FlowNow * 3, 0) : 0;
            GasUse = Math.Round(HeatNow * 6, 0);
            if (Alarm1 && !_lastAlarm1) FaultCounts[0] += 1;
            if (Alarm2 && !_lastAlarm2) FaultCounts[1] += 1;
            if (WaterLevel <= 15 && !_lastLowWater) FaultCounts[2] += 1;
            _lastAlarm1 = Alarm1;
            _lastAlarm2 = Alarm2;
            _lastLowWater = WaterLevel <= 15;
            NowTime = DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss");
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

}
