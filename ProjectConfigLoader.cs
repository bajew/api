using System.Collections.Generic;

namespace api;

public class ProjectConfigLoader
{
    public static ProjectConfig Load(string filePath)
    {
        var projectConfig = new ProjectConfig();
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Project config file '{filePath}' not found. Using default settings.");
            return projectConfig;
        }

        string[] lines = File.ReadAllLines(filePath);

        // Read until we hit the first non-header, non-directive, non-variable line
        int i = 0;
        
        while (i < lines.Length)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
            {
                i++;
                continue;
            }

            // Parse headers (Key: Value)
            if (line.Contains(':'))
            {
                var parts = line.Split(':', 2);
                projectConfig.GlobalHeaders[parts[0].Trim()] = parts[1].Trim();
            }
            else
            {
                // This is not a header anymore, so it must be directives/variables etc.
                // For now handle space-separated or equals-separated lines that are directives or variables
                if (line.Contains('='))
                {
                    var parts = line.Split('=', 2);
                    projectConfig.Variables[parts[0].Trim()] = parts[1].Trim();
                }
                else if (line.Contains(' '))
                {
                    // Directive format: key   value
                    var parts = line.Split(new char[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                    projectConfig.Directives[parts[0].Trim()] = parts[1].Trim();
                }
            }
            
            i++;
        }

        // Set defaults from directives
        if (projectConfig.Directives.ContainsKey("default-port"))
        {
            if (int.TryParse(projectConfig.Directives["default-port"], out int port))
                projectConfig.DefaultPort = port;
        }
        
        if (projectConfig.Directives.ContainsKey("scan-folder"))
            projectConfig.ScanFolder = projectConfig.Directives["scan-folder"];

        if (projectConfig.Directives.ContainsKey("file-root"))
            projectConfig.FileRoot = projectConfig.Directives["file-root"];

        return projectConfig;
    }
}