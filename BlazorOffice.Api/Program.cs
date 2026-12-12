using System.Reflection;
using BlazorOffice.Api;
using BlazorOffice.Chat;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddHttpClient().AddLogging();
builder.Configuration.AddUserSecrets(Assembly.GetExecutingAssembly());
builder.Services.AddSingleton<FoundryAgentChatService>();
builder.Services.AddSingleton<IAgentChatService>(services =>
    services.GetRequiredService<FoundryAgentChatService>());
builder.Services.AddAGUIServer();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Blazor office API",
        Version = "v1"
    });
});


var app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Blazor office API v1");
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (BadHttpRequestException exception)
        when (context.Request.Path.StartsWithSegments("/ag-ui") && !context.Response.HasStarted)
    {
        app.Logger.LogWarning(exception, "AG-UI request could not be read");
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new ChatError("The AG-UI request could not be read."));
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

app.MapPost("/api/chat", ChatApi.HandleAsync);
app.MapAGUIServer(
    "/ag-ui",
    context => context.RequestServices.GetRequiredService<FoundryAgentChatService>().GetAgent());

await app.RunAsync();
