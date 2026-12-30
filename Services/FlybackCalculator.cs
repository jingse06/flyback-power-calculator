using System.Globalization;
using FlybackWinUI3.Models;

namespace FlybackWinUI3.Services;

public static class FlybackCalculator
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly double[] E24 = BuildE24();

    private static readonly double[] CE6 =
    {
        1, 1.5, 2.2, 3.3, 4.7, 6.8,
        10, 15, 22, 33, 47, 68,
        100, 150, 220, 330, 470, 680,
        1000, 1500, 2200, 3300, 4700, 6800,
        10000
    };

    private static readonly double[] CNF =
        { 0.1, 0.15, 0.22, 0.33, 0.47, 0.68, 1, 1.5, 2.2, 3.3, 4.7, 6.8, 10, 15, 22, 33, 47, 68, 100 };
    private static readonly double[] FUSE =
        { 0.1, 0.125, 0.16, 0.2, 0.25, 0.315, 0.4, 0.5, 0.63, 0.8, 1, 1.25, 1.6, 2, 2.5, 3.15, 4, 5, 6.3, 8, 10, 12.5, 15, 20, 25, 30, 32, 40 };
    private static readonly double[] MOV =
        { 200, 220, 240, 270, 300, 330, 360, 390, 430, 470, 510, 560, 620, 680, 750, 820, 910, 1000, 1100, 1200 };
    private static readonly double[] MOSV =
        { 200, 250, 400, 500, 600, 650, 700, 800, 900, 1000, 1200, 1500, 1700 };
    private static readonly double[] MOSI =
        { 0.5, 1, 1.5, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 30, 50, 75, 100 };
    private static readonly double[] DIODEV =
        { 20, 30, 40, 45, 50, 60, 80, 100, 150, 200, 300, 400, 500, 600, 650, 800, 1000, 1200 };
    private static readonly double[] DIODEI = { 0.5, 1, 2, 3, 5, 8, 10, 15, 20, 30, 50 };
    private static readonly double[] BRIDGEV = { 100, 200, 400, 600, 800, 1000, 1200, 1500, 2000 };
    private static readonly double[] BRIDGEI = { 0.5, 1, 1.5, 2, 3, 4, 5, 6, 8, 10, 15, 20, 25, 30, 40, 50 };
    private static readonly double[] CAPV =
        { 6.3, 10, 16, 25, 35, 50, 63, 80, 100, 160, 200, 250, 315, 400, 450, 500, 550, 600 };
    private static readonly double[] NTC = { 1, 2, 3, 4, 5, 6, 8, 10, 15, 20, 22, 30, 33, 47, 50, 60, 80, 100 };
    private static readonly double[] PRES = { 0.062, 0.1, 0.125, 0.25, 0.5, 1, 2, 3, 5, 10, 20, 50, 100 };

    private static double[] BuildE24()
    {
        double[] basev = { 1.0, 1.1, 1.2, 1.3, 1.5, 1.6, 1.8, 2.0, 2.2, 2.4, 2.7, 3.0, 3.3, 3.6, 3.9, 4.3, 4.7, 5.1, 5.6, 6.2, 6.8, 7.5, 8.2, 9.1 };
        var list = new List<double>();
        for (int dec = 0; dec <= 7; dec++)
        {
            double mult = Math.Pow(10, dec - 1);
            foreach (var b in basev) list.Add(Math.Round(b * mult, 6));
        }
        list.Add(10_000_000);
        return list.OrderBy(v => v).ToArray();
    }

    private static double SelGe(double x, double[] a)
    {
        if (double.IsNaN(x)) return a[0];
        if (x <= a[0]) return a[0];
        int i = Array.BinarySearch(a, x);
        if (i >= 0) return a[i];
        i = ~i;
        return i < a.Length ? a[i] : a[^1];
    }

    private static double SelLe(double x, double[] a)
    {
        if (double.IsNaN(x)) return a[0];
        if (x <= a[0]) return a[0];
        int i = Array.BinarySearch(a, x);
        if (i >= 0) return a[i];
        i = ~i;
        return i <= 0 ? a[0] : a[i - 1];
    }

    private static double SelNearest(double x, double[] a)
    {
        if (double.IsNaN(x)) return a[0];
        if (double.IsPositiveInfinity(x)) return a[^1];
        if (double.IsNegativeInfinity(x)) return a[0];
        if (x <= a[0]) return a[0];
        int i = Array.BinarySearch(a, x);
        if (i >= 0) return a[i];
        i = ~i;
        if (i >= a.Length) return a[^1];
        double lo = a[i - 1], hi = a[i];
        return (x - lo) <= (hi - x) ? lo : hi;
    }

    private static string F(double v, string fmt = "0.###") =>
        double.IsNaN(v) || double.IsInfinity(v) ? "—" : v.ToString(fmt, Inv);

    private static double SolveVbulkMin(double vmax, double cActualF, double pin, double thalf)
    {
        double cmin = pin * thalf / (vmax * vmax);
        if (cActualF <= cmin) return 0;
        double lo = 0, hi = vmax * 0.999999;
        for (int i = 0; i < 80; i++)
        {
            double mid = (lo + hi) / 2;
            double t1 = (thalf / Math.PI) * Math.Acos(Math.Clamp(mid / vmax, -1, 1));
            double ccalc = 2 * pin * (thalf - t1) / (vmax * vmax - mid * mid);
            if (ccalc - cActualF < 0) lo = mid; else hi = mid;
        }
        return (lo + hi) / 2;
    }

    public static CalcResult Calculate(DesignInputs x)
    {
        var r = new CalcResult();
        var warnings = r.Warnings;
        var sections = r.Sections;
        CalcSection? cur = null;

        void Section(string title)
        {
            cur = new CalcSection { Title = title };
            sections.Add(cur);
        }

        void Add(string name, string sym, double value, string unit, string note = "", string fmt = "0.###")
        {
            cur!.Rows.Add(new CalcRow(name, sym, F(value, fmt), unit, note));
        }

        void AddText(string name, string sym, string value, string unit, string note = "")
        {
            cur!.Rows.Add(new CalcRow(name, sym, value, unit, note));
        }

        void Check(string name, string sym, bool ok, string note = "")
        {
            cur!.Rows.Add(new CalcRow(name, sym, ok ? "满足" : "⚠ 需检查", "—", note));
            if (!ok) warnings.Add($"{name}：{note}");
        }

        bool dcm = string.Equals(x.Mode, "DCM", StringComparison.OrdinalIgnoreCase);
        double pout = x.Vout * x.Iout;
        double pin = pout / x.Eta;
        double fs = x.FsKHz * 1000;
        double thalf = 1.0 / (2 * x.FLine);

        // ---------------- 0 基本参数与输入母线 ----------------
        Section("0 · 基本参数与输入母线");
        double vpkMin = Math.Sqrt(2) * x.VacMin;
        double vpkMax = Math.Sqrt(2) * x.VacMax;
        double vmaxCap = vpkMin - x.VfBridge;
        double vbulkMax = vpkMax - x.VfBridge;
        double cmin = pin * thalf / (vmaxCap * vmaxCap) * 1e6;
        double t1Target = x.VminTarget >= vmaxCap
            ? 0
            : (thalf / Math.PI) * Math.Acos(x.VminTarget / vmaxCap);
        double cbulkReq = x.VminTarget >= vmaxCap
            ? double.NaN
            : 2 * pin * (thalf - t1Target) / (vmaxCap * vmaxCap - x.VminTarget * x.VminTarget) * 1e6;
        double cbulkSel = SelGe(cbulkReq, CE6);
        double vbulkMinRaw = SolveVbulkMin(vmaxCap, x.Cbulk * 1e-6, pin, thalf);
        bool vbulkMinValid = vbulkMinRaw > 0.5;
        // 电容过小时能量平衡无解；计算用降级母线值，并单独报错，避免占空比变成 1 后产生 NaN。
        double vbulkMin = vbulkMinValid ? vbulkMinRaw : Math.Max(1.0, vmaxCap * 0.2);
        double cbulkVReq = x.Kcb * vpkMax;
        double cbulkVSel = SelGe(cbulkVReq, CAPV);
        double cbulkEnergy = 0.5 * x.Cbulk * 1e-6 * vpkMax * vpkMax;
        double dmax = x.Vor / (vbulkMin + x.Vor);
        double dmin = x.Vor / (vbulkMax + x.Vor);
        double n = x.Vor / (x.Vout + x.VfOut);

        AddText("设计模式", "MODE", x.Mode, "—", "DCM/CCM");
        Add("输出功率", "Po = Vo·Io", pout, "W", "由输入自动计算", "0.000");
        Add("输入功率", "Pin = Po/η", pin, "W", "含效率假设", "0.000");
        Add("开关频率", "f_s", fs, "Hz", "kHz 换算", "0");
        Add("半波周期", "T = 1/(2·f_line)", thalf, "s", "50Hz 时 10ms", "0.00000");
        Add("最低输入峰值", "Vac_min·√2", vpkMin, "V");
        Add("最高输入峰值", "Vac_max·√2", vpkMax, "V");
        Add("低线母线峰值", "Vmax_cap = √2·Vac_min-Vf_bridge", vmaxCap, "V");
        Add("高线母线电压", "Vbulk_max = √2·Vac_max-Vf_bridge", vbulkMax, "V");
        Add("理论最小可行电容", "C_min=Pin·T/Vmax_cap²", cmin, "µF", "低于此值能量平衡无解");
        Add("达到目标 Vmin 所需电容", "C=2·Pin·(T-t1)/(Vmax²-Vmin²)", cbulkReq, "µF", "按目标最低母线电压反算");
        Add("输入电容推荐标准值", "向上取 E6", cbulkSel, "µF", "电解电容");
        Add("输入电容实际选用", "C_bulk", x.Cbulk, "µF");
        Add("实际母线最低电压", "由 C_bulk 迭代求解", vbulkMinValid ? vbulkMinRaw : double.NaN, "V", "二分法求能量平衡方程");
        Check("电容容量校核", "C_actual ≥ C_required?", x.Cbulk >= cbulkReq, "低于目标时需增大输入电解电容");
        Check("最低母线校核", "Vbulk_min_actual ≥ target?", vbulkMinValid && vbulkMinRaw >= x.VminTarget, "低于目标时需增大输入电解电容");
        Check("母线最低电压有效性", "C_actual > C_min?", vbulkMinValid, "输入电容过小，能量平衡无解；请增大 C_bulk 或降低输出功率");
        Add("输入电容耐压要求", "k_Cbulk·Vac_max·√2", cbulkVReq, "V");
        Add("输入电容推荐耐压", "向上取标准耐压", cbulkVSel, "V");
        Add("输入电容储能", "E=0.5·C·Vpk_max²", cbulkEnergy, "J", "用于 NTC 冲击能量");
        Add("最大占空比", "Dmax=V_OR/(Vbulk_min+V_OR)", dmax, "—", "", "0.0000");
        Add("最小占空比", "Dmin=V_OR/(Vbulk_max+V_OR)", dmin, "—", "", "0.0000");
        Add("变压器匝比", "n=V_OR/(Vo+Vf)", n, "—", "Np/Ns 设计值", "0.000");

        // ---------------- 1 输入保险丝 ----------------
        Section("1 · 输入保险丝");
        double iFuse = 2 * pout / (x.Eta * vbulkMin * 0.6);
        double iFuseSel = SelGe(iFuse, FUSE);
        double fuseVReq = x.VacMax <= 125 ? 125 : x.VacMax <= 250 ? 250 : 300;
        double iInrush = vpkMax / x.Rntc;
        double fuseIt = 0.5 * Math.Pow(vpkMax / x.Rntc, 2) * x.Rntc * x.Cbulk * 1e-6 * Math.Log(10);
        double fuseItReq = fuseIt * 1.5;
        Add("保险丝理论电流", "I_fuse=2·Po/(η·Vbulk_min·0.6)", iFuse, "A", "", "0.0000");
        Add("保险丝推荐额定电流", "向上取标准值", iFuseSel, "A", "选慢断/延时型", "0.000");
        Add("保险丝耐压", "按最高输入取标准电压", fuseVReq, "VAC", "264Vac 选 300VAC", "0.0");
        Add("冲击电流峰值", "I=Vpk_max/R_NTC25", iInrush, "A", "最高输入冷态 NTC 限流", "0.0");
        Check("冲击电流校核", "I_inrush ≤ I_limit?", iInrush <= x.IInrushMax, "冲击电流超过允许值");
        Add("冲击 I²t 估算", "I²t≈0.5·(Vmax/R)²·R·C·ln10", fuseIt, "A²s", "", "0.0000");
        Add("保险丝 I²t 要求", "≥1.5×冲击 I²t", fuseItReq, "A²s", "", "0.0000");
        AddText("保险丝选型建议", "—", $"{F(iFuseSel, "0.00")}A / 慢断 / ≥{F(fuseVReq, "0")}VAC / I²t≥{F(fuseItReq, "0.00")}A²s", "—");

        // ---------------- 2 NTC ----------------
        Section("2 · NTC 热敏电阻");
        double ntcEnergy = cbulkEnergy;
        double ntcRmin = vpkMax / x.IInrushMax;
        double ntcSteady = pout / (x.Eta * vbulkMin);
        double ntcR25Sel = SelGe(ntcRmin, NTC);
        double ntcRhot = x.Rntc * Math.Exp(x.Bntc * (1.0 / (273.15 + x.Tb) - 1.0 / 298.15));
        double ntcPhot = ntcSteady * ntcSteady * ntcRhot;
        Add("冲击能量", "E=0.5·C_bulk·Vpk_max²", ntcEnergy, "J");
        Add("所需最小冷态阻值", "R25≥Vpk_max/I_inrush_max", ntcRmin, "Ω");
        Add("NTC 稳态电流", "I_ss=Po/(η·Vbulk_min)", ntcSteady, "A", "", "0.000");
        Add("推荐 R25 标准值", "向上取 NTC R25", ntcR25Sel, "Ω", "按能量/电流选直径", "0.0");
        Add("热态阻值", "Rt=R25·exp(B(1/Tb-1/298.15))", ntcRhot, "Ω");
        Add("热态损耗", "P=I_ss²·Rt", ntcPhot, "W", "", "0.000");
        Check("NTC 阻值校核", "R25 ≥ Rmin?", x.Rntc >= ntcRmin, "NTC 冷态阻值偏小");
        AddText("NTC 选型建议", "—", $"R25≥{F(ntcRmin, "0.0")}Ω（B={F(x.Bntc, "0")}K），能量≥{F(ntcEnergy * 1.5, "0.00")}J，稳态≥{F(ntcSteady * 1.5, "0.00")}A；按能量/电流选直径", "—");

        // ---------------- 3 MOV ----------------
        Section("3 · 压敏电阻 MOV");
        double vpNom = Math.Sqrt(2) * x.VacNom;
        double v1ma1 = 1.5 * vpNom;
        double v1ma2 = 2.2 * x.VacNom;
        double v1ma3 = x.A1Mov * x.VacNom * Math.Sqrt(2) / (x.B1Mov * x.C1Mov);
        double v1maSel = SelNearest(v1ma3, MOV);
        Add("额定输入峰值", "Vp=Vac_nom·√2", vpNom, "V");
        Add("按峰值估算", "V1mA ≥ 1.5·Vp", v1ma1, "V");
        Add("按交流有效值估算", "V1mA ≥ 2.2·Vac_nom", v1ma2, "V");
        Add("综合估算", "V1mA3=a1·Vac_nom·√2/(b1·c1)", v1ma3, "V");
        Add("压敏推荐 V1mA", "最接近标准值", v1maSel, "V", "1mA 直流测试电压", "0");
        Check("压敏电压校核", "V1mA ≥ 1.5·Vp?", v1maSel >= v1ma1, "压敏电压偏低");
        AddText("压敏选型建议", "—", $"{F(v1maSel, "0")}V (1mA)，ø10 或 ø14；如 {(v1maSel == 470 ? "471" : F(v1maSel, "0"))}KD10/KD14", "—");

        // ---------------- 4 整流桥 ----------------
        Section("4 · 输入整流桥");
        double iInAvg = pin / vbulkMin;
        double iBridgeReq = iInAvg * x.JBridge * x.KBridge;
        double vBridgeReq = Math.Max(x.KVbridge * vpkMax, x.VclampMov);
        double iBridgeSel = SelGe(iBridgeReq, BRIDGEI);
        double vBridgeSel = SelGe(vBridgeReq, BRIDGEV);
        Add("输入平均电流", "I_avg≈Pin/Vbulk_min", iInAvg, "A", "", "0.0000");
        Add("整流桥电流要求", "I_BRG=I_avg·j·k", iBridgeReq, "A", "", "0.0000");
        Add("整流桥耐压要求", "max(k·√2·Vac_max, Vclamp_MOV)", vBridgeReq, "V", "", "0.0");
        Add("推荐整流桥电流", "向上取标准值", iBridgeSel, "A", "", "0.00");
        Add("推荐整流桥耐压", "向上取标准值", vBridgeSel, "V", "", "0");
        AddText("整流桥选型建议", "—", $"{F(vBridgeSel, "0")}V / {F(iBridgeSel, "0.0")}A 以上；小电流常用 MB10F(1A/1000V)", "—");

        // ---------------- 5 X 电容放电 ----------------
        Section("5 · X 电容放电电阻");
        double cxTotal = x.CxEach * x.Ncx;
        double rDischMax = x.TDis / (cxTotal * 1e-6 * Math.Log(1 / x.RDis));
        double rDischSel = SelLe(rDischMax, E24);
        double rcActual = rDischSel * cxTotal * 1e-6;
        double pDisch = x.VacMax * x.VacMax / rDischSel;
        int bleedN = (int)Math.Max(1, Math.Ceiling(vpkMax / 200));
        double bleedEachLimit = rDischSel / bleedN;
        double bleedEach = SelLe(bleedEachLimit, E24);
        double bleedTotal = bleedN * bleedEach;
        double rcActual2 = bleedTotal * cxTotal * 1e-6;
        double pBleedRating = Math.Max(2 * pDisch, 0.25);
        double pBleedEach = pBleedRating / bleedN;
        Add("X 电容总容量", "C_X_total=C_X×n_CX", cxTotal, "µF", "", "0.0000");
        Add("放电电阻上限", "R≤t/(-C·ln(Vt/V0))", rDischMax, "Ω", "", "0.000");
        Add("推荐放电电阻（总）", "向下取 E24", rDischSel, "Ω", "", "0");
        Add("实际 RC 时间常数", "R_sel·C_X_total", rcActual, "s", "", "0.000");
        Add("建议串联只数", "n≥Vpk_max/200V", bleedN, "只", "", "0");
        Add("每只电阻推荐值", "向下取 E24", bleedEach, "Ω", "", "0");
        Add("串联总阻值", "n×R_each", bleedTotal, "Ω", "", "0");
        Add("实际 RC（串联）", "R_total·C_X_total", rcActual2, "s", "", "0.000");
        Add("每只电阻功率要求", "≥2×P_disch/n，且≥0.125W", pBleedEach, "W", "", "0.000");
        Check("RC 校核", "RC≤t_dis?", rcActual2 <= x.TDis, "放电时间超过目标");
        AddText("放电电阻建议", "—", $"{bleedN}×{F(bleedEach, "0")}Ω/{F(pBleedEach, "0.000")}W 串联（总{F(bleedTotal, "0")}Ω，RC≈{F(rcActual2, "0.00")}s）", "—");

        // ---------------- 6 EMI ----------------
        Section("6 · EMI 滤波器参数核算");
        double cyTotal = x.CyEach * x.Ncy;
        double iLeak = 2 * Math.PI * x.FLine * x.VacNom * cyTotal * 1e-12 * 1000;
        double fcCm = 1 / (2 * Math.PI * Math.Sqrt(x.Lcm * 1e-3 * cyTotal * 1e-12)) / 1000;
        double fcDm = 1 / (2 * Math.PI * Math.Sqrt(x.Ldm * 1e-6 * cxTotal * 1e-6)) / 1000;
        double lineI = pin / x.VacMin;
        double lcmIrate = 2 * lineI;
        Add("Y 电容总等效容量", "C_Y_total=C_Y×n_CY", cyTotal, "pF", "", "0.0");
        Add("对地漏电流", "I_leak=2π·f·Vac_nom·C_Y_total", iLeak, "mA", "", "0.000");
        Check("漏电流校核", "I_leak≤limit?", iLeak <= x.ILeakLimit, "减小 CY 或调整接法");
        Add("共模转折频率", "f_c=1/(2π√(L_CM·C_Y_total))", fcCm, "kHz", "", "0.0");
        Add("差模转折频率", "f_c=1/(2π√(L_DM·C_X_total))", fcDm, "kHz", "", "0.0");
        Add("共模电感额定电流要求", "≥2×Pin/Vac_min", lcmIrate, "A", "", "0.000");
        AddText("EMI 滤波器建议", "—", $"L_CM={F(x.Lcm)}mH/{F(lcmIrate, "0.00")}A以上；C_X={F(x.CxEach)}µF×{F(x.Ncx, "0")}（X2）；C_Y={F(x.CyEach)}pF×{F(x.Ncy, "0")}（Y1）", "—");

        // ---------------- 7 变压器 ----------------
        Section("7 · 变压器设计");
        double lpDcm = Math.Pow(vbulkMin * dmax, 2) / (2 * pin * fs) * 1000;
        double lpCcm = Math.Pow(vbulkMax * dmin, 2) / (2 * pin * fs) * 1000;
        double lpMh = dcm ? lpDcm : lpCcm;
        double lp = lpMh / 1000;
        double iAvgOn = pin / (vbulkMin * dmax);
        double ipDcm = 2 * pin / (vbulkMin * dmax);
        double ipCcm = iAvgOn + vbulkMin * dmax / (2 * lp * fs);
        double ivCcm = iAvgOn - vbulkMin * dmax / (2 * lp * fs);
        double ipPeak = dcm ? ipDcm : ipCcm;
        double ivValley = dcm ? 0 : Math.Max(0, ivCcm);
        double kCcm = ivValley > 0 ? ipPeak / ivValley : 999;
        double isp = n * ipPeak;
        double isv = n * ivValley;
        double irmsPDcm = ipPeak * Math.Sqrt(dmax / 3);
        double irmsPCcm = Math.Sqrt((ipPeak * ipPeak + ipPeak * ivValley + ivValley * ivValley) * dmax / 3);
        double irmsP = dcm ? irmsPDcm : irmsPCcm;
        double irmsSDcm = isp * Math.Sqrt((1 - dmax) / 3);
        double irmsSCcm = Math.Sqrt((isp * isp + isp * isv + isv * isv) * (1 - dmax) / 3);
        double irmsS = dcm ? irmsSDcm : irmsSCcm;
        double npCalc = lp * ipPeak / (x.Ae * 1e-6 * x.Bmax);
        double nsCalc = npCalc / n;
        int nsSel = (int)Math.Max(1, Math.Ceiling(nsCalc));
        int npSel = (int)Math.Max(1, Math.Round(nsSel * n, MidpointRounding.AwayFromZero));
        double nActual = (double)npSel / nsSel;
        double vorActual = nActual * (x.Vout + x.VfOut);
        double bmaxActual = lp * ipPeak / (npSel * x.Ae * 1e-6);
        double lgMm = 4 * Math.PI * 1e-7 * npSel * npSel * x.Ae * 1e-6 / lp * 1000;
        double np2Calc = (x.Vcc + x.VdAux) * nsSel / (x.Vout + x.VfOut);
        int np2Sel = (int)Math.Max(1, Math.Round(np2Calc, MidpointRounding.AwayFromZero));
        double wireDP = Math.Sqrt(4 * (irmsP / x.Jcur) / Math.PI);
        double wireDS = Math.Sqrt(4 * (irmsS / x.Jcur) / Math.PI);
        double wireDAux = Math.Sqrt(4 * (x.IccQ * 1e-3 / x.Jcur) / Math.PI);
        double skin = 66 / Math.Sqrt(fs);
        double strandMax = x.KSkin * skin;
        double dPUse = Math.Min(wireDP, strandMax);
        int nPStrands = (int)Math.Max(1, Math.Ceiling(Math.Pow(wireDP / dPUse, 2)));
        double dSUse = Math.Min(wireDS, strandMax);
        int nSStrands = (int)Math.Max(1, Math.Ceiling(Math.Pow(wireDS / dSUse, 2)));
        double pinCalc = 0.5 * lp * (ipPeak * ipPeak - ivValley * ivValley) * fs;

        Add("DCM 临界电感", "Lp=(Vmin·Dmax)²/(2·Pin·fs)", lpDcm, "mH");
        Add("CCM 设计电感", "Lp=(Vmax·Dmin)²/(2·Pin·fs)", lpCcm, "mH");
        Add("设计电感量", "按模式选择", lpMh, "mH", "最终以气隙调整", "0.000");
        Add("导通期间平均输入电流", "Pin/(Vmin·Dmax)", iAvgOn, "A", "", "0.0000");
        Add("DCM 原边峰值电流", "Ip=2·Pin/(Vmin·Dmax)", ipDcm, "A", "", "0.0000");
        Add("CCM 原边峰值电流", "Ip=Pin/(Vmin·Dmax)+Vmin·Dmax/(2Lpfs)", ipCcm, "A", "", "0.0000");
        Add("CCM 原边谷值电流", "Iv=Pin/(Vmin·Dmax)-Vmin·Dmax/(2Lpfs)", ivCcm, "A", "", "0.0000");
        Add("原边峰值电流", "Ip_peak", ipPeak, "A", "用于 MOS、限流、RCD", "0.0000");
        Add("原边谷值电流", "Iv_valley", ivValley, "A", "", "0.0000");
        Add("CCM 电流连续度", "K=Ip/Iv", kCcm, "—", "", "0.00");
        Add("副边峰值电流", "Isp=n·Ip_peak", isp, "A", "", "0.0000");
        Add("副边谷值电流", "Isv=n·Iv_valley", isv, "A", "", "0.0000");
        Add("原边有效值电流", "按模式选择", irmsP, "A", "用于 MOS 损耗和线径", "0.0000");
        Add("副边有效值电流", "按模式选择", irmsS, "A", "用于输出二极管和线径", "0.0000");
        Add("原边匝数计算值", "Np=Lp·Ip_peak/(Ae·Bmax)", npCalc, "T", "", "0.00");
        Add("副边匝数计算值", "Ns=Np/n", nsCalc, "T", "", "0.00");
        Add("副边匝数最终值", "Ns（向上取整）", nsSel, "T", "", "0");
        Add("原边匝数最终值", "Np=round(Ns·n)", npSel, "T", "", "0");
        Add("实际匝比", "n_actual=Np/Ns", nActual, "—", "", "0.000");
        Add("实际反射电压", "V_OR_actual=n_actual·(Vo+Vf)", vorActual, "V", "", "0.000");
        Add("实际峰值磁通密度", "Bmax=Lp·Ip_peak/(Np·Ae)", bmaxActual, "T", "", "0.000");
        Check("磁通密度校核", "Bmax≤0.85·Bsat?", bmaxActual <= x.Bsat * 0.85, "增大 Ae/匝数或降低 Ip");
        Add("气隙长度估算", "lg=μ0·Np²·Ae/Lp", lgMm, "mm", "中柱总气隙近似", "0.000");
        Add("辅助绕组最终匝数", "N_aux（向上取整）", np2Sel, "T", "", "0");
        Add("原边绕线建议", "—", nPStrands, "股", $"每股 ø{F(dPUse, "0.00")}mm", "0");
        Add("副边绕线建议", "—", nSStrands, "股", $"每股 ø{F(dSUse, "0.00")}mm", "0");
        Add("辅助绕组绕线建议", "—", Math.Max(0.2, wireDAux), "mm", "机械强度下限 0.2mm", "0.00");
        Add("变压器传输功率校核", "Pin=0.5·Lp·(Ip²-Iv²)·fs", pinCalc, "W", "", "0.000");
        Check("功率一致性校核", "偏差<10%?", Math.Abs(pinCalc - pin) / pin < 0.1, "检查模式/电感");
        AddText("连续性校核", "—", dcm
            ? (ivCcm <= 1e-5 ? "DCM/低线临界" : "注意：低线实际进入 CCM")
            : (ivCcm > 0 ? "CCM 连续" : "谷值≤0，实际进入 DCM"), "—");

        // ---------------- 8 RCD ----------------
        Section("8 · RCD 钳位吸收");
        double llkUh = lpMh * x.LlkPct / 100 * 1000;
        double llk = llkUh * 1e-6;
        double vcmax = x.KClamp * x.Vor;
        double expTerm = Math.Exp(2 * Math.Log(dmax) / (1 - dmax));
        double cRcdNf = ipPeak * ipPeak * llk / (vcmax * vcmax * (1 - expTerm)) * 1e9;
        double cRcdNfSel = SelGe(cRcdNf, CNF);
        double cRcdF = cRcdNfSel * 1e-9;
        double rRcdCalc = (1 / fs) * (1 - dmax) / (cRcdF * Math.Log(1 / dmax));
        double rRcdSel = SelNearest(rRcdCalc, E24);
        double pRcd = 0.5 * llk * ipPeak * ipPeak * fs;
        double pRcdReq = pRcd * x.KpRcd;
        double pRcdRes = SelGe(pRcdReq, PRES);
        double vcmaxCapReq = vcmax * x.KvCap;
        double vcmaxCapSel = Math.Max(630, Math.Ceiling(vcmaxCapReq / 100) * 100);
        double vRcdDiodeReq = vbulkMax + vcmax;
        double vRcdDiodeSel = Math.Max(1000, Math.Ceiling(vRcdDiodeReq / 100) * 100);
        Add("估算漏感", "Llk=Lp×(Llk/Lp)", llkUh, "µH", "以实测漏感为准", "0.0");
        Add("钳位电容最高电压", "Vcmax=k_clamp×V_OR", vcmax, "V");
        Add("RCD 电容计算值", "C=Ip²·Llk/[Vcmax²·(1-e^(2lnD/(1-D)))]", cRcdNf, "nF", "", "0.000");
        Add("RCD 电容推荐值", "向上取标准值", cRcdNfSel, "nF", "薄膜电容", "0.00");
        Add("RCD 电阻计算值", "R=T·(1-Dmax)/(C·ln(1/Dmax))", rRcdCalc, "Ω", "", "0.0");
        Add("RCD 电阻推荐值", "最接近 E24", rRcdSel, "Ω", "", "0.0");
        Add("RCD 电阻耗散功率", "P_R=0.5·Llk·Ip²·fs", pRcd, "W", "", "0.000");
        Add("RCD 电阻功率推荐", "向上取标准功率", pRcdRes, "W", "", "0.000");
        Add("RCD 电容耐压建议", "≥630V 薄膜", vcmaxCapSel, "V", "", "0");
        Add("RCD 二极管耐压建议", "≥1000V 快恢复", vRcdDiodeSel, "V", "", "0");
        AddText("RCD 选型建议", "—", $"C={F(cRcdNfSel, "0.00")}nF/{F(vcmaxCapSel, "0")}V；R={F(rRcdSel, "0")}Ω/{F(pRcdRes, "0.000")}W；D≥{F(vRcdDiodeSel, "0")}V 快恢复", "—");

        // ---------------- 9 MOSFET ----------------
        Section("9 · 主开关 MOSFET");
        double vdsStress = vbulkMax + vcmax;
        double vdsReq = vdsStress * x.KVmos;
        double idReq = ipPeak * x.KImos;
        double vdsSel = SelGe(vdsReq, MOSV);
        double idSel = SelGe(idReq, MOSI);
        double pCond = irmsP * irmsP * x.Rds;
        double pSwOn = 0.5 * vdsStress * ipPeak * x.TrMos * 1e-9 * fs;
        double pSwOff = 0.5 * vdsStress * ipPeak * x.TfMos * 1e-9 * fs;
        double pMosTotal = pCond + pSwOn + pSwOff;
        Add("MOS 关断电压应力", "Vbulk_max+Vcmax", vdsStress, "V", "", "0.0");
        Add("MOS 耐压要求", "≥k_Vmos×Vds_stress", vdsReq, "V", "", "0.0");
        Add("MOS 电流要求", "Id≥k_Imos×Ip_peak", idReq, "A", "", "0.000");
        Add("推荐 MOS 耐压", "向上取标准值", vdsSel, "V", "", "0");
        Add("推荐 MOS 电流", "向上取标准值", idSel, "A", "", "0.0");
        Add("MOS 导通损耗", "P=I_rms²·Rds(on)", pCond, "W", "", "0.000");
        Add("MOS 开通损耗估算", "Pon≈0.5·Vds·Ip·tr·fs", pSwOn, "W", "", "0.000");
        Add("MOS 关断损耗估算", "Poff≈0.5·Vds·Ip·tf·fs", pSwOff, "W", "", "0.000");
        Add("MOS 总损耗估算", "Pcond+Pon+Poff", pMosTotal, "W", "", "0.000");
        AddText("MOS 选型建议", "—", $"{F(vdsSel, "0")}V / {F(idSel, "0.0")}A 以上；按 Rds(on) 和热阻进一步选型", "—");
        Check("MOS 规格校核", "Vds/Id≥要求?", vdsSel >= vdsReq && idSel >= idReq, "需重新选型");
        AddText("斜率补偿提示", "—", dmax > 0.5 ? "Dmax>0.5，UC3842 需外加斜率补偿" : "Dmax≤0.5，本设计暂不需要", "—");

        // ---------------- 10 输出二极管 ----------------
        Section("10 · 输出整流二极管");
        double vrDiode = x.Vout + vbulkMax / Math.Min(n, nActual);
        double vrReq = vrDiode * x.KvDiode;
        double ifReq = Math.Max(x.KIdiode * x.Iout, 1.2 * irmsS);
        double vrSel = SelGe(vrReq, DIODEV);
        double ifSel = SelGe(ifReq, DIODEI);
        double pDiode = x.VfOut * x.Iout;
        Add("二极管反向电压", "Vr=Vo+Vbulk_max/n", vrDiode, "V", "", "0.000");
        Add("二极管耐压要求", "≥k_Vdiode×Vr", vrReq, "V", "", "0.0");
        Add("二极管电流要求", "≥max(k_Idiode·Io,1.2·Is_rms)", ifReq, "A", "", "0.000");
        Add("推荐二极管耐压", "向上取标准值", vrSel, "V", "", "0");
        Add("推荐二极管电流", "向上取标准值", ifSel, "A", "", "0.0");
        Add("二极管平均损耗", "Pd≈Vf×Io", pDiode, "W", "", "0.000");
        AddText("输出二极管建议", "—", $"{F(vrSel, "0")}V / {F(ifSel, "0.0")}A 以上；肖特基，低 Vf", "—");
        Check("二极管校核", "Vr/If≥要求?", vrSel >= vrReq && ifSel >= ifReq, "需重新选型");

        // ---------------- 11 输出电容 ----------------
        Section("11 · 输出电解电容");
        double ls = lp / (n * n);
        double tcOut = ls * Math.Max(0, isp - x.Iout) / (x.Vout + x.VfOut);
        double icOut = Math.Max(0, (isp - x.Iout) / 2);
        double coutReq = icOut * tcOut / x.VrippleOut * 1e6;
        double coutSel = SelGe(coutReq, CE6);
        double coutVReq = x.KvOutCap * x.Vout;
        double coutVSel = SelGe(coutVReq, CAPV);
        double d2Dcm = isp * ls * fs / (x.Vout + x.VfOut);
        double d2 = dcm ? Math.Min(1 - dmax, Math.Max(0, d2Dcm)) : 1 - dmax;
        double irmsCDcm = Math.Sqrt(Math.Max(0, x.Iout * x.Iout + d2 * (isp * isp / 3 - isp * x.Iout)));
        double irmsCCcm = Math.Sqrt(Math.Max(0, dmax * x.Iout * x.Iout + (1 - dmax) *
            ((isp * isp + isp * isv + isv * isv) / 3 - x.Iout * (isp + isv) + x.Iout * x.Iout)));
        double irmsC = dcm ? irmsCDcm : irmsCCcm;
        double coutIReq = 1.2 * irmsC;
        double vRippleCap = icOut * tcOut / (x.Cout * 1e-6);
        double vRippleEsr = Math.Max(0, isp - x.Iout) * x.EsrOut * 1e-3;
        double vRippleTotal = vRippleCap + vRippleEsr;
        double esrMax = Math.Max(0, isp - x.Iout) > 0
            ? Math.Max(0, x.VrippleOut - vRippleCap) / Math.Max(1e-6, isp - x.Iout)
            : 0;
        int coutParallel = (int)Math.Max(1, Math.Ceiling(vRippleTotal / x.VrippleOut));
        Add("副边电感", "Ls=Lp/n²", ls * 1e6, "µH", "", "0.000");
        Add("电容放电时间", "Tc=Ls·(Isp-Io)/(Vo+Vf)", tcOut * 1e6, "µs", "", "0.000");
        Add("放电电流平均值", "Ic=(Isp-Io)/2", icOut, "A", "", "0.000");
        Add("输出电容计算值", "C=Ic·Tc/ΔVout", coutReq, "µF", "", "0.000");
        Add("输出电容推荐标准值", "向上取 E6", coutSel, "µF", "需低 ESR 型", "0.0");
        Add("输出电容耐压要求", "≥k_Voutcap×Vo", coutVReq, "V", "", "0.0");
        Add("输出电容推荐耐压", "向上取标准值", coutVSel, "V", "", "0.0");
        Add("输出电容纹波电流", "按 DCM/CCM 波形", irmsC, "A", "", "0.000");
        Add("电容纹波电流要求", "≥1.2×Irms_c", coutIReq, "A", "", "0.000");
        Add("容性纹波", "Ic·Tc/C_actual", vRippleCap, "V", "", "0.0000");
        Add("ESR 纹波", "≈(Isp-Io)·ESR", vRippleEsr, "V", "", "0.0000");
        Add("总输出纹波估算", "容性+ESR", vRippleTotal, "V", "", "0.0000");
        Add("允许 ESR", "(ΔVout-容性纹波)/(Isp-Io)", esrMax, "Ω", "", "0.0000");
        Add("建议并联只数", "ceil(总纹波/目标纹波)", coutParallel, "只", "", "0");
        Check("输出纹波校核", "Vripple_total≤目标?", vRippleTotal <= x.VrippleOut, "选低 ESR 或并联");
        AddText("输出电容建议", "—", $"推荐≥{F(coutSel, "0")}µF/{F(coutVSel, "0")}V（低 ESR，Irms≥{F(coutIReq, "0.00")}A）；当前实际{F(x.Cout, "0")}µF/ESR{F(x.EsrOut, "0")}mΩ，{(coutParallel <= 1 ? "单只满足" : $"按当前 ESR 需 {coutParallel} 只并联")}", "—");

        // ---------------- 12 假负载 ----------------
        Section("12 · 假负载 / 最小负载");
        double pDummyCalc = 0.5 * Math.Pow(vbulkMax * x.DminChip, 2) / (lp * fs);
        double pDummyUse = Math.Max(x.Pdummy, 2 * pDummyCalc);
        double rDummyMax = x.Vout * x.Vout / pDummyUse;
        double rDummySel = SelLe(rDummyMax, E24);
        double pDummyActual = x.Vout * x.Vout / rDummySel;
        double pDummyRes = SelGe(2 * pDummyActual, PRES);
        Add("最小传输功率估算", "Pmin≈0.5·(Vbulk_max·Dmin)²/(Lp·fs)", pDummyCalc, "W", "", "0.0000");
        Add("假负载功率取值", "max(经验 0.2W,2×Pmin)", pDummyUse, "W", "", "0.0000");
        Add("假负载电阻上限", "R≤Vo²/P_dummy", rDummyMax, "Ω", "", "0.0");
        Add("假负载电阻推荐值", "向下取 E24", rDummySel, "Ω", "", "0.0");
        Add("实际假负载功率", "Vo²/R_dummy", pDummyActual, "W", "", "0.0000");
        Add("假负载电阻功率推荐", "向上取标准功率", pDummyRes, "W", "", "0.000");
        AddText("假负载建议", "—", $"{F(rDummySel, "0")}Ω/{F(pDummyRes, "0.000")}W", "—");

        // ---------------- 13 反馈 ----------------
        Section("13 · TL431 / 光耦反馈");
        double r1MaxFb = x.Vref / (x.Iref * 1e-6 * x.KId);
        double r1Limit = Math.Min(x.R1Pref, r1MaxFb);
        double r1Sel = SelLe(r1Limit, E24);
        double r2Calc = r1Sel * (x.Vout / x.Vref - 1);
        double r2Sel = SelNearest(r2Calc, E24);
        double voutActual = x.Vref * (1 + r2Sel / r1Sel);
        double iDiv = x.Vout / (r1Sel + r2Sel);
        double r3Max = x.VfOpto / (x.IkaMin * 1e-3);
        double r3Sel = SelLe(Math.Min(x.R3Pref, r3Max), E24);
        double r4Vdrop = x.Vout - x.VfOpto - x.Vref;
        double iLedMin = x.ICompSink * 1e-3 / x.CtrMin;
        double r4Max = r4Vdrop / iLedMin;
        double r4Min = r4Vdrop / (x.IOptoMax * 1e-3);
        double r4Target = Math.Min(Math.Max(x.R4Pref, r4Min), r4Max);
        double r4Sel = SelNearest(r4Target, E24);
        double iLedActual = r4Vdrop / r4Sel;
        double r3Current = x.VfOpto / r3Sel;
        Add("R1 电流下限对应最大值", "R1≤V_REF/(k_Idiv·I_REF)", r1MaxFb, "Ω", "", "0.0");
        Add("R1 推荐值（下分压）", "向下取 E24", r1Sel, "Ω", "REF 对地", "0.0");
        Add("R2 计算值（上分压）", "R2=R1·(Vo/V_REF-1)", r2Calc, "Ω", "", "0.0");
        Add("R2 推荐值（上分压）", "最接近 E24", r2Sel, "Ω", "", "0.0");
        Add("反馈设定输出电压", "V_REF·(1+R2/R1)", voutActual, "V", "", "0.000");
        Add("分压电流", "Vo/(R1+R2)", iDiv * 1e6, "µA", "", "0.000");
        Check("分压电流校核", "≥k_Idiv·I_REF?", iDiv >= x.Iref * 1e-6 * x.KId, "分压电流偏小");
        Add("R3 上限", "R3≤Vf_opto/I_KA_min", r3Max, "Ω", "", "0.0");
        Add("R3 推荐值", "向下取 E24", r3Sel, "Ω", "", "0.0");
        Add("R4 两端电压", "Vo-Vf_opto-V_REF", r4Vdrop, "V", "", "0.000");
        Add("光耦 LED 最小电流", "I_COMP_sink/CTR_min", iLedMin * 1e3, "mA", "", "0.000");
        Add("R4 上限", "V_R4/I_LED_min", r4Max, "Ω", "", "0.0");
        Add("R4 下限", "V_R4/I_LED_max", r4Min, "Ω", "", "0.0");
        Add("R4 推荐值", "最接近 E24", r4Sel, "Ω", "", "0.0");
        Add("R4 对应最大 LED 电流", "V_R4/R4", iLedActual * 1e3, "mA", "", "0.000");
        Check("光耦驱动校核", "I_LED_min≤I≤I_LED_max?", iLedActual >= iLedMin && iLedActual <= x.IOptoMax * 1e-3, "调整 R4/CTR");
        Add("R3 供电电流", "Vf_opto/R3", r3Current * 1e3, "mA", "", "0.000");
        Check("TL431 供电校核", "Vf_opto/R3≥1mA?", r3Current >= x.IkaMin * 1e-3, "TL431 偏置电流偏小");
        AddText("反馈电阻汇总", "—", $"R1={F(r1Sel, "0")}Ω, R2={F(r2Sel, "0")}Ω → Vo≈{F(voutActual, "0.000")}V；R3={F(r3Sel, "0")}Ω；R4={F(r4Sel, "0")}Ω", "—");
        AddText("补偿网络建议", "R5/C1", $"{F(x.R5Comp)}kΩ / {F(x.C1Comp, "0")}nF（经验范围）", "—");

        // ---------------- 14 限流 ----------------
        Section("14 · 原边限流电阻");
        double rsCalc = x.Vcs / (x.KIcs * ipPeak);
        double rsSel = SelLe(rsCalc, E24);
        double iLimit = x.Vcs / rsSel;
        double pRs = irmsP * irmsP * rsSel;
        double pRsReq = pRs * x.KpRs;
        double pRsRes = SelGe(pRsReq, PRES);
        Add("限流电阻计算值", "Rs=V_CS/(k_Ics·Ip_peak)", rsCalc, "Ω", "", "0.0000");
        Add("限流电阻推荐值", "向下取 E24", rsSel, "Ω", "", "0.000");
        Add("实际限流阈值", "I_limit=V_CS/Rs_sel", iLimit, "A", "", "0.0000");
        Add("限流裕量", "I_limit/Ip_peak", iLimit / ipPeak, "—", "", "0.000");
        Add("电阻实际功耗", "Pr=Irms_p²·Rs_sel", pRs, "W", "", "0.00000");
        Add("电阻功率推荐", "向上取标准功率", pRsRes, "W", "", "0.000");
        Check("限流点校核", "I_limit≥Ip_peak?", iLimit >= ipPeak, "提前限流，需减小 Rs");
        AddText("限流电阻建议", "—", $"{F(rsSel, "0.000")}Ω/{F(pRsRes, "0.000")}W；I_limit≈{F(iLimit, "0.000")}A", "—");
        AddText("电流检测滤波", "—", "3 脚前建议 RC 低通：1kΩ + 100pF（靠近芯片）", "—");

        // ---------------- 15 OVP ----------------
        Section("15 · 输出过压保护 OVP");
        double vov = x.Vout * x.Kovp;
        double rOvp1Calc = x.Vref / (x.IOvpDiv * 1e-3);
        double rOvp1 = SelGe(rOvp1Calc, E24);
        double rOvp2Calc = rOvp1 * (vov / x.Vref - 1);
        double rOvp2 = SelNearest(rOvp2Calc, E24);
        double vovActual = x.Vref * (1 + rOvp2 / rOvp1);
        Add("OVP 触发电压目标", "V_OVP=k_OVP×Vo", vov, "V", "", "0.000");
        Add("OVP 下分压计算值", "R1=V_REF/I_OVPdiv", rOvp1Calc, "Ω", "", "0.0");
        Add("OVP 下分压推荐值", "向上取 E24", rOvp1, "Ω", "", "0.0");
        Add("OVP 上分压计算值", "R2=R1·(V_OVP/V_REF-1)", rOvp2Calc, "Ω", "", "0.0");
        Add("OVP 上分压推荐值", "最接近 E24", rOvp2, "Ω", "", "0.0");
        Add("实际 OVP 触发电压", "V_REF·(1+R2/R1)", vovActual, "V", "", "0.000");
        AddText("OVP 分压建议", "—", $"R_OVP1={F(rOvp1, "0")}Ω(下), R_OVP2={F(rOvp2, "0")}Ω(上)，V_OVP≈{F(vovActual, "0.00")}V", "—");
        AddText("OVP 锁存提示", "—", "仅锁 Vcc 不锁 FB 可能损坏电路；需同时锁存反馈脚", "—");

        // ---------------- 16 Vcc ----------------
        Section("16 · Vcc 启动与辅助供电");
        double rStartCalc = (vbulkMin - x.Von) / (x.IonStart * 1e-3);
        double rStartTotal0 = SelLe(rStartCalc, E24);
        int nStartV = (int)Math.Max(1, Math.Ceiling(vpkMax / x.VResStart));
        double pStartTotal0 = Math.Pow(vpkMax - x.Vcc, 2) / rStartTotal0;
        int nStartP = (int)Math.Max(1, Math.Ceiling(pStartTotal0 / (x.KpStart * x.PResStart)));
        int nStart = Math.Max(nStartV, nStartP);
        double rStartEachLimit = rStartTotal0 / nStart;
        double rStartEach = SelLe(rStartEachLimit, E24);
        double rStartTotal = nStart * rStartEach;
        double iStart = (vbulkMin - x.Von) / rStartTotal;
        double pStartTotal = Math.Pow(vpkMax - x.Vcc, 2) / rStartTotal;
        double pStartEach = pStartTotal / nStart;
        double cStartReq = x.IccQ * 1e-3 * (x.TStart * 1e-3) / x.DVStart * 1e6;
        double cStartSel = SelGe(cStartReq, CE6);
        double cVccVSel = Math.Max(25, Math.Ceiling(1.5 * x.Vcc / 5) * 5);
        Add("启动电阻计算值", "R_start≤(Vbulk_min-V_on)/I_on", rStartCalc, "Ω", "", "0.0");
        Add("启动电阻总阻值初选", "向下取 E24", rStartTotal0, "Ω", "", "0");
        Add("耐压所需串联只数", "ceil(Vpk_max/V_res_start)", nStartV, "只", "", "0");
        Add("功耗所需串联只数", "ceil(P/(k_Pstart·P_res))", nStartP, "只", "", "0");
        Add("启动电阻串联总数", "max(耐压只数,功耗只数)", nStart, "只", "", "0");
        Add("每只电阻推荐值", "向下取 E24", rStartEach, "Ω", "", "0");
        Add("启动电阻实际总阻值", "n×R_each", rStartTotal, "Ω", "", "0");
        Add("实际启动电流", "(Vbulk_min-V_on)/R_total", iStart * 1e3, "mA", "", "0.000");
        Add("启动电阻总功耗", "(Vpk_max-Vcc)²/R_total", pStartTotal, "W", "", "0.0000");
        Add("每只电阻功耗", "P_total/n", pStartEach, "W", "", "0.0000");
        Check("启动电阻功耗校核", "P_each≤0.5×P_rating?", pStartEach <= x.KpStart * x.PResStart, "增加串联只数");
        Add("启动电容计算值", "C=I_cc·t_start/ΔV_start", cStartReq, "µF", "", "0.000");
        Add("启动电容推荐值", "向上取 E6", cStartSel, "µF", "", "0.0");
        Add("Vcc 电容耐压", "≥1.5×Vcc", cVccVSel, "V", "", "0");
        AddText("Vcc 启动网络建议", "—", $"{nStart}×{F(rStartEach, "0")}Ω/{F(x.PResStart, "0.00")}W 串联（总{F(rStartTotal, "0")}Ω）；C_vcc≥{F(cStartSel, "0")}µF/{F(cVccVSel, "0")}V", "—");
        AddText("辅助供电建议", "—", $"N_aux={np2Sel}T；Vcc≈{F(x.Vcc)}V；整流管≥1000V 快恢复；R_vcc≈10~47Ω/0.5W；C_vcc≥{F(cStartSel, "0")}µF", "—");

        // ---------------- 关键指标 ----------------
        r.Mode = x.Mode;
        r.Pout = pout;
        r.Pin = pin;
        r.VbulkMin = vbulkMinValid ? vbulkMin : double.NaN;
        r.VbulkMax = vbulkMax;
        r.Dmax = dmax;
        r.LpMh = lpMh;
        r.Np = npSel;
        r.Ns = nsSel;
        r.Naux = np2Sel;
        r.IpPeak = ipPeak;
        r.IrmsP = irmsP;
        r.Bmax = bmaxActual;
        r.FsKHz = x.FsKHz;
        if (!vbulkMinValid)
        {
            r.CriticalWarningTitle = "设计不成立：输入电容容量不足";
            string reqText = double.IsFinite(cbulkReq) ? $"{cbulkReq:0.#}µF" : "—";
            r.CriticalWarningMessage =
                $"C_bulk={x.Cbulk:0.#}µF 小于最小可行值 {cmin:0.##}µF，母线最低电压能量平衡无解。" +
                $"达到 Vmin={x.VminTarget:0}V 目标约需 {reqText}（推荐标准值 {cbulkSel:0.#}µF）。";

            bool capRecommended = cbulkSel <= 470;
            r.FixOptions.Add(new FixOption(
                "增大输入电解电容",
                $"C_bulk：{x.Cbulk:0.#}µF → {cbulkSel:0.#}µF（E6 标准值），保持 {x.Vout:0.##}V / {x.Iout:0.##}A 输出不变。",
                "Cbulk", cbulkSel, capRecommended));

            if (double.IsFinite(cbulkReq) && cbulkReq > 0)
            {
                double ioutMax = x.Iout * x.Cbulk / cbulkReq;
                if (ioutMax > 0 && ioutMax < x.Iout)
                {
                    ioutMax = Math.Floor(ioutMax * 100) / 100;
                    r.FixOptions.Add(new FixOption(
                        "降低输出电流",
                        $"保持 {x.Vout:0.##}V 和 {x.Cbulk:0.#}µF，Iout ≤ {ioutMax:0.##}A（Pout≈{x.Vout * ioutMax:0.#}W）。",
                        "Iout", ioutMax, !capRecommended));
                }

                double voutMax = x.Vout * x.Cbulk / cbulkReq;
                if (voutMax > 0 && voutMax < x.Vout)
                {
                    voutMax = Math.Floor(voutMax * 10) / 10;
                    r.FixOptions.Add(new FixOption(
                        "降低输出电压",
                        $"保持 {x.Iout:0.##}A 和 {x.Cbulk:0.#}µF，Vout ≤ {voutMax:0.#}V（Pout≈{voutMax * x.Iout:0.#}W）。",
                        "Vout", voutMax, false));
                }
            }
        }

        double iLedMax = x.IOptoMax * 1e-3;
        if (!(iLedActual >= iLedMin && iLedActual <= iLedMax))
        {
            double r4FixTarget = Math.Min(Math.Max(x.R4Pref, r4Min), r4Max);
            double r4Fix = double.NaN;
            foreach (double candidate in E24)
            {
                if (candidate < r4Min - 1e-9 || candidate > r4Max + 1e-9) continue;
                if (double.IsNaN(r4Fix) ||
                    Math.Abs(candidate - r4FixTarget) < Math.Abs(r4Fix - r4FixTarget))
                    r4Fix = candidate;
            }
            if (!double.IsNaN(r4Fix))
            {
                double iLedFix = r4Vdrop / r4Fix;
                r.FixOptions.Add(new FixOption(
                    "调整光耦限流电阻 R4",
                    $"R4 期望值：{x.R4Pref:0.#}Ω → {r4Fix:0.#}Ω；实际 R4≈{r4Fix:0.#}Ω，LED 电流≈{iLedFix * 1e3:0.##}mA（允许 {iLedMin * 1e3:0.###}~{x.IOptoMax:0.#}mA）。",
                    "R4Pref", r4Fix, vbulkMinValid));
            }
        }

        r.Status = $"Po={F(pout, "0.00")}W · Vbulk_min={F(vbulkMinValid ? vbulkMin : double.NaN, "0.0")}V · Lp={F(lpMh, "0.000")}mH · Np/Ns/Naux={npSel}/{nsSel}/{np2Sel}T · {(warnings.Count == 0 ? "全部校核通过" : $"{warnings.Count} 项需检查")}";
        r.KeyMetrics.Add(new KeyMetric("Po 输出功率 (W)", F(pout, "0.00")));
        r.KeyMetrics.Add(new KeyMetric("Pin 输入功率 (W)", F(pin, "0.00")));
        r.KeyMetrics.Add(new KeyMetric("Vbulk_min 最低母线 (V)", F(vbulkMinValid ? vbulkMin : double.NaN, "0.000")));
        r.KeyMetrics.Add(new KeyMetric("Vbulk_max 最高母线 (V)", F(vbulkMax, "0.000")));
        r.KeyMetrics.Add(new KeyMetric("Dmax 最大占空比", F(dmax, "0.000")));
        r.KeyMetrics.Add(new KeyMetric("Lp 原边电感 (mH)", F(lpMh, "0.000")));
        r.KeyMetrics.Add(new KeyMetric("Np / Ns / Naux (T)", $"{npSel} / {nsSel} / {np2Sel}"));
        r.KeyMetrics.Add(new KeyMetric("Ip_peak 原边峰值 (A)", F(ipPeak, "0.000")));
        r.KeyMetrics.Add(new KeyMetric("Irms_p 原边有效值 (A)", F(irmsP, "0.000")));
        r.KeyMetrics.Add(new KeyMetric("Bmax 峰值磁通密度 (T)", F(bmaxActual, "0.000")));
        r.KeyMetrics.Add(new KeyMetric("fs 开关频率 (kHz)", F(x.FsKHz, "0.0")));
        r.KeyMetrics.Add(new KeyMetric("Mode 设计模式", x.Mode));

        BuildBom(r, x, pout, pin, vbulkMin, vbulkMax, dmax, n, nActual, lpMh, npSel, nsSel, np2Sel, ipPeak, irmsP, irmsS, isp, isv, bmaxActual,
            iFuseSel, fuseVReq, fuseItReq, iInrush, x.IInrushMax, ntcEnergy, ntcRmin, ntcSteady, ntcR25Sel, v1ma3, v1ma1, v1maSel,
            iBridgeReq, vBridgeReq, iBridgeSel, vBridgeSel, cxTotal, rDischMax, pDisch, bleedN, bleedEach, bleedTotal, rcActual2, pBleedEach,
            cyTotal, iLeak, lcmIrate, iRcdNfSel: cRcdNfSel, rRcdSel, pRcdRes, vcmaxCapSel, vRcdDiodeSel, vdsReq, idReq, vdsSel, idSel,
            vrReq, ifReq, vrSel, ifDiodeSel: ifSel, vRippleTotal, coutReq, irmsC, esrMax, coutSel, coutVSel, coutParallel,
            pDummyUse, rDummySel, pDummyRes, r1Sel, r2Sel, voutActual, r3Sel, r4Sel, r3Max, r4Min, r4Max, rsCalc, pRs, rsSel, pRsRes,
            iLimit, vov, rOvp1, rOvp2, vovActual, rStartCalc, pStartTotal, nStart, rStartEach, x.PResStart, startTotal: rStartTotal,
            cStartReq, cStartSel, cVccVSel, x.CxEach, x.Ncx, x.CyEach, x.Ncy, x.Lcm, x.Cbulk, cbulkReq, cbulkSel, cbulkVSel, cbulkEnergy,
            x.VacMax, x.Pdummy, x.Vout, x.Iout, np2Sel, x.R5Comp, x.C1Comp, x.Vcc, x.Vref, x.VfOut, 0);

        return r;
    }

    private static void BuildBom(CalcResult r, DesignInputs x, double pout, double pin, double vbulkMin, double vbulkMax,
        double dmax, double n, double nActual, double lpMh, int npSel, int nsSel, int np2Sel, double ipPeak, double irmsP, double irmsS,
        double isp, double isv, double bmaxActual, double iFuseSel, double fuseVReq, double fuseItReq, double iInrush, double iInrushMax,
        double ntcEnergy, double ntcRmin, double ntcSteady, double ntcR25Sel, double v1ma3, double v1ma1, double v1maSel,
        double iBridgeReq, double vBridgeReq, double iBridgeSel, double vBridgeSel, double cxTotal, double rDischMax, double pDisch,
        int bleedN, double bleedEach, double bleedTotal, double rcActual2, double pBleedEach, double cyTotal, double iLeak,
        double lcmIrate, double iRcdNfSel, double rRcdSel, double pRcdRes, double vcmaxCapSel, double vRcdDiodeSel,
        double vdsReq, double idReq, double vdsSel, double idSel, double vrDiodeReq, double ifReq, double vrDiode, double ifDiodeSel,
        double vRippleTotal, double coutReq, double irmsC, double esrMax, double coutSel, double coutVSel, int coutParallel,
        double pDummyUse, double rDummySel, double pDummyRes, double r1Sel, double r2Sel, double voutActual, double r3Sel, double r4Sel,
        double r3Max, double r4Min, double r4Max, double rsCalc, double pRs, double rsSel, double pRsRes, double iLimit, double vov,
        double rOvp1, double rOvp2, double vovActual, double rStartCalc, double pStartTotal, int nStart, double rStartEach,
        double pResStart, double startTotal, double cStartReq, double cStartSel, double cVccVSel, double cxEach, double ncx,
        double cyEach, double ncy, double lcm, double cbulkActual, double cbulkReq, double cbulkSel, double cbulkVSel,
        double cbulkEnergy, double vacMax, double pdummy, double vout, double iout, double np2Sel2, double r5Comp, double c1Comp,
        double vcc, double vref, double vfout, double unused)
    {
        void Section(string title)
        {
            r.BomSections.Add(new BomSection { Title = title });
        }

        void Bom(string item, string need, string recommend, string check)
        {
            r.BomSections[^1].Rows.Add(new BomRow(item, need, recommend, check));
        }

        double lg = 4 * Math.PI * 1e-7 * npSel * npSel * x.Ae * 1e-6 / (lpMh / 1000) * 1000;
        string core = x.Ae <= 15 ? "EE13" : x.Ae <= 25 ? "EE16" : x.Ae <= 45 ? "EE22" : x.Ae <= 65 ? "EE25" : x.Ae <= 90 ? "EE28" : "EE30+";

        Section("输入保护与 EMI");
        Bom("F1 保险丝", $"I_fuse={F(iFuseSel, "0.00")}A；I²t≥{F(fuseItReq, "0.00")}A²s", $"{F(iFuseSel, "0.00")}A / 慢断 / ≥{F(fuseVReq, "0")}VAC / I²t≥{F(fuseItReq, "0.00")}A²s", iInrush <= iInrushMax ? "满足；选慢断" : "冲击电流需检查");
        Bom("RT1 NTC 热敏电阻", $"E={F(ntcEnergy, "0.00")}J；Rmin={F(ntcRmin, "0.00")}Ω；Iss={F(ntcSteady, "0.000")}A", $"R25≥{F(ntcRmin, "0.0")}Ω（B={F(x.Bntc, "0")}K），能量≥{F(ntcEnergy * 1.5, "0.00")}J，稳态≥{F(ntcSteady * 1.5, "0.00")}A；按能量/电流选直径", x.Rntc >= ntcRmin ? "满足" : "R25 偏小");
        Bom("RV1 压敏电阻", $"V1mA3={F(v1ma3, "0.0")}V；1.5Vp={F(v1ma1, "0.0")}V", $"{F(v1maSel, "0")}KD10/KD14（{F(v1maSel, "0")}V，1mA）", v1maSel >= v1ma1 ? "满足" : "按 1.5Vp 复核");
        Bom("BR1 整流桥", $"Irms≈{F(iBridgeReq, "0.00")}A；Vreq={F(vBridgeReq, "0")}V", $"{F(vBridgeSel, "0")}V / {F(iBridgeSel, "0.0")}A 以上；小电流常用 MB10F(1A/1000V)", "按耐压/电流标准值选取");
        Bom("C1 输入电解电容", $"Creq={F(cbulkReq, "0.00")}µF；Vreq={F(x.Kcb * Math.Sqrt(2) * x.VacMax, "0")}V", $"{F(cbulkSel, "0.0")}µF / {F(cbulkVSel, "0")}V（电解，105℃）", cbulkActual >= cbulkReq ? "满足目标" : "低于目标");
        Bom("CX1/CX2 X 电容", $"CX_total={F(cxTotal, "0.000")}µF", $"{F(cxEach, "0.00")}µF × {F(ncx, "0")}只（X2，275/310VAC）", "安规 X2");
        Bom("R_X1/R_X2 放电电阻", $"Rmax={F(rDischMax, "0")}Ω；P≈{F(pDisch, "0.0000")}W", $"{bleedN}×{F(bleedEach, "0")}Ω/{F(pBleedEach, "0.000")}W 串联（总{F(bleedTotal, "0")}Ω，RC≈{F(rcActual2, "0.00")}s）", rcActual2 <= x.TDis ? "满足；建议串联分担电压" : "RC 超时");
        Bom("L_CM 共模电感", $"L={F(lcm)}mH；Irate≥{F(lcmIrate, "0.00")}A", $"{F(lcm)}mH 级共模电感，额定电流按上值留 2 倍", iLeak <= x.ILeakLimit ? "满足" : "漏电流超限");
        Bom("CY1/CY2 Y 电容", $"CY_total={F(cyTotal, "0")}pF；Ileak={F(iLeak, "0.000")}mA", $"{F(cyEach, "0")}pF × {F(ncy, "0")}只（Y1，250VAC）", iLeak <= x.ILeakLimit ? "满足" : "漏电流超限");

        Section("功率变换");
        Bom("T1 高频变压器", $"Lp={F(lpMh, "0.000")}mH；Np/Ns/Naux={npSel}/{nsSel}/{np2Sel}T", $"{core}（Ae={F(x.Ae, "0")}mm²）；Np={npSel}T / Ns={nsSel}T / Naux={np2Sel}T；Lp≈{F(lpMh, "0.00")}mH；气隙≈{F(lg, "0.00")}mm；Bmax≈{F(bmaxActual, "0.000")}T", bmaxActual <= x.Bsat * 0.85 ? "满足；绕制前测 Lp" : "Bmax 偏高");
        Bom("R1/C1 RCD 钳位", $"Llk≈{F(lpMh * x.LlkPct / 100 * 1000, "0.0")}µH；Vcmax={F(x.KClamp * x.Vor, "0")}V", $"C={F(iRcdNfSel, "0.00")}nF/{F(vcmaxCapSel, "0")}V；R={F(rRcdSel, "0")}Ω/{F(pRcdRes, "0.000")}W；D≥{F(vRcdDiodeSel, "0")}V 快恢复", "C/R 需按峰值钳位实测微调");
        Bom("Q1 主开关 MOSFET", $"Vds≥{F(vdsReq, "0")}V；Id≥{F(idReq, "0.00")}A", $"{F(vdsSel, "0")}V / {F(idSel, "0.0")}A 以上", vdsSel >= vdsReq && idSel >= idReq ? "满足；按 Rds(on) 选型" : "需重新选型");
        Bom("D_OUT 输出整流二极管", $"Vr≥{F(vrDiodeReq, "0.0")}V；If≥{F(ifReq, "0.00")}A", $"{F(vrDiode, "0")}V / {F(ifDiodeSel, "0.0")}A 以上；肖特基，低 Vf", "按耐压/电流标准值选取");
        Bom("C_OUT 输出电解电容", $"Creq={F(coutReq, "0.0")}µF；Irms={F(irmsC, "0.00")}A；ESR≤{F(esrMax, "0.000")}Ω", $"推荐≥{F(coutSel, "0")}µF/{F(coutVSel, "0")}V（低 ESR，Irms≥{F(1.2 * irmsC, "0.00")}A）；当前实际{F(x.Cout, "0")}µF/ESR{F(x.EsrOut, "0")}mΩ，{(coutParallel <= 1 ? "单只满足" : $"按当前 ESR 需 {coutParallel} 只并联")}", vRippleTotal <= x.VrippleOut ? "满足" : "超出目标");
        Bom("R_DUMMY 假负载", $"P≈{F(pDummyUse, "0.00")}W", $"{F(rDummySel, "0")}Ω/{F(pDummyRes, "0.000")}W", "接输出端，抑制空载电压飘高");

        Section("反馈、保护与 Vcc");
        Bom("R1/R2 TL431 分压", $"Vo_set={F(voutActual, "0.000")}V", $"R1={F(r1Sel, "0")}Ω, R2={F(r2Sel, "0")}Ω → Vo≈{F(voutActual, "0.000")}V；R3={F(r3Sel, "0")}Ω；R4={F(r4Sel, "0")}Ω", "按输出目标核对");
        Bom("R3/R4 光耦驱动", $"R3≤{F(r3Max, "0")}Ω；R4∈[{F(r4Min, "0")},{F(r4Max, "0")}]Ω", $"R3={F(r3Sel, "0")}Ω；R4={F(r4Sel, "0")}Ω", "按 CTR/COMP 电流核对");
        Bom("R5/C1 补偿网络", $"R5={F(r5Comp)}kΩ；C1={F(c1Comp, "0")}nF", $"{F(r5Comp)}kΩ / {F(c1Comp, "0")}nF（经验范围）", "需按环路实测调整");
        Bom("R6 电流检测电阻", $"Rs={F(rsCalc, "0.000")}Ω；Pr={F(pRs, "0.0000")}W", $"{F(rsSel, "0.000")}Ω/{F(pRsRes, "0.000")}W；I_limit≈{F(iLimit, "0.000")}A", iLimit >= ipPeak ? "满足" : "限流点偏低");
        Bom("R_OVP1/R_OVP2 过压检测", $"Vov={F(vov, "0.00")}V", $"R_OVP1={F(rOvp1, "0")}Ω(下), R_OVP2={F(rOvp2, "0")}Ω(上)，V_OVP≈{F(vovActual, "0.00")}V", "需同时锁存 Vcc 与 FB");
        Bom("R_START 启动电阻", $"Rtotal={F(rStartCalc, "0")}Ω；P={F(pStartTotal, "0.000")}W", $"{nStart}×{F(rStartEach, "0")}Ω/{F(pResStart, "0.00")}W 串联（总{F(startTotal, "0")}Ω）", "按耐压/功率串联");
        Bom("C_VCC 启动/供电电容", $"Creq={F(cStartReq, "0.0")}µF", $"{F(cStartSel, "0")}µF / {F(cVccVSel, "0")}V", "低 ESR；靠近 Vcc 引脚");
        Bom("D_AUX 辅助整流", $"Naux={np2Sel2}T；Vcc={F(vcc)}V", $"N_aux={np2Sel2}T；Vcc≈{F(vcc)}V；整流管≥1000V 快恢复；R_vcc≈10~47Ω/0.5W；C_vcc≥{F(cStartSel, "0")}µF", "R_vcc 按实测 Vcc 调整");
    }
}
