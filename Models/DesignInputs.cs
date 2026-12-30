namespace FlybackWinUI3.Models;

public sealed class DesignInputs
{
    // 1. 系统规格
    public string Mode { get; set; } = "DCM";
    public double VacMin { get; set; } = 176;
    public double VacNom { get; set; } = 220;
    public double VacMax { get; set; } = 264;
    public double FLine { get; set; } = 50;
    public double Vout { get; set; } = 5;
    public double Iout { get; set; } = 2;
    public double Eta { get; set; } = 0.8;
    public double FsKHz { get; set; } = 67;
    public double VfOut { get; set; } = 0.65;
    public double Vor { get; set; } = 80;
    public double VfBridge { get; set; } = 0;
    public double VminTarget { get; set; } = 200;

    // 2. 输入保护、EMI 与输入电容
    public double Cbulk { get; set; } = 10;
    public double Kcb { get; set; } = 1.0;
    public double IInrushMax { get; set; } = 50;
    public double Rntc { get; set; } = 8;
    public double Bntc { get; set; } = 2800;
    public double Ta { get; set; } = 25;
    public double Tb { get; set; } = 85;
    public double A1Mov { get; set; } = 1.2;
    public double B1Mov { get; set; } = 0.9;
    public double C1Mov { get; set; } = 0.9;
    public double VclampMov { get; set; } = 775;
    public double JBridge { get; set; } = 1.5;
    public double KBridge { get; set; } = 2;
    public double KVbridge { get; set; } = 1.2;
    public double CxEach { get; set; } = 0.1;
    public double Ncx { get; set; } = 2;
    public double TDis { get; set; } = 1;
    public double RDis { get; set; } = 0.37;
    public double CyEach { get; set; } = 2200;
    public double Ncy { get; set; } = 2;
    public double ILeakLimit { get; set; } = 0.35;
    public double Lcm { get; set; } = 10;
    public double Ldm { get; set; } = 75;

    // 3. 变压器与磁芯
    public double Ae { get; set; } = 42;
    public double Bmax { get; set; } = 0.29;
    public double Bsat { get; set; } = 0.39;
    public double Jcur { get; set; } = 4;
    public double LlkPct { get; set; } = 2;
    public double Vcc { get; set; } = 15;
    public double VdAux { get; set; } = 0.5;
    public double KSkin { get; set; } = 2;

    // 4. MOSFET 与 RCD
    public double KClamp { get; set; } = 1.5;
    public double KVmos { get; set; } = 1.2;
    public double KImos { get; set; } = 2;
    public double Rds { get; set; } = 2;
    public double TrMos { get; set; } = 50;
    public double TfMos { get; set; } = 50;
    public double KpRcd { get; set; } = 2;
    public double KvCap { get; set; } = 1.5;

    // 5. 输出整流、滤波与假负载
    public double Cout { get; set; } = 470;
    public double EsrOut { get; set; } = 10;
    public double VrippleOut { get; set; } = 0.1;
    public double KvOutCap { get; set; } = 1.5;
    public double KvDiode { get; set; } = 1.8;
    public double KIdiode { get; set; } = 1.5;
    public double Pdummy { get; set; } = 0.2;
    public double DminChip { get; set; } = 0.01;

    // 6. 反馈、限流、OVP 与 Vcc
    public double Vref { get; set; } = 2.5;
    public double Iref { get; set; } = 4;
    public double IkaMin { get; set; } = 1;
    public double IkaMax { get; set; } = 100;
    public double KId { get; set; } = 100;
    public double R1Pref { get; set; } = 4700;
    public double R3Pref { get; set; } = 330;
    public double CtrMin { get; set; } = 0.8;
    public double VfOpto { get; set; } = 1.1;
    public double ICompSink { get; set; } = 1;
    public double R4Pref { get; set; } = 100;
    public double IOptoMax { get; set; } = 60;
    public double R5Comp { get; set; } = 10;
    public double C1Comp { get; set; } = 100;
    public double Vcs { get; set; } = 1.0;
    public double KIcs { get; set; } = 1.0;
    public double KpRs { get; set; } = 2;
    public double Kovp { get; set; } = 1.3;
    public double IOvpDiv { get; set; } = 1;
    public double Von { get; set; } = 16;
    public double Voff { get; set; } = 10;
    public double IonStart { get; set; } = 0.5;
    public double IccQ { get; set; } = 13;
    public double TStart { get; set; } = 35;
    public double DVStart { get; set; } = 6;
    public double PResStart { get; set; } = 0.25;
    public double VResStart { get; set; } = 150;
    public double KpStart { get; set; } = 0.5;
}
