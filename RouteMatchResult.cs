namespace api;

public class RouteMatchResult
{
    public RouteConfig Config { get; }
    public Dictionary<string, string> Parameters { get; }

    public RouteMatchResult(RouteConfig config, Dictionary<string, string> parameters)
    {
        Config = config;
        Parameters = parameters;
    }
}
