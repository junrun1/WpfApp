using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WpfApp.Models;

namespace WpfApp.Services
{
    public class SimulationService
    {
        private readonly Random _rnd = new Random();
        private double _water = 50;
        private double _pressure = 0.4;

        // 给 ViewModel 读当前液位（自动模式做阈值判断用）
        public double Water => _water;

        // circ = 有循环泵在转，make = 有补水泵在转
        public SimulationResult Step(bool circ, bool make)
        {
            double flow = 0, heat = 0;
            if (circ)
            {
                flow = Math.Round(45 + _rnd.NextDouble() * 10, 1);
                double deltaT = 60 + _rnd.NextDouble() * 20;
                heat = Math.Round(flow * deltaT * 0.004186, 1);
            }

            if (make) _water = Math.Max(10, _water - 1.5);
            else _water = Math.Min(95, _water + 0.8);

            _pressure += make ? 0.03 : -0.015;
            _pressure = Math.Min(0.5, Math.Max(0.3, _pressure));

            return new SimulationResult
            {
                Flow = flow,
                Heat = heat,
                Water = Math.Round(_water, 1),
                Pressure = Math.Round(_pressure, 2)
            };
        }

        // 耗水随机值（界面“能耗排名”用）
        public double NextWaterUse() => Math.Round(60 + _rnd.NextDouble() * 40, 0);
    }
}
