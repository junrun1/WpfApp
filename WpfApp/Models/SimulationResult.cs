using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp.Models
{
    public class SimulationResult
    {
        public double Flow { get; set; }
        public double Heat { get; set; }
        public double Water { get; set; }
        public double Pressure { get; set; }
    }
}
