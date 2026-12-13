namespace Visibeam.Web.Api.Tools;

internal static class ToolRegistration
{
    public const string Address = "/mcp";

    public static void AddTools(this IServiceCollection services, string productName)
    {
        services.AddScoped<ToolDesk>();
        services.AddMcpServer(options =>
            {
                options.ServerInfo = new() { Name = productName, Version = "1" };
                options.ServerInstructions = ToolTexts.Instructions;
            })
            .WithHttpTransport(static options => options.Stateless = true)
            .WithTools<SiteTools>()
            .WithTools<TrafficTools>()
            .WithTools<ConversionTools>()
            .WithTools<MonitoringTools>();
    }

    public static void MapTools(this WebApplication app) =>
        app.MapMcp(Address).RequireAuthorization(KeyAuthentication.Policy).RequireRateLimiting(ApiLimits.Policy).DisableAntiforgery();
}
