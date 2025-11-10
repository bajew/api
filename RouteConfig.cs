
namespace api;

public class RouteConfig
{
    public int Priority { get; set; }
    public string Route { get; set; } = "";
    public string Method { get; internal set; } = "GET";
    public string ContentType { get; set; } = "application/json";
    public int StatusCode { get; set; } = 200;
    public Dictionary<string, string> Headers { get; set; } = new();
    public Dictionary<string, string> Files { get; set; } = new();
    public string? ResponseBody { get; set; }

    // Error fallback
    public string? ErrorBody { get; set; }
    public int ErrorStatusCode { get; set; } = 500;


    public void SetHeaders(HttpContext ctx)
    {
        foreach (var header in Headers)
        {
            ctx.Response.Headers[header.Key] = header.Value;
        }
    }
    public string? ResolveFile(Dictionary<string, string> parameters)
    {
        var basePath = Directory.GetCurrentDirectory(); 
        foreach (var kv in Files)
        {
            var resolved = kv.Value;
            foreach (var param in parameters)
                resolved = resolved.Replace($"{{{param.Key}}}", param.Value);

            var fullPath = Path.Combine(basePath, resolved);
            if (File.Exists(fullPath))
                return fullPath;
        }
        return null;
    }

}
