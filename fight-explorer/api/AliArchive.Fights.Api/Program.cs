using System.Text.Json;
using System.Text.Json.Nodes;

// Read-only API over fight-explorer/data/fights.json (the sourced fight record).
// Optional add-on: the forum's explorer reads the static theme asset, not this API.
var app = FightsApi.Build(args);
app.Run();

public static class FightsApi
{
    public static WebApplication Build(string[] args, string? dataPath = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        var app = builder.Build();
        var path = dataPath ?? Environment.GetEnvironmentVariable("FIGHTS_DATA") ?? FindData();
        var data = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        var fights = data["fights"]!.AsArray();

        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Response.Headers["Cache-Control"] = "public, max-age=300";
            await next();
        });
        app.MapGet("/health", () => Results.Ok(new { ok = true, fights = fights.Count }));
        app.MapGet("/stats", () => Results.Json(data["stats"]));
        app.MapGet("/sources", () => Results.Json(data["sources"]));
        app.MapGet("/fights", (string? status) =>
        {
            if (status is not null && status is not ("verified" or "partial" or "disputed" or "unverified"))
                return Results.BadRequest(new { error = "status must be verified, partial, disputed or unverified" });
            var list = fights.Where(f => status is null || (string?)f!["status"] == status).ToList();
            return Results.Json(list);
        });
        app.MapGet("/fights/{no:int}", (int no) =>
            fights.FirstOrDefault(f => (int)f!["no"]! == no) is { } f ? Results.Json(f) : Results.NotFound());
        return app;
    }

    private static string FindData()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var p = Path.Combine(d.FullName, "fight-explorer", "data", "fights.json");
            if (File.Exists(p)) return p;
        }
        throw new FileNotFoundException("fight-explorer/data/fights.json not found; set FIGHTS_DATA");
    }
}
