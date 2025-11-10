using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace api;

public static class Util
{
    public static string ConvertPatternToRegex(string pattern, out List<string> paramNames)
    {
        var paramNames2 = new List<string>();
        string regex = Regex.Replace(pattern, @"\{([^/]+)\}", match =>
        {
            paramNames2.Add(match.Groups[1].Value);
            return $"(?<{match.Groups[1].Value}>[^/]+)";
        });
        paramNames = paramNames2;
        return "^" + regex + "$";
    }
    public static RouteMatchResult? MatchRoute(string path, string method, ConcurrentDictionary<string, RouteConfig> store)
    {
        foreach (var config in store.Values.OrderByDescending(c => c.Priority))
        {
            if (config.Method != null && !string.Equals(config.Method, method, StringComparison.OrdinalIgnoreCase))
                continue;

            var regex = ConvertPatternToRegex(config.Route, out var paramNames);
            var match = Regex.Match(path, regex);
            if (!match.Success) continue;

            var parameters = paramNames.ToDictionary(name => name, name => match.Groups[name].Value);
            return new RouteMatchResult(config, parameters);
        }

        return null;
    }
    public static void LogRoutes(ConcurrentDictionary<string, RouteConfig> store, string context)
    {
        Console.WriteLine($"\n--- {context}: Loaded {store.Count} route(s) ---");
        foreach (var kv in store)
        {
            var config = kv.Value;
            //Console.WriteLine($"[{kv.Key}]");
            //Console.WriteLine($"  Route       : {config.Route}");
            //Console.WriteLine($"  Method      : {config.Method ?? "ANY"}");
            //Console.WriteLine($"  Status Code : {config.StatusCode}");
            //Console.WriteLine($"  Content-Type: {config.ContentType}");
            //Console.WriteLine($"  Files       : {string.Join(", ", config.Files.Values)}");
            //Console.WriteLine($"  Headers     : {string.Join(", ", config.Headers.Select(h => $"{h.Key}={h.Value}"))}");
            //Console.WriteLine();

            Console.WriteLine($"{config.Method ?? "ANY"}   {config.Route}");
        }
        Console.WriteLine("---");
    }
}
