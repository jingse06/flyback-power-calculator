# 更新记录

## v2.0.0

### 修复：输出电压设为 50V 时软件闪退

**现象**

输出电压输入 50V、输出电流 2A（100W），输入电解电容使用默认 10µF 时，修改参数后软件直接退出。

**原因**

- 100W 输出下 10µF 输入电解电容严重不足，母线最低电压能量平衡方程无解
- `SolveVbulkMin()` 返回 0V
- 最大占空比 `Dmax = V_OR / (Vbulk_min + V_OR)` 变成 1
- RCD 钳位计算中出现 `0/0`，产生 `NaN` / 无穷大
- 标准电阻选值 `SelNearest()` 收到 `NaN` 后数组下标越界，触发 `IndexOutOfRangeException`

**修复**

- 输入电容容量不足时，不再用 `Vbulk_min = 0` 继续计算，改用降级母线值，并增加“输入电容过小、能量平衡无解”的检查警告
- `SelGe / SelLe / SelNearest` 增加 `NaN` 和无穷大防护
- 无效情况下界面显示 `Vbulk_min = —`，状态栏显示“需检查”
- 已回归测试 `Vout = 5V / 12V / 24V / 50V`，50V 不再闪退

**涉及文件**

- `Services/FlybackCalculator.cs`
- `App.xaml.cs`
- `MainWindow.xaml.cs`

## v1.0.0

- 首个公开发布版本
- WinUI 3 桌面界面，左侧参数输入、右侧模块化选型结果
- DCM / CCM 反激变压器、RCD、MOS、输出、反馈与 Vcc 计算
- 完整 BOM 与计算书
- 自包含 win-x64 发布包
