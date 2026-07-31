namespace api;

public class ProjectConfig
{
    public ProjectConfig()
    {
        ScanFolder = Directory.GetCurrentDirectory();
    }
    public int? DefaultPort { get; set; }
    public string ScanFolder { get; set; } = "./";
    public Dictionary<string, string> GlobalHeaders { get; set; } = new();
    public Dictionary<string, string> Directives { get; set; } = new();
    public Dictionary<string, string> Variables { get; set; } = new();
    public string Description { get; set; } = "";
    public bool LogEnabled { get; set; } = true;
    public string? FileRoot { get; set; }
}