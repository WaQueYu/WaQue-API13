using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;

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
    private const string Prefix = "BOCCHI_1252_Stop_";
    private const string Marker = "# BOCCHI automatic navigation diagnostic 1252";
    private const string Stamp = "yyyyMMdd_HHmmss_fff";
    internal static string SaveFault(string documents, string[] snapshot, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(documents)) throw new DirectoryNotFoundException();
        var dir = Directory.CreateDirectory(Path.Combine(documents,"BOCCHI","Diagnostics"));
        if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException();
        var name = Prefix + now.ToString(Stamp,CultureInfo.InvariantCulture) + ".txt";
        var path = Path.Combine(dir.FullName,name);
        using (var stream = new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using (var writer = new StreamWriter(stream,Encoding.UTF8))
        {
            writer.WriteLine(Marker);
            foreach(var line in snapshot) writer.WriteLine(line);
        }
        // Limit cleanup to our own marked automatic files in this directory.
        int keep = 4;
        foreach (var old in dir.EnumerateFiles(Prefix+"*.txt",SearchOption.TopDirectoryOnly)
            .Where(f => f.Name != name && f.Name.StartsWith(Prefix,StringComparison.Ordinal) &&
                f.Name.EndsWith(".txt",StringComparison.Ordinal) &&
                f.Name.Length == Prefix.Length + Stamp.Length + 4 &&
                DateTime.TryParseExact(f.Name.Substring(Prefix.Length,Stamp.Length),Stamp,
                    CultureInfo.InvariantCulture,DateTimeStyles.None,out _) &&
                (f.Attributes & FileAttributes.ReparsePoint) == 0)
            .OrderByDescending(f=>f.Name,StringComparer.Ordinal))
        {
            using (var reader = old.OpenText())
                if (reader.ReadLine() != Marker) continue;
            if (keep-- <= 0) old.Delete();
        }
        return name;
    }

    public static void SaveStop()
    {
        if (System.Threading.Interlocked.Exchange(ref saving,1) != 0) return;
        var snapshot = entries.ToArray();
        _ = System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                var file = SaveFault(folder,snapshot,DateTime.Now);
                System.Threading.Volatile.Write(ref lastSave, $"異常紀錄已保存至文件 / BOCCHI / Diagnostics / {file}");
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
