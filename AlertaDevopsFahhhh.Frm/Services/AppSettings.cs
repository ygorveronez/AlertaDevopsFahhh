using System.IO;
using System.Text.Json;

namespace AlertaDevopsFahhhh.Frm.Services;

public class AppSettings
{
    public string Organization { get; set; } = "";
    public string Project { get; set; } = "";
    public string Team { get; set; } = "";
    public string Board { get; set; } = "";
    public string BoardColumn { get; set; } = "";
    public List<string> Columns { get; set; } = new();
    public List<string> Assignees { get; set; } = new();
    public string WorkItemType { get; set; } = "";
    public int IntervalMinutes { get; set; } = 5;

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AlertaDevopsFahhhh", "settings.json");

    public static AppSettings Load()
    {
        AppSettings s;
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                s = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            else s = new AppSettings();
        }
        catch { s = new AppSettings(); }

        // migrate legacy single-column setting
        if (s.Columns.Count == 0 && !string.IsNullOrWhiteSpace(s.BoardColumn))
            s.Columns.Add(s.BoardColumn);
        return s;
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(FilePath, json);
    }

}
