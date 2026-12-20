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

    private static int saving;
    private static string lastSave = "";
    public static string LastSave => System.Threading.Volatile.Read(ref lastSave);
    public static void SaveStop()
    {
        if (System.Threading.Interlocked.Exchange(ref saving,1) != 0) return;
        var snapshot = entries.ToArray();
        _ = System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (string.IsNullOrWhiteSpace(folder)) throw new DirectoryNotFoundException();
                var file = $"BOCCHI_1252_Stop_{DateTime.Now:yyyyMMdd_HHmmss_fff}.txt";
                File.WriteAllLines(Path.Combine(folder,file),snapshot,Encoding.UTF8);
                System.Threading.Volatile.Write(ref lastSave, $"已自動保存至文件資料夾 {file}");
            }
            catch(Exception ex) { System.Threading.Volatile.Write(ref lastSave, $"保存失敗 {ex.GetType().Name}"); }
            finally { System.Threading.Interlocked.Exchange(ref saving,0); }
        });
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
