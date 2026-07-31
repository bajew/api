using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace api.Models;

public class ProjectConfigParser
{
    public static ProjectConfig Parse(string text)
    {
        var config = new ProjectConfig();
        
        // Split into lines and trim whitespace
        string[] lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        
        // Use indices to track sections
        int i = 0;

        // Handle headers (Key: Value)
        while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]) && !lines[i].Trim().StartsWith("#"))
        {
            if (lines[i].Contains(':'))
            {
                var parts = lines[i].Split(new char[] { ':' }, 2);
                config.GlobalHeaders[parts[0].Trim()] = parts[1].Trim();
            }
            else
            {
                // If this is not a header line, assume we're done with headers section
                break;
            }
            i++;
        }
        
        // Handle directives (key   value) and variables (key = value)
        while (i < lines.Length)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            {
                i++;
                continue;
            }
            
            // Handle directives like: key   value
            if (line.Contains(' ') && !line.Contains('='))
            {
                var parts = line.Split(new char[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                config.Directives[parts[0].Trim()] = parts[1].Trim();
            }
            
            // Handle variables like: key = value
            else if (line.Contains('='))
            {
                var parts = line.Split('=', 2);
                config.Variables[parts[0].Trim()] = parts[1].Trim();
            }
            
            i++;
        }
        
        // Set defaults from directives
        if (config.Directives.ContainsKey("default-port"))
        {
            if (int.TryParse(config.Directives["default-port"], out int port))
                config.DefaultPort = port;
        }
        
        if (config.Directives.ContainsKey("scan-folder"))
            config.ScanFolder = config.Directives["scan-folder"];

        return config;
    }
}