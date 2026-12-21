using Modbus.Device;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
namespace WpfApp.Services
{
    public class ModbusService
    {
        private TcpClient _client;
        private ModbusIpMaster _master;

        // 从从站寄存器读回 4 个量，读失败返回 false
        public bool TryRead(out double flow, out double heat, out double water, out double pressure)
        {
            flow = heat = water = pressure = 0;
            try
            {
                EnsureOpen();
                ushort[] regs = _master.ReadHoldingRegisters(1, 0, 4);   // 从站1，起始地址0，读4个
                flow = regs[0] / 10.0;
                heat = regs[1] / 10.0;
                water = regs[2] / 10.0;
                pressure = regs[3] / 100.0;
                return true;
            }
            catch
            {
                Close();
                return false;
            }
        }

        private void EnsureOpen()
        {
            if (_master != null) return;
            _client = new TcpClient();
            _client.Connect("127.0.0.1", 502);
            _client.ReceiveTimeout = 300;
            _client.SendTimeout = 300;
            _master = ModbusIpMaster.CreateIp(_client);
        }

        public void Close()
        {
            try { _master?.Dispose(); } catch { }
            _master = null;
            try { _client?.Close(); } catch { }
            _client = null;
        }
    }
}
