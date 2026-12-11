using BlazorOffice.Chat;
using BlazorOffice.Client;
using BlazorOffice.Components;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;
using Microsoft.AspNetCore.Components.Web;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);
using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);
});

builder.Configuration.AddEnvironmentVariables();
builder.Configuration.AddUserSecrets(Assembly.GetExecutingAssembly());
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddSingleton<FoundryAgentChatService>();
builder.Services.AddSingleton<IAgentChatService>(services =>
    services.GetRequiredService<FoundryAgentChatService>());
builder.Services.AddAGUIServer();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (AgentChatConfigurationException exception)
        when (context.Request.Path.StartsWithSegments("/ag-ui") && !context.Response.HasStarted)
    {
        app.Logger.LogError(exception, "Assistant configuration is incomplete or invalid");
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await context.Response.WriteAsJsonAsync(new ChatError(exception.Message));
    }
    catch (Exception exception)
        when (context.Request.Path.StartsWithSegments("/ag-ui") && !context.Response.HasStarted)
    {
        app.Logger.LogError(exception, "Assistant streaming request failed");
        context.Response.StatusCode = StatusCodes.Status502BadGateway;
        await context.Response.WriteAsJsonAsync(new ChatError(
            "The assistant provider could not complete the streaming request."));
    }
});

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapPost("/api/chat", ChatApi.HandleAsync);
app.MapAGUIServer(
    "/ag-ui",
    context => context.RequestServices.GetRequiredService<FoundryAgentChatService>().GetAgent());
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BlazorOffice.Client.ClientAssemblyMarker).Assembly);

app.Run();
