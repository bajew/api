using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using System.Collections.Concurrent;
namespace api;


public static class RouteLoaderExtensions
{
    public static IServiceCollection AddApiRoutes(this IServiceCollection services)
    {
        var folderPath = Directory.GetCurrentDirectory();
        var routeStore = new ConcurrentDictionary<string, RouteConfig>();
        var loader = new RouteConfigLoader();

        // Initial load
        foreach (var file in Directory.GetFiles(folderPath, "*.api", SearchOption.AllDirectories))
        {
            var key = Path.GetFileName(file);
            var config = loader.Load(File.ReadAllText(file));
            routeStore[key] = config;
        }

        Util.LogRoutes(routeStore, "Startup");

        // Watch for changes
        var provider = new PhysicalFileProvider(folderPath);
        ChangeToken.OnChange(() => provider.Watch("*.api"), () =>
        {
            foreach (var file in Directory.GetFiles(folderPath, "*.api"))
            {
                var key = Path.GetFileName(file);
                try
                {
                    var config = loader.Load(File.ReadAllText(file));
                    routeStore[key] = config;
                    Console.WriteLine($"Reloaded: {key}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to reload {key}: {ex.Message}");
                }
            }

            // Remove deleted files
            var existing = new HashSet<string>(Directory.GetFiles(folderPath, "*.api", SearchOption.AllDirectories).Select(Path.GetFileName)!);
            foreach (var key in routeStore.Keys)
            {
                if (!existing.Contains(key))
                {
                    routeStore.TryRemove(key, out _);
                    Console.WriteLine($"Removed: {key}");
                }
            }

            Util.LogRoutes(routeStore, "Reload");

        });

        services.AddSingleton(routeStore);
        return services;
    }
}