using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace api;

// ---------------------------------------------------------
// Exceptions
// ---------------------------------------------------------
public class ApiParseException : Exception
{
    public string FileName { get; }
    public int LineNumber { get; }
    public string LineContent { get; }

    public ApiParseException(string file, int line, string content, string message)
        : base($"{message} (File: {file}, Line: {line})")
    {
        FileName = file;
        LineNumber = line;
        LineContent = content;
    }
}

// ---------------------------------------------------------
// Data Models
// ---------------------------------------------------------

public class ProjectConfig
{
    public Dictionary<string, string> GlobalHeaders { get; } = new();
    public Dictionary<string, string> Directives { get; } = new();
    public Dictionary<string, string> Variables { get; } = new();
    public string Description { get; set; } = "";
}

public class ResourceConfig
{
    public string ResourceName { get; set; } = "";
    public List<OperationConfig> Operations { get; } = new();
}

public class OperationConfig
{
    public string Method { get; set; } = "";
    public string Path { get; set; } = "";
    public List<ResponseVariant> Variants { get; } = new();
    public Dictionary<string, string> Headers { get; } = new();
}

public class ResponseVariant
{
    public int StatusCode { get; set; }
    public string? Condition { get; set; }
    public string? Body { get; set; }
    public string? FileName { get; set; }
    public bool IsFile { get; set; }

}

// ---------------------------------------------------------
// Settings Parser
// ---------------------------------------------------------

public static class SettingsParser
{


    public static ProjectConfig Parse(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("api.settings not found", path);

        var config = new ProjectConfig();
        var lines = File.ReadAllLines(path);
        var descriptionBuilder = new StringBuilder();
        bool inDescription = false;

        for (int lineNumber = 0; lineNumber < lines.Length; lineNumber++)
        {
            var raw = lines[lineNumber];
            var line = raw.TrimEnd();

            try
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    if (inDescription)
                        descriptionBuilder.AppendLine();
                    continue;
                }

                if (IsComment(line))
                    continue;

                if (inDescription)
                {
                    descriptionBuilder.AppendLine(line);
                    continue;
                }

                if (line.Contains(':'))
                {
                    var idx = line.IndexOf(':');
                    config.GlobalHeaders[line[..idx].Trim()] = line[(idx + 1)..].Trim();
                }
                else if (line.Contains('='))
                {
                    var idx = line.IndexOf('=');
                    config.Variables[line[..idx].Trim()] = line[(idx + 1)..].Trim();
                }
                else if (line.Contains(' '))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2)
                        throw new ApiParseException(path, lineNumber + 1, raw, "Invalid directive syntax");

                    config.Directives[parts[0]] = string.Join(" ", parts.Skip(1));
                }
                else
                {
                    inDescription = true;
                    descriptionBuilder.AppendLine(line);
                }
            }
            catch (ApiParseException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ApiParseException(path, lineNumber + 1, raw, ex.Message);
            }
        }

        config.Description = descriptionBuilder.ToString().TrimEnd();
        return config;
    }
    private static bool IsComment(string line)
    {
        line = line.TrimStart();
        return line.StartsWith("#");
    }
}

// ---------------------------------------------------------
// Resource Parser
// ---------------------------------------------------------

public static class ResourceParser
{
    public static ResourceConfig Parse(string path)
    {
        var resource = new ResourceConfig
        {
            ResourceName = Path.GetFileNameWithoutExtension(path)
        };

        var lines = File.ReadAllLines(path);
        int i = 0;

        while (i < lines.Length)
        {
            SkipNonContent(lines, ref i);
            if (i >= lines.Length) break;

            var raw = lines[i];

            if (!IsMethodPathLine(raw))
                throw new ApiParseException(path, i + 1, raw, "Expected METHOD PATH line");

            var parts = raw.Trim().Split(' ', 2);
            var op = new OperationConfig
            {
                Method = parts[0],
                Path = parts[1]
            };
            i++;

            // Headers
            while (i < lines.Length && IsHeaderLine(lines[i]))
            {
                var headerRaw = lines[i];
                var line = headerRaw.Trim();
                var idx = line.IndexOf(':');
                op.Headers[line[..idx].Trim()] = line[(idx + 1)..].Trim();
                i++;
            }

            // One blank line before variants
            SkipNonContent(lines, ref i);

            // Variants
            while (i < lines.Length && IsStatusLine(lines[i]))
            {
                var variant = ParseVariant(lines, ref i, path);
                op.Variants.Add(variant);

                // Two blanks → next request block
                int blanks = CountBlanks(lines, ref i);
                if (blanks >= 2)
                    break;
            }

            resource.Operations.Add(op);
        }

        return resource;
    }

    private static ResponseVariant ParseVariant(string[] lines, ref int i, string file)
    {
        var raw = lines[i];
        var statusLine = raw.Trim();
        int lineNumber = i + 1;
        i++;

        var parts = statusLine.Split(' ', 2);
        if (!int.TryParse(parts[0], out var status))
            throw new ApiParseException(file, lineNumber, raw, "Status code not integer");

        var variant = new ResponseVariant
        {
            StatusCode = status,
        };
        string? cond = parts.Length > 1 ? parts[1] : null;

        //Wenn in der Bedingung "file" steht, wird die Variante als Datei-Variante markiert und "file" wird aus der Bedingung entfernt
        if (cond != null && cond.EndsWith(" file"))
        {
            variant.IsFile = true;
            cond = cond[..^5].Trim();   // remove "file"
        }

        variant.Condition = cond;


        // Body beginnt direkt nach der Statuszeile
        var body = new StringBuilder();
        int blanks = 0;

        while (i < lines.Length)
        {
            var line = lines[i];

            // Neue Variante beginnt → Body endet
            if (IsStatusLine(line))
                break;

            // Neuer Request beginnt → Body endet
            if (IsMethodPathLine(line))
                break;

            // Kommentar → ignorieren, aber zählt als Leerzeile
            if (IsComment(line))
            {
                blanks++;
                i++;
                if (blanks == 2)
                    break;
                continue;
            }

            // Leerzeile
            if (string.IsNullOrWhiteSpace(line))
            {
                blanks++;
                i++;
                if (blanks == 2)
                    break;
                continue;
            }

            // Normale Body-Zeile
            blanks = 0;
            body.AppendLine(line);
            i++;
        }

        var bodyText = body.ToString().TrimEnd();

        if (variant.IsFile)
        {
            if (string.IsNullOrWhiteSpace(bodyText))
                throw new ApiParseException(file, lineNumber, raw, "File variant missing filename");

            variant.FileName = bodyText.Split('\n')[0].Trim();
        }
        else
        {
            variant.Body = bodyText;
        }

        return variant;
    }

    private static bool IsComment(string line)
    {
        line = line.TrimStart();
        return line.StartsWith("#");
    }

    private static void SkipNonContent(string[] lines, ref int i)
    {
        while (i < lines.Length)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line) || IsComment(line))
            {
                i++;
                continue;
            }
            break;
        }
    }

    private static bool IsHeaderLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return false;
        if (IsComment(line)) return false;

        line = line.Trim();
        int idx = line.IndexOf(':');
        if (idx <= 0) return false;

        return true;
    }

    private static bool IsMethodPathLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return false;
        if (IsComment(line)) return false;

        line = line.Trim();
        string[] methods = { "GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS" };
        return methods.Any(m => line.StartsWith(m + " "));
    }

    private static bool IsStatusLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return false;
        if (IsComment(line)) return false;

        line = line.Trim();
        var firstToken = line.Split(' ', 2)[0];
        return int.TryParse(firstToken, out _);
    }

    private static int CountBlanks(string[] lines, ref int i)
    {
        int count = 0;
        while (i < lines.Length && (string.IsNullOrWhiteSpace(lines[i]) || IsComment(lines[i])))
        {
            count++;
            i++;
        }
        return count;
    }
}

// ---------------------------------------------------------
// Route Engine
// ---------------------------------------------------------

public class RouteEngine
{
    private readonly ProjectConfig _project;
    private readonly List<ResourceConfig> _resources;
    private readonly string _fileRoot;

    public RouteEngine(ProjectConfig project, List<ResourceConfig> resources)
    {
        _project = project;
        _resources = resources;
        _fileRoot = project.Directives.TryGetValue("file-root", out var fr) ? fr : ".";
    }

    public List<ResourceConfig> ReloadResources(ProjectConfig project)
    {
        var scanFolder = project.Directives.TryGetValue("scan-folder", out var sf) ? sf : "./api";
        var resourceFiles = Directory.Exists(scanFolder)
            ? Directory.GetFiles(scanFolder, "*.api")
            : Array.Empty<string>();

        var resources = new List<ResourceConfig>();

        foreach (var file in resourceFiles)
        {
            try
            {
                resources.Add(ResourceParser.Parse(file));
            }
            catch (ApiParseException ex)
            {
                Console.WriteLine($"Error in file '{ex.FileName}' at line {ex.LineNumber}:");
                Console.WriteLine(ex.Message.Split(" (File")[0]);
                Console.WriteLine($">> {ex.LineContent}");
            }
        }

        return resources;
    }


    public (int status, string body, Dictionary<string, string> headers)? Match(
        string method,
        string path,
        IDictionary<string, string> query)
    {
        foreach (var res in _resources)
        {
            foreach (var op in res.Operations)
            {
                if (!method.Equals(op.Method, StringComparison.OrdinalIgnoreCase))
                    continue;

                var routeParams = new Dictionary<string, string>();
                if (!MatchPath(op.Path, path, routeParams))
                    continue;

                ResponseVariant? fallback = null;

                foreach (var v in op.Variants)
                {
                    if (string.IsNullOrWhiteSpace(v.Condition))
                    {
                        fallback ??= v;
                        continue;
                    }

                    if (ConditionMatches(v.Condition!, query, routeParams))
                    {
                        var r = BuildResponse(op, v, routeParams);
                        if (r != null) return r;
                    }
                }

                if (fallback != null)
                {
                    var r = BuildResponse(op, fallback, routeParams);
                    if (r != null) return r;
                }
            }
        }

        return null;
    }

    private bool MatchPath(string template, string actual, Dictionary<string, string> routeParams)
    {
        var t = template.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var a = actual.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (t.Length != a.Length) return false;

        for (int i = 0; i < t.Length; i++)
        {
            if (t[i].StartsWith("{") && t[i].EndsWith("}"))
                routeParams[t[i][1..^1]] = a[i];
            else if (!string.Equals(t[i], a[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    private bool ConditionMatches(string cond, IDictionary<string, string> query, IDictionary<string, string> routeParams)
    {
        if (cond == "file") return true;

        if (cond.Contains(" in "))
        {
            var parts = cond.Split(' ', 3);
            var key = parts[0];
            var list = parts[2];

            var m = Regex.Match(list, @"\[(.*?)\]");

            if (!m.Success)
                return false;

            var values = m.Groups[1].Value.Split(',')
                .Select(v => v.Trim())
                .ToHashSet();

            var value = GetValue(key, query, routeParams);
            return value != null && values.Contains(value);
        }

        if (cond.Contains(" not number"))
        {
            var key = cond.Split(' ')[0];
            var value = GetValue(key, query, routeParams);
            return value != null && !int.TryParse(value, out _);
        }

        if (cond.Contains('='))
        {
            var kv = cond.Split('=', 2);
            var key = kv[0];
            var expected = kv[1];
            var value = GetValue(key, query, routeParams);
            return value == expected;
        }

        return false;
    }

    private string? GetValue(string key, IDictionary<string, string> query, IDictionary<string, string> routeParams)
    {
        if (query.TryGetValue(key, out var q)) return q;
        if (routeParams.TryGetValue(key, out var r)) return r;
        return null;
    }

    private (int status, string body, Dictionary<string, string> headers)? BuildResponse(
        OperationConfig op,
        ResponseVariant v,
        IDictionary<string, string> routeParams)
    {
        var headers = new Dictionary<string, string>();

        foreach (var kv in _project.GlobalHeaders)
            headers[kv.Key] = Substitute(kv.Value, routeParams, _project.Variables);

        foreach (var kv in op.Headers)
            headers[kv.Key] = Substitute(kv.Value, routeParams, _project.Variables);

        string body;

        if (v.IsFile)
        {
            var fileName = Substitute(v.FileName!, routeParams, _project.Variables);
            var fullPath = Path.Combine(_fileRoot, fileName);

            if (!File.Exists(fullPath))
                return null;

            body = File.ReadAllText(fullPath);
        }
        else
        {
            body = Substitute(v.Body ?? "", routeParams, _project.Variables);
        }

        return (v.StatusCode, body, headers);
    }

    private static string Substitute(string text, IDictionary<string, string> routeParams, IDictionary<string, string> variables)
    {
        foreach (var kv in routeParams)
            text = text.Replace("{" + kv.Key + "}", kv.Value);

        foreach (var kv in variables)
            text = text.Replace("{" + kv.Key + "}", kv.Value);


        return text;
    }
}

// ---------------------------------------------------------
// Program / CLI
// ---------------------------------------------------------

public class Program
{
    public static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        var builder = WebApplication.CreateBuilder(args);

        if (args.Length > 0)
        {
            var cmd = args[0].ToLowerInvariant();
            if (cmd == "help") { PrintHelp(); return; }
            if (cmd == "init") { InitProject(); return; }
        }

        var settingsPath = Path.Combine(builder.Environment.ContentRootPath, "api.settings");
        ProjectConfig project;

        try { project = SettingsParser.Parse(settingsPath); }
        catch (ApiParseException ex)
        {
            Console.WriteLine($"Error in file '{ex.FileName}' at line {ex.LineNumber}:");
            Console.WriteLine(ex.Message.Split(" (File")[0]);
            Console.WriteLine($">> {ex.LineContent}");
            return;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Unexpected error: {ex.Message}");
            return;
        }

        int port;
        if (args.Length == 1 && int.TryParse(args[0], out var cliPort))
        {
            port = cliPort;
        }
        else
        {
            if (!project.Directives.TryGetValue("default-port", out var p) ||
                !int.TryParse(p, out port))
            {
                Console.WriteLine("Missing default-port");
                return;
            }
        }

        builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
        var app = builder.Build();

        var scanFolder = project.Directives.TryGetValue("scan-folder", out var sf) ? sf : "./api";
        var resourceFiles = Directory.Exists(scanFolder)
            ? Directory.GetFiles(scanFolder, "*.api")
            : Array.Empty<string>();

        var resources = new List<ResourceConfig>();
        foreach (var file in resourceFiles)
        {
            try
            {
                resources.Add(ResourceParser.Parse(file));
            }
            catch (ApiParseException ex)
            {
                Console.WriteLine($"Error in file '{ex.FileName}' at line {ex.LineNumber}:");
                Console.WriteLine(ex.Message.Split(" (File")[0]);
                Console.WriteLine($">> {ex.LineContent}");
            }
        }
        PrintRoutes(resources);


        var engine = new RouteEngine(project, resources);

        // FileWatcher für API-Folder
        var watcher = new FileSystemWatcher(scanFolder, "*.api")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size
        };

        watcher.Changed += (_, __) => Reload();
        watcher.Created += (_, __) => Reload();
        watcher.Deleted += (_, __) => Reload();
        watcher.Renamed += (_, __) => Reload();

        watcher.IncludeSubdirectories = false;
        watcher.EnableRaisingEvents = true;

        void Reload()
        {
            try
            {
                Console.WriteLine("API files changed — reloading...");

                var newResources = engine.ReloadResources(project);
                resources.Clear();
                resources.AddRange(newResources);

                PrintRoutes(resources);

                engine = new RouteEngine(project, resources);

                Console.WriteLine("Reload complete.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Reload failed: {ex.Message}");
            }
        }


        app.Map("/{**path}", async ctx =>
        {
            var method = ctx.Request.Method;
            var path = ctx.Request.Path.Value ?? "/";
            var query = ctx.Request.Query.ToDictionary(k => k.Key, v => v.Value.ToString());

            var match = engine.Match(method, path, query);

            if (match == null)
            {
                ctx.Response.StatusCode = 404;
                await ctx.Response.WriteAsync("{\"error\":\"not found\"}");
                return;
            }

            var (status, body, headers) = match.Value;
            ctx.Response.StatusCode = status;

            foreach (var kv in headers)
                ctx.Response.Headers[kv.Key] = kv.Value;

            await ctx.Response.WriteAsync(body);
        });

        app.Run();
    }

    private static void PrintRoutes(List<ResourceConfig> resources)
    {
        Console.WriteLine("=== Routes loaded from .api files ===");

        foreach (var res in resources)
        {
            Console.WriteLine($"Resource: {res.ResourceName}");

            foreach (var op in res.Operations)
            {
                Console.WriteLine($"  {op.Method} {op.Path}");

                foreach (var v in op.Variants)
                {
                    var cond = string.IsNullOrWhiteSpace(v.Condition) ? "(no condition)" : v.Condition;
                    if (v.IsFile)
                    {
                        Console.WriteLine($"    → Variant {v.StatusCode}  Condition: {cond}  [file: {v.FileName}]");
                    }
                    else
                    {
                        // Body preview: remove newlines, trim, shorten to 40 chars
                        string preview = (v.Body ?? "")
                            .Replace("\r", "")
                            .Replace("\n", " ")
                            .Trim();

                        if (preview.Length > 40)
                            preview = preview.Substring(0, 40) + "...";

                        Console.WriteLine(
                            $"    → Variant {v.StatusCode}  Condition: {cond}  [body: {preview}]"
                        );
                    }
                }
            }

            Console.WriteLine();
        }

        Console.WriteLine("=====================================");
    }


    private static void PrintHelp()
    {
        Console.WriteLine("Mock API Server");
        Console.WriteLine("Commands:");
        Console.WriteLine("  api              Start server");
        Console.WriteLine("  api <port>       Start on port");
        Console.WriteLine("  api help         Show help");
        Console.WriteLine("  api init         Create api.settings + sample.api");
    }

    private static void InitProject()
    {
        var root = Directory.GetCurrentDirectory();
        var settingsPath = Path.Combine(root, "api.settings");
        var apiFolder = Path.Combine(root, "api");
        var sampleApi = Path.Combine(apiFolder, "sample.api");

        if (!File.Exists(settingsPath))
        {
            File.WriteAllText(settingsPath,
@"Content-Type: application/json

default-port    5050
scan-folder     ./
file-root       ./

apiVersion  = 1
projectName = Mock API

This is a mock API project.");
        }

        Directory.CreateDirectory(apiFolder);

        if (!File.Exists(sampleApi))
        {
File.WriteAllText(sampleApi,
@"# Minimal sample API showing all DSL features

GET /demo/{id}/info
Content-Type: application/json

# Basic variant
200
{""msg"":""ok""}

# Condition: id in list
200 id in [2,3]
{""msg"":""id is 2 or 3""}

# File variant combining route parameter and project variable
# In api.settings: apiVersion = v1
# Example: GET /demo/5/info or GET /demo/9/info
200 id in [5,9] file
responses/{apiVersion}/demo{id}.json

# Fallback
404
{""error"":""not found""}



POST /demo/create
Content-Type: application/json

# Always returns created
201
{""msg"":""created""}



DELETE /demo/delete
Content-Type: application/json

# Always returns deleted
200
{""msg"":""deleted""}
");


        }

        Console.WriteLine("Project initialized.");
    }
}
