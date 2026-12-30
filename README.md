# 反激电源参数计算器

输入反激开关电源的工作条件（输入电压、输出规格、开关频率、设计模式、磁芯参数等），自动计算变压器、RCD、MOS、输出二极管、输出电容、TL431 反馈、限流、OVP 和 Vcc 启动等关键器件的选型参数。

基于 **WinUI 3 / Windows App SDK** 的本地 Windows 桌面应用，左侧填参数，右侧按模块切换查看选型结果。

作者：陈逸飞  
作者主页：https://github.com/jingse06

## 下载

到 [Releases](https://github.com/jingse06/flyback-power-calculator/releases/latest) 下载：

- **单文件版**：`FlybackPowerCalculator-v2.1.1-win-x64-onefile.exe`  
  一个 exe 内含完整运行环境，首次运行会自动解压到 `%LOCALAPPDATA%\FlybackPowerCalculator\2.1.1` 并启动。适合直接发给别人。
- **文件夹版**：`FlybackPowerCalculator-v2.1.1-win-x64.zip`  
  解压后运行 `反激电源参数计算器.exe`。

两种发布包都是自包含的，不需要另外安装 .NET 运行时或 Windows App SDK。旧版本 [v1.0.0](https://github.com/jingse06/flyback-power-calculator/releases/tag/v1.0.0) 仍保留在 Releases 中。

## 更新记录

- v2.1.1：光耦驱动校核自动给出 R4 E24 标准值优化方案并支持一键应用。详见 [CHANGELOG.md](CHANGELOG.md)。
- v2.1.0：增加红色“设计不成立”强警告、可点击跳转的检查项、三个改进方案与自动推荐一键应用。详见 [CHANGELOG.md](CHANGELOG.md)。
- v2.0.0：修复输入电容容量不足、母线能量平衡无解时闪退（典型触发：50V 输出）。50V 不是唯一触发点；默认 176Vac、10µF、2A 输出时约 25V 起就会进入无解区。现在会显示“输入电容过小”的检查警告，不再崩溃。详见 [CHANGELOG.md](CHANGELOG.md)。

## 功能

- 输入保护与 EMI：保险丝、NTC、压敏电阻、整流桥、输入电解电容、X/Y 电容、放电电阻、共模电感
- 变压器：DCM / CCM 设计、反射电压、电感量、原副边匝数、辅助绕组、气隙、线径与股数、Bmax 校核
- RCD 钳位吸收：钳位电压、电容、电阻、功率、二极管耐压
- 主开关 MOSFET：耐压/电流选型、导通与开关损耗估算
- 输出整流与滤波：输出二极管、输出电解电容、纹波电流、ESR 纹波、假负载
- 反馈与控制：TL431 分压、光耦驱动、限流电阻、OVP 分压、Vcc 启动电阻/电容
- 右侧模块按钮：汇总、输入保护、变压器、RCD/MOS、输出、反馈/Vcc
- 完整 BOM 汇总和逐项计算书
- 应用图标、作者信息和 GitHub 主页

## 界面

- 左侧导航：设计输入、选型汇总、计算书、使用说明
- 设计输入页：左侧参数区可上下滚动，右侧结果区按模块切换
- 参数改动后自动重新计算

## 重新编译

只需要 **.NET 8 SDK**（或更高版本），不需要 Visual Studio：

```powershell
dotnet build FlybackWinUI3.csproj -c Release -p:Platform=x64
```

也可以直接运行 `build.ps1`。

如果本机 SDK 只安装在 `%USERPROFILE%\.dotnet8`，`build.ps1` 和 `publish.ps1` 会自动使用它。

### 可选：Visual Studio

需要 XAML 设计器或可视化调试时，可以安装 Visual Studio 2022 Community，并勾选：

- .NET 桌面开发
- WinUI 应用程序开发 / Windows App SDK 相关组件
- Windows 11 SDK

## 发布自包含版本

```powershell
dotnet publish FlybackWinUI3.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:PublishSingleFile=false -p:WindowsAppSDKSelfContained=true -o publish
```

或运行 `publish.ps1`。

### 单文件版

```powershell
.\pack-onefile.ps1
```

脚本会先发布自包含文件夹，再把它作为内嵌资源打进一个自解压 exe，输出到 `dist\FlybackPowerCalculator-v1.0.0-win-x64-onefile.exe`。

## 技术栈

- .NET 8
- WinUI 3 / Windows App SDK 2.7.2
- Microsoft.Windows.SDK.BuildTools 10.0.26100.4948
- WindowsPackageType=None（免安装 exe）
- WindowsAppSDKSelfContained=true（发布版本自带 Windows App SDK 运行时）

## 目录

- `Models/DesignInputs.cs`：输入参数
- `Models/CalcModels.cs`：计算书、BOM 数据结构
- `Services/InputCatalog.cs`：输入字段定义
- `Services/FlybackCalculator.cs`：计算核心
- `MainWindow.xaml`：界面
- `MainWindow.xaml.cs`：界面逻辑
- `Assets/app.ico`：应用图标
- `SelfExtractLauncher/`：单文件自解压启动器
- `pack-onefile.ps1`：单文件版打包脚本

## License

MIT License，见 [LICENSE](LICENSE)。
