using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using api.Models;

namespace api;

public class RouteConfigLoader
{
    public List<OperationConfig> Load(string resourceFileContent)
    {
        var operations = new List<OperationConfig>();
        var lines = resourceFileContent.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        
        if (lines.Length == 0) return operations;
        
        int i = 0;
        while (i < lines.Length)
        {
            // Skip empty lines and comments
            var line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            {
                i++;
                continue;
            }
            
            // Check if this is a METHOD PATH line
            string method = "GET", path = "";
            var match = Regex.Match(line, @"^(GET|POST|PUT|DELETE|PATCH|HEAD|OPTIONS)\s+(.+)$");
            if (!match.Success)
            {
                i++;
                continue; // Skip invalid line
            }
            
            method = match.Groups[1].Value;
            path = match.Groups[2].Value;
            
            var operation = new OperationConfig()
            {
                Method = method,
                Path = path,
                Variants = new List<ResponseVariant>()
            };
            
            // Read headers (until not a header line or blank line)
            i++;
            var currentHeaders = new Dictionary<string, string>();
            while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]) && !lines[i].Trim().StartsWith("#") 
                && !Regex.IsMatch(lines[i].Trim(), @"^(GET|POST|PUT|DELETE|PATCH|HEAD|OPTIONS)\s+.*$"))
            {
                var headerLine = lines[i].Trim();
                if (headerLine.Contains(':'))
                {
                    var parts = headerLine.Split(':', 2);
                    currentHeaders[parts[0].Trim()] = parts[1].Trim();
                }
                i++;
            }
            
            // Read status and body (variants)
            while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
            {
                var variantLine = lines[i].Trim();
                if (variantLine.StartsWith("#"))
                {
                    i++;
                    continue;
                }
                
                // Parse status line
                var statusMatch = Regex.Match(variantLine, @"^(\d+)\s*(.*)$");
                if (!statusMatch.Success) 
                {
                    i++;
                    continue; 
                }
                
                // For first variant after headers, add headers to it
                var variant = new ResponseVariant()
                {
                    StatusCode = int.Parse(statusMatch.Groups[1].Value),
                    Condition = statusMatch.Groups[2].Value.Trim() == "" ? null : statusMatch.Groups[2].Value.Trim(),
                    Headers = new Dictionary<string, string>(currentHeaders) // Copy current headers
                };
                
                // Read body lines until blank line (end of variant)
                i++;
                var bodyLines = new List<string>();
                while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
                {
                    bodyLines.Add(lines[i]);
                    i++;
                }
                
                if (bodyLines.Count > 0)
                {
                    // If condition is "file", first line should be filename
                    if (variant.Condition == "file")
                    {
                        variant.FileName = bodyLines[0];
                    }
                    else 
                    {
                        variant.Body = string.Join("\n", bodyLines);
                    }
                }
                
                operation.Variants.Add(variant);
            }
            
            operations.Add(operation);
        }
        
        return operations;
    }
}