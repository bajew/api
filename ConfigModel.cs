using System.Collections.Generic;

namespace api.Models;

public class OperationConfig
{
    public string Method { get; set; } = "GET";
    public string Path { get; set; } = "";
    public List<ResponseVariant> Variants { get; set; } = new();
}

public class ResponseVariant
{
    public int StatusCode { get; set; } = 200;
    public string? Condition { get; set; }
    public Dictionary<string, string> Headers { get; set; } = new();
    public string? Body { get; set; }
    public string? FileName { get; set; }
}