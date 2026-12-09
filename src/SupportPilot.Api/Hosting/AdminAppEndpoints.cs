namespace SupportPilot.Api.Hosting;

public static class AdminAppEndpoints
{
    public static WebApplication MapAdminApp(this WebApplication app)
    {
        app.MapFallback("/api/{**path}", () => Results.NotFound());
        app.MapFallbackToFile("index.html");
        return app;
    }
}
