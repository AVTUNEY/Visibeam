var builder = WebApplication.CreateSlimBuilder(args);
var app = builder.Build();
app.MapGet("/health/live", static () => Results.Ok());
await app.RunAsync();
