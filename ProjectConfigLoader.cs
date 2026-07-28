namespace api;

public class ProjectConfigLoader
{
    public static ProjectConfig Load(string filePath)
    {
        ProjectConfig projectConfig = new ProjectConfig();
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Project config file '{filePath}' not found. Using default settings.");
            return projectConfig;
        }
        //TODO: Load This file and parse it into ProjectConfig object. For now, just return the default config.
        return projectConfig;
    }
}