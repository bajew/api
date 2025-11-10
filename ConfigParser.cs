using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace api;
public class ConfigParser
{
    public Dictionary<string, Dictionary<string, string>> Parse(string input)
    {
        var result = new Dictionary<string, Dictionary<string, string>>();
        var currentSection = "";

        var lines = new StringReader(input);
        string? line;
        bool inMultiline = false;
        StringBuilder multilineBuffer = new();
        string? multilineKey = null;

        while ((line = lines.ReadLine()) != null)
        {
            line = line.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

            if (inMultiline)
            {
                if (line.EndsWith("\"\"\""))
                {
                    multilineBuffer.AppendLine(line[..^3]);
                    result[currentSection][multilineKey!] = multilineBuffer.ToString();
                    inMultiline = false;
                    multilineKey = null;
                    multilineBuffer.Clear();
                }
                else
                {
                    multilineBuffer.AppendLine(line);
                }
                continue;
            }

            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                currentSection = line[1..^1];
                if (!result.ContainsKey(currentSection))
                    result[currentSection] = new Dictionary<string, string>();
            }
            else if (line.Contains('='))
            {
                var parts = line.Split('=', 2);
                var key = parts[0].Trim();
                var value = parts[1].Trim();

                if (value.StartsWith("\"\"\""))
                {
                    inMultiline = true;
                    multilineKey = key;
                    multilineBuffer.AppendLine(value.Length > 3 ? value[3..] : "");
                }
                else
                {
                    if (!result.ContainsKey(currentSection))
                        result[currentSection] = new Dictionary<string, string>();
                    result[currentSection][key] = value.Trim('"');
                }
            }
        }

        return result;
    }
}