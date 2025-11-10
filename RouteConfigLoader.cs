namespace api;

public class RouteConfigLoader
{
    private readonly ConfigParser _parser = new();

    public RouteConfig Load(string tomlText)
    {
        var data = _parser.Parse(tomlText);
        var config = new RouteConfig();

        if (!data.TryGetValue("", out var root) || !root.TryGetValue("route", out var route))
            throw new Exception("Missing required 'route' key");

        config.Route = route;
        config.ContentType = root.TryGetValue("content-type", out var ct) ? ct : "application/json";
        config.StatusCode = root.TryGetValue("status-code", out var sc) && int.TryParse(sc, out var code) ? code : 200;
        config.Method = root.TryGetValue("method", out var method) ? method : "GET";    

        if (data.TryGetValue("Headers", out var headers))
            config.Headers = headers;

        if (data.TryGetValue("Files", out var files))
            config.Files = files;

        if (data.TryGetValue("Respons", out var responses) && responses.TryGetValue("body", out var body))
            config.ResponseBody = body;

        if (data.TryGetValue("Error", out var error))
        {
            if (error.TryGetValue("body", out var errBody))
                config.ErrorBody = errBody;

            if (error.TryGetValue("status-code", out var errCode) && int.TryParse(errCode, out var eCode))
                config.ErrorStatusCode = eCode;
        }


        return config;
    }
}
