namespace FlybackWinUI3.Models;

public sealed record CalcRow(string Name, string Symbol, string Value, string Unit, string Note);

public sealed class CalcSection
{
    public string Title { get; set; } = "";
    public List<CalcRow> Rows { get; set; } = new();
}

public sealed record KeyMetric(string Label, string Value);

public sealed record BomRow(string Item, string Need, string Recommend, string Check);

public sealed record FixOption(string Title, string Detail, string Key, double Value, bool Recommended);

public sealed class BomSection
{
    public string Title { get; set; } = "";
    public List<BomRow> Rows { get; set; } = new();
}

public sealed class CalcResult
{
    public string Mode { get; set; } = "";
    public double Pout { get; set; }
    public double Pin { get; set; }
    public double VbulkMin { get; set; }
    public double VbulkMax { get; set; }
    public double Dmax { get; set; }
    public double LpMh { get; set; }
    public int Np { get; set; }
    public int Ns { get; set; }
    public int Naux { get; set; }
    public double IpPeak { get; set; }
    public double IrmsP { get; set; }
    public double Bmax { get; set; }
    public double FsKHz { get; set; }
    public string Status { get; set; } = "";
    public List<KeyMetric> KeyMetrics { get; set; } = new();
    public List<CalcSection> Sections { get; set; } = new();
    public List<BomSection> BomSections { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string CriticalWarningTitle { get; set; } = "";
    public string CriticalWarningMessage { get; set; } = "";
    public List<FixOption> FixOptions { get; set; } = new();
}
