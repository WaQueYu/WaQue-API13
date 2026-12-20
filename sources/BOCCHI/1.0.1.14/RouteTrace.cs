using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BOCCHI.Modules.Automator;

internal static class RouteTrace
{
    private static readonly Queue<string> entries = new();
    public static string Status { get; private set; } = string.Empty;

    public static void Write(string message)
    {
        if (entries.Count >= 600)
            entries.Dequeue();
        entries.Enqueue($"{DateTime.Now:HH:mm:ss.fff} [{typeof(RouteTrace).Assembly.GetName().Version}] {message}");
    }

    public static void Export()
    {
        try
        {
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(folder))
                throw new DirectoryNotFoundException();
            var file = $"BOCCHI_1252_{DateTime.Now:yyyyMMdd_HHmmss_fff}.txt";
            File.WriteAllLines(Path.Combine(folder, file), entries, Encoding.UTF8);
            Status = $"已匯出至文件資料夾 {file}";
        }
        catch (Exception error)
        {
            Status = $"匯出失敗 {error.GetType().Name}";
        }
    }
}
