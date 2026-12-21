# WpfApp
# 换热站远程监控系统（WPF）

基于 WPF + MVVM 的换热站上位机监控程序，支持本地模拟与 Modbus TCP 读取。

## 技术栈
C# / .NET Framework 4.8、WPF、XAML、MVVM、LiveCharts 0.9.7、NModbus4 2.1.0

## 功能
- 工艺流程图：流量、热量、液位、压力实时显示，泵运行状态联动
- 数据可视化：流量趋势曲线、故障统计柱状图、每秒刷新的实时数据报表
- 运行模式：手动/自动，循环泵一用一备互斥，补水泵按液位阈值启停
- 故障告警：循环泵停机、低液位告警与次数统计
- 双数据源：本地模拟（默认）/ 设备读取（Modbus TCP）

## 运行
用 Visual Studio 打开 `WpfApp.slnx`，还原 NuGet 包后编译运行。
默认使用本地模拟数据，无需设备。
<img width="899" height="488" alt="image" src="https://github.com/user-attachments/assets/9ee489e8-f136-412d-8b04-a4b3a538adc5" />


## Modbus TCP 寄存器映射
从站地址 127.0.0.1，端口 502，从站 ID 1，功能码 03 读取 4 个保持寄存器：

| 地址 | 含义 | 换算 |
|---|---|---|
| 0 | 流量 | 寄存器值 ÷ 10 |
| 1 | 热量 | 寄存器值 ÷ 10 |
| 2 | 液位 | 寄存器值 ÷ 10 |
| 3 | 压力 | 寄存器值 ÷ 100 |
