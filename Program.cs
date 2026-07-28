using api;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddApiRoutes();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Map("/api/{**path}", (HttpContext ctx, ProjectConfig project, ConcurrentDictionary<string, RouteConfig> store) =>
{
    var path = ctx.Request.Path.Value?.TrimStart('/') ?? "";
    var method = ctx.Request.Method;

    //Look for matching route in configs
    var match = Util.MatchRoute(path, method, store);
    if (match == null)
        return Results.NotFound("No matching route");

    var config = match.Config;
    var parameters = match.Parameters;

    //Set Response Headers
    project.SetHeaders(ctx);
    config.SetHeaders(ctx);

    //Resolve [Files]
    var filePath = config.ResolveFile(parameters);
    if (filePath != null)
        return Results.Content(File.ReadAllText(filePath), config.ContentType, statusCode: config.StatusCode);

    //Resolve [Respons]
    if (!string.IsNullOrEmpty(config.ResponseBody))
        return Results.Content(config.ResponseBody, config.ContentType, statusCode: config.StatusCode);

    if (!string.IsNullOrEmpty(config.ResponseBody))
        return Results.Content(config.ResponseBody ?? "", config.ContentType, statusCode: config.StatusCode);

    //Resolve [Error]
    return Results.Content(config.ErrorBody ?? "No response available", config.ContentType, statusCode: config.ErrorStatusCode);
});



app.Run();

