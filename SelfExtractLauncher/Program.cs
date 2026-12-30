using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;

namespace SelfExtractLauncher;

internal static class Program
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [STAThread]
    private static int Main()
    {
        const string version = "2.1.1";
        string localRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FlybackPowerCalculator", version);
        string tempRoot = Path.Combine(Path.GetTempPath(), "FlybackPowerCalculator", version);
        string portableRoot = Path.Combine(AppContext.BaseDirectory, "FlybackPowerCalculatorData", version);

        string[] roots = { localRoot, tempRoot, portableRoot };
        string lastError = "未知错误";

        foreach (string root in roots)
        {
            try
            {
                Directory.CreateDirectory(root);
                string? exe = FindExe(root);
                if (exe is null)
                {
                    ExtractPayload(root);
                    exe = FindExe(root);
                }
                if (exe is null) continue;

                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    WorkingDirectory = Path.GetDirectoryName(exe)!,
                    UseShellExecute = true
                });
                return 0;
            }
            catch (Exception ex)
            {
                lastError = ex.Message;
                WriteErrorLog($"root={root}\r\n{ex}");
            }
        }

        MessageBoxW(IntPtr.Zero, "启动失败：" + lastError, "反激电源参数计算器", 0x10);
        return 1;
    }

    private static string? FindExe(string root)
    {
        return Directory.Exists(root)
            ? Directory.GetFiles(root, "反激电源参数计算器.exe", SearchOption.AllDirectories).FirstOrDefault()
            : null;
    }

    private static void ExtractPayload(string root)
    {
        using Stream? payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip");
        if (payload is null)
            throw new InvalidOperationException("安装包资源缺失。");

        using var archive = new ZipArchive(payload, ZipArchiveMode.Read);
        string rootFull = Path.GetFullPath(root);
        foreach (var entry in archive.Entries)
        {
            string dest = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (!dest.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                continue;
            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(dest);
                continue;
            }
            string? dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            entry.ExtractToFile(dest, overwrite: true);
        }
    }

    private static void WriteErrorLog(string text)
    {
        try
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FlybackPowerCalculator");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "launcher-error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}{Environment.NewLine}");
        }
        catch
        {
        }
    }
}
